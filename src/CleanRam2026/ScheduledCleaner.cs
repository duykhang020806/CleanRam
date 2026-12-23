using System.Diagnostics;

namespace CleanRam2026;

internal sealed class Countdown
{
    private TimeSpan deadline, interval;
    internal bool Running { get; private set; }
    internal void Start(TimeSpan duration, TimeSpan now)
    {
        if (duration < TimeSpan.FromSeconds(5)) throw new ArgumentOutOfRangeException(nameof(duration));
        interval = duration; deadline = now + duration; Running = true;
    }
    internal void Stop() => Running = false;
    internal bool Due(TimeSpan now) => Running && now >= deadline;
    internal int SecondsRemaining(TimeSpan now) => Math.Max(0, (int)Math.Ceiling((deadline - now).TotalSeconds));
    internal void Reschedule(TimeSpan now) { if (Running) deadline = now + interval; }
}

internal sealed class ScheduledCleaner(ISystemMemory? backend = null)
{
    private readonly ISystemMemory memory = backend ?? new WindowsSystemMemory();
    internal Task<SystemCleanResult> CleanAsync(CancellationToken token) => Task.Run(() =>
    {
        token.ThrowIfCancellationRequested();
        var before = memory.Read();
        int? status = null;
        try
        {
            using (memory.EnablePrivilege())
            {
                token.ThrowIfCancellationRequested();
                status = memory.EmptyWorkingSets();
                if (status.Value < 0)
                {
                    int code = (int)Native.RtlNtStatusToDosError(status.Value);
                    return new SystemCleanResult(false, before, memory.Read(), status, code,
                        $"NtSetSystemInformation: 0x{status.Value:X8}. " + new System.ComponentModel.Win32Exception(code).Message);
                }
            }
            return new SystemCleanResult(true, before, memory.Read(), status, 0, "MemoryEmptyWorkingSets completed successfully.");
        }
        catch (System.ComponentModel.Win32Exception e)
        {
            return new SystemCleanResult(false, before, before, status, e.NativeErrorCode, e.Message);
        }
        catch (EntryPointNotFoundException e)
        {
            return new SystemCleanResult(false, before, before, status, 50, e.Message);
        }
    });
}
