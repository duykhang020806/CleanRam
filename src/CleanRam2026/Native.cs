using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace CleanRam2026;

internal static class Native
{
    internal const uint Query = 0x1000;
    [StructLayout(LayoutKind.Sequential)]
    internal struct PerformanceInfo
    {
        public uint Size;
        public nuint CommitTotal, CommitLimit, CommitPeak, PhysicalTotal, PhysicalAvailable;
        public nuint SystemCache, KernelTotal, KernelPaged, KernelNonpaged, PageSize;
        public uint HandleCount, ProcessCount, ThreadCount;
    }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Luid { public uint Low; public int High; }
    [StructLayout(LayoutKind.Sequential)]
    internal struct TokenPrivileges { public uint Count; public Luid Luid; public uint Attributes; }
    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int pid);
    [DllImport("advapi32.dll", SetLastError = true)]
    internal static extern bool OpenProcessToken(SafeProcessHandle process, uint access, out SafeAccessTokenHandle token);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern bool LookupPrivilegeValue(string? system, string name, out Luid luid);
    [DllImport("advapi32.dll", SetLastError = true)]
    internal static extern bool AdjustTokenPrivileges(SafeAccessTokenHandle token, bool disableAll,
        ref TokenPrivileges requested, uint size, out TokenPrivileges previous, out uint needed);
    [DllImport("advapi32.dll", EntryPoint = "AdjustTokenPrivileges", SetLastError = true)]
    internal static extern bool RestoreTokenPrivileges(SafeAccessTokenHandle token, bool disableAll,
        ref TokenPrivileges previous, uint size, nint unusedPrevious, nint unusedLength);
    [DllImport("ntdll.dll")]
    internal static extern int NtSetSystemInformation(int informationClass, ref int command, uint length);
    [DllImport("ntdll.dll")]
    internal static extern uint RtlNtStatusToDosError(int status);
    [DllImport("psapi.dll", SetLastError = true)]
    internal static extern bool GetPerformanceInfo(out PerformanceInfo info, uint size);
}
