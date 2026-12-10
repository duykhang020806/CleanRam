using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace CleanRam2026;

internal sealed record SystemCleanResult(bool Success, MemoryInfo Before, MemoryInfo After,
    int? NtStatus, int ErrorCode, string Detail)
{
    // This is the observed change on the whole machine, not a sum of process working sets.
    internal long AvailableDelta => After.Available - Before.Available;
    internal bool NeedsElevation => ErrorCode is 5 or 1300 or 1314;
    internal string Status => !Success ? NeedsElevation ? "Cần quyền quản trị" : "Dọn RAM thất bại"
        : AvailableDelta > 0 ? "Đã dọn: +" + Display.MiB(AvailableDelta) : "Đã dọn working set";
}

internal interface ISystemMemory
{
    MemoryInfo Read();
    IDisposable EnablePrivilege();
    int EmptyWorkingSets();
}

internal sealed class WindowsSystemMemory : ISystemMemory
{
    // Matches the original embedded program: class 0x50, command 2, ULONG buffer.
    internal const int SystemMemoryListInformation = 80;
    internal const int MemoryEmptyWorkingSets = 2;
    public MemoryInfo Read()
    {
        if (!Native.GetPerformanceInfo(out var p, (uint)Marshal.SizeOf<Native.PerformanceInfo>())) throw new Win32Exception();
        long page = (long)p.PageSize;
        return new((long)p.PhysicalTotal * page, (long)p.PhysicalAvailable * page,
            (long)p.CommitTotal * page, (long)p.CommitLimit * page);
    }
    public IDisposable EnablePrivilege() => ProfilePrivilege.Acquire();
    public int EmptyWorkingSets()
    {
        int command = MemoryEmptyWorkingSets;
        return Native.NtSetSystemInformation(SystemMemoryListInformation, ref command, sizeof(int));
    }
}

internal sealed class ProfilePrivilege : IDisposable
{
    private readonly SafeAccessTokenHandle token;
    private Native.TokenPrivileges previous;
    private bool disposed;
    private ProfilePrivilege(SafeAccessTokenHandle token, Native.TokenPrivileges previous)
    { this.token = token; this.previous = previous; }

    internal static ProfilePrivilege Acquire()
    {
        using var process = Native.OpenProcess(Native.Query, false, Environment.ProcessId);
        if (process.IsInvalid) throw new Win32Exception(Marshal.GetLastPInvokeError());
        if (!Native.OpenProcessToken(process, 0x20 | 8, out var token)) throw new Win32Exception(Marshal.GetLastPInvokeError());
        try
        {
            if (!Native.LookupPrivilegeValue(null, "SeProfileSingleProcessPrivilege", out var luid)) throw new Win32Exception(Marshal.GetLastPInvokeError());
            var request = new Native.TokenPrivileges { Count = 1, Luid = luid, Attributes = 2 };
            bool ok = Native.AdjustTokenPrivileges(token, false, ref request,
                (uint)Marshal.SizeOf<Native.TokenPrivileges>(), out var previous, out _);
            int error = Marshal.GetLastPInvokeError();
            // AdjustTokenPrivileges may return TRUE while the requested privilege was not assigned.
            if (!ok || error != 0) throw new Win32Exception(error);
            return new(token, previous);
        }
        catch { token.Dispose(); throw; }
    }
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        try
        {
            if (previous.Count != 0 && !Native.RestoreTokenPrivileges(token, false, ref previous, 0, 0, 0))
                throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
        finally { token.Dispose(); }
    }
}
