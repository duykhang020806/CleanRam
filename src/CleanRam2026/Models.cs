using System.Text.Json;

namespace CleanRam2026;

internal sealed record MemoryInfo(long Total, long Available, long Committed, long CommitLimit);

internal static class Storage
{
    internal static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CleanRam2026");
    private static readonly object Sync = new();
    internal static void LogSystem(SystemCleanResult result)
    {
        lock (Sync)
        {
            Directory.CreateDirectory(Folder);
            var file = Path.Combine(Folder, "activity.jsonl");
            if (File.Exists(file) && new FileInfo(file).Length > 1024 * 1024)
                File.Move(file, file + ".previous", true);
            File.AppendAllText(file, JsonSerializer.Serialize(new
            {
                time = DateTimeOffset.Now, version = "2.0.2", mode = "system-working-sets",
                result.Success, ntStatus = result.NtStatus.HasValue ? $"0x{result.NtStatus.Value:X8}" : null,
                result.ErrorCode, result.Detail, availableBefore = result.Before.Available,
                availableAfter = result.After.Available, availableDelta = result.AvailableDelta
            }) + Environment.NewLine);
        }
    }
}

internal static class Display
{
    public static string MiB(long bytes) => (bytes / 1048576d).ToString("N0") + " MB";
}
