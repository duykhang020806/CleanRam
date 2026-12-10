using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using CleanRam2026;

if (args.Contains("--memory-child"))
{
    // Allocate and touch private pages; then block without touching them again.
    nint memory = Marshal.AllocHGlobal(96 * 1024 * 1024);
    try
    {
        for (int offset = 0; offset < 96 * 1024 * 1024; offset += 4096) Marshal.WriteByte(memory, offset, 42);
        Console.WriteLine("READY"); Console.Out.Flush(); Console.ReadLine();
    }
    finally { Marshal.FreeHGlobal(memory); }
    return 0;
}

var checks = new List<object>();
void Check(bool pass, string name, object? detail = null)
{
    checks.Add(new { name, pass, detail });
    Console.WriteLine($"{(pass ? "PASS" : "FAIL")} {name} {JsonSerializer.Serialize(detail)}");
    if (!pass) throw new Exception(name);
}

try
{
    TimeSpan S(int n) => TimeSpan.FromSeconds(n);
    var countdown = new Countdown();
    Check(!countdown.Running && !countdown.Due(S(100)), "Countdown does not start automatically");
    countdown.Start(S(5), S(0));
    Check(countdown.SecondsRemaining(S(0)) == 5 && countdown.SecondsRemaining(TimeSpan.FromSeconds(4.1)) == 1,
        "Countdown rounds up partial seconds");
    Check(!countdown.Due(TimeSpan.FromSeconds(4.999)) && countdown.Due(S(5)), "Countdown fires at deadline without an extra second");
    countdown.Reschedule(S(6));
    Check(countdown.SecondsRemaining(S(6)) == 5 && !countdown.Due(S(10)) && countdown.Due(S(11)), "Next period starts after cleanup completes");
    countdown.Stop(); Check(!countdown.Running && !countdown.Due(S(100)), "Stop prevents scheduled cleanup");
    countdown.Start(TimeSpan.FromHours(100), S(0));
    Check(countdown.SecondsRemaining(S(0)) == 360000, "Countdown supports original 100-hour range");
    Check(WindowsSystemMemory.SystemMemoryListInformation == 0x50 && WindowsSystemMemory.MemoryEmptyWorkingSets == 2,
        "Global command matches the original native helper");
    Check(Marshal.SizeOf<Native.TokenPrivileges>() == 16,
        "Privilege structure matches the Windows ABI");
    var global = new FakeSystemMemory();
    var globalCleaner = new ScheduledCleaner(global);
    var globalResult = await globalCleaner.CleanAsync(CancellationToken.None);
    Check(globalResult.Success && global.Calls == 1 && global.Disposed,
        "Scheduled cleanup calls the global API and restores privilege");
    Check(globalResult.AvailableDelta == 512 * 1024 * 1024 && globalResult.Status.Contains("512"),
        "Visible result reports measured available-memory change");
    await globalCleaner.CleanAsync(CancellationToken.None);
    Check(global.Calls == 2, "Each countdown cycle reaches the global API without hidden process filters or cooldown");
    var denied = new FakeSystemMemory { DenyPrivilege = true };
    var deniedResult = await new ScheduledCleaner(denied).CleanAsync(CancellationToken.None);
    Check(!deniedResult.Success && deniedResult.NeedsElevation && denied.Calls == 0,
        "Missing privilege is a visible error, never silent no-op success");
    var ntDenied = new FakeSystemMemory { Status = unchecked((int)0xC0000022) };
    var ntDeniedResult = await new ScheduledCleaner(ntDenied).CleanAsync(CancellationToken.None);
    Check(!ntDeniedResult.Success && ntDeniedResult.ErrorCode == 5 && ntDenied.Disposed,
        "Native failure status is checked and privilege is restored");
    using (var stop = new CancellationTokenSource())
    {
        var interrupted = new FakeSystemMemory { OnEnable = () => stop.Cancel() };
        bool cancelled = false;
        try { await new ScheduledCleaner(interrupted).CleanAsync(stop.Token); }
        catch (OperationCanceledException) { cancelled = true; }
        Check(cancelled && interrupted.Calls == 0 && interrupted.Disposed,
            "Stop cancels before the system call and restores privilege");
    }
    var noChange = new FakeSystemMemory { AvailableChange = 0 };
    var noChangeResult = await new ScheduledCleaner(noChange).CleanAsync(CancellationToken.None);
    Check(noChangeResult.Success && !noChangeResult.Status.Contains("+"),
        "Successful API call without RAM increase does not invent freed megabytes");
    var windowsBackend = new WindowsSystemMemory();
    Check(windowsBackend.Read().Total > 0, "Global backend reads actual memory counters");
    using (var identity = System.Security.Principal.WindowsIdentity.GetCurrent())
    {
        bool elevated = new System.Security.Principal.WindowsPrincipal(identity).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        if (!elevated)
        {
            var actualDenial = await new ScheduledCleaner().CleanAsync(CancellationToken.None);
            Check(!actualDenial.Success && actualDenial.NeedsElevation,
                "Actual standard-user token reports the required Administrator privilege", actualDenial.ErrorCode);
        }
        else if (args.Contains("--system-integration"))
        {
            using var child = new Process { StartInfo = new ProcessStartInfo(Environment.ProcessPath!, "--memory-child")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true } };
            child.Start();
            try
            {
                Check(await child.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(15)) == "READY", "Global integration workload is ready");
                child.Refresh(); long before = child.WorkingSet64;
                var actualGlobal = await new ScheduledCleaner().CleanAsync(CancellationToken.None);
                child.Refresh(); long after = child.WorkingSet64;
                Check(actualGlobal.Success, "Elevated system-wide Windows API integration", actualGlobal);
                Check(before - after > 48 * 1024 * 1024 && !child.HasExited,
                    "Global command trims the test workload while it remains alive", new { before, after });
                await child.StandardInput.WriteLineAsync("EXIT");
                await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
            }
            finally { if (!child.HasExited) child.Kill(); }
        }
        else Console.WriteLine("SKIP elevated system-wide integration: run with --system-integration to exercise the whole machine.");
    }
    Directory.CreateDirectory("artifacts");
    File.WriteAllText("artifacts/modern-test-results.json", JsonSerializer.Serialize(checks, new JsonSerializerOptions { WriteIndented = true }));
    return 0;
}
catch (Exception e)
{
    Console.Error.WriteLine(e); return 1;
}

sealed class FakeSystemMemory : ISystemMemory
{
    public int Calls { get; private set; }
    public bool Disposed { get; private set; }
    public bool DenyPrivilege { get; set; }
    public int Status { get; set; }
    public Action? OnEnable { get; set; }
    public long AvailableChange { get; set; } = 512 * 1024 * 1024;
    private int reads;
    public MemoryInfo Read() => new(8L * 1024 * 1024 * 1024,
        1024L * 1024 * 1024 + (reads++ == 0 ? 0 : AvailableChange), 2L * 1024 * 1024 * 1024, 8L * 1024 * 1024 * 1024);
    public IDisposable EnablePrivilege()
    {
        if (DenyPrivilege) throw new System.ComponentModel.Win32Exception(1300);
        OnEnable?.Invoke(); return new Release(() => Disposed = true);
    }
    public int EmptyWorkingSets() { Calls++; return Status; }
    private sealed class Release(Action action) : IDisposable { public void Dispose() => action(); }
}
