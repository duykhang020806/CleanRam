using System.Diagnostics;
using System.Globalization;

namespace CleanRam2026;

// Compact countdown UI; all cleanup and scheduling logic is kept separately.
internal sealed class MainForm : Form
{
    private readonly NumericUpDown hours = new(), minutes = new(), seconds = new();
    private readonly Button run = new();
    private readonly Label countdown = new();
    private readonly Panel fields = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 200 };
    private readonly ToolTip tip = new() { AutoPopDelay = 15000 };
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly Countdown schedule = new();
    private readonly ScheduledCleaner cleaner = new();
    private CancellationTokenSource? cancellation;
    private bool cleaning, closing;
    private TimeSpan resultUntil;

    internal MainForm()
    {
        SuspendLayout();
        Font = new Font("Microsoft Sans Serif", 8.25f);
        AutoScaleDimensions = new SizeF(6, 13);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(305, 93);
        Text = "CleanRAM";
        Name = "MainForm";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        fields.Location = new Point(12, 12); fields.Size = new Size(281, 26);
        ConfigureNumber(hours, new Point(0, 3)); ConfigureNumber(minutes, new Point(92, 3)); ConfigureNumber(seconds, new Point(188, 3));
        fields.Controls.AddRange([hours, Caption("Hours", 53), minutes, Caption("Min", 145), seconds, Caption("Sec", 241)]);
        seconds.ValueChanged += (_, _) => Carry(seconds, minutes);
        minutes.ValueChanged += (_, _) => Carry(minutes, hours);
        run.Location = new Point(218, 56); run.Size = new Size(75, 25);
        run.Text = "Start"; run.UseVisualStyleBackColor = true;
        countdown.Location = new Point(12, 60); countdown.AutoSize = true; countdown.Text = "Status: Idle";
        Controls.AddRange([fields, countdown, run]);
        run.Click += (_, _) => Toggle(); timer.Tick += async (_, _) => await TickAsync();
        FormClosing += (_, e) =>
        {
            schedule.Stop(); timer.Stop(); cancellation?.Cancel();
            if (cleaning) { closing = true; e.Cancel = true; run.Enabled = false; }
        };
        FormClosed += (_, _) => { timer.Dispose(); cancellation?.Dispose(); tip.Dispose(); };
        tip.SetToolTip(run, "CleanRAM 2.0.2 · System-wide working set cleaner.\nCalls the Windows API directly; requires Administrator privileges.");
        LoadTime(); ResumeLayout(false); PerformLayout();
    }

    private static Label Caption(string text, int x) => new() { Text = text, AutoSize = true, Location = new Point(x, 6) };
    private static void ConfigureNumber(NumericUpDown n, Point location)
    { n.Location = location; n.Size = new Size(49, 20); n.Maximum = 100; }
    private static void Carry(NumericUpDown from, NumericUpDown to)
    {
        if (from.Value < 60) return;
        if (to.Value < to.Maximum) { from.Value = 0; to.Value++; } else from.Value = 59;
    }

    private void Toggle()
    {
        if (schedule.Running)
        {
            schedule.Stop(); timer.Stop(); cancellation?.Cancel();
            fields.Enabled = true; run.Text = "Start"; run.Enabled = !cleaning; countdown.Text = "Status: Idle";
            return;
        }
        int duration = (int)(hours.Value * 3600 + minutes.Value * 60 + seconds.Value);
        if (duration < 5) { MessageBox.Show(this, $"Minimum interval is 5 seconds (current: {duration}s).", "CleanRAM", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        try { SaveTime(); } catch (Exception e) { tip.SetToolTip(countdown, "Unable to save interval: " + e.Message); }
        schedule.Start(TimeSpan.FromSeconds(duration), clock.Elapsed);
        fields.Enabled = false; run.Text = "Stop"; resultUntil = TimeSpan.Zero; UpdateCountdown(); timer.Start();
    }

    private void UpdateCountdown()
    {
        if (!schedule.Running || clock.Elapsed < resultUntil) return;
        int remaining = schedule.SecondsRemaining(clock.Elapsed);
        countdown.Text = $"Next clean: {remaining / 3600:00}:{remaining / 60 % 60:00}:{remaining % 60:00}";
    }

    private async Task TickAsync()
    {
        if (!schedule.Running || cleaning) return;
        UpdateCountdown(); if (!schedule.Due(clock.Elapsed)) return;
        cleaning = true; cancellation = new CancellationTokenSource(); countdown.Text = "Cleaning RAM...";
        try
        {
            var batch = await cleaner.CleanAsync(cancellation.Token);
            if (closing || IsDisposed) return;
            long delta = batch.AvailableDelta;
            string detail = batch.Detail + $"\nAvailable RAM: {Display.MiB(batch.Before.Available)} → {Display.MiB(batch.After.Available)}\n" +
                $"System change: {(delta >= 0 ? "+" : "−")}{Display.MiB(Math.Abs(delta))}\n" +
                "Log: " + Storage.Folder;
            try { Storage.LogSystem(batch); } catch (Exception e) { detail += "\nUnable to write log: " + e.Message; }
            tip.SetToolTip(countdown, detail);
            if (schedule.Running)
            {
                countdown.Text = batch.Status;
                if (batch.Success) resultUntil = clock.Elapsed + TimeSpan.FromSeconds(1);
                else { schedule.Stop(); timer.Stop(); fields.Enabled = true; run.Text = "Start"; }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception e)
        {
            tip.SetToolTip(countdown, "Cleanup failed: " + e.Message);
            if (schedule.Running) { countdown.Text = "Cleanup failed"; resultUntil = clock.Elapsed + TimeSpan.FromSeconds(1); }
        }
        finally
        {
            cleaning = false; cancellation.Dispose(); cancellation = null; run.Enabled = true;
            if (closing) Close(); else if (schedule.Running) schedule.Reschedule(clock.Elapsed);
        }
    }

    private void LoadTime()
    {
        string local = Path.Combine(Storage.Folder, "Time.txt"), legacy = Path.Combine(AppContext.BaseDirectory, "Time.txt");
        try
        {
            string? file = File.Exists(local) ? local : File.Exists(legacy) ? legacy : null;
            if (file == null) return;
            string[] parts = File.ReadAllText(file).Trim().Split('-');
            if (parts.Length != 3) return;
            if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var h) ||
                !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var m) ||
                !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var s)) return;
            if (h is < 0 or > 100 || m is < 0 or > 59 || s is < 0 or > 59) return;
            hours.Value = h; minutes.Value = m; seconds.Value = s;
        }
        catch { /* Invalid legacy configuration must not prevent startup or delete user files. */ }
    }
    private void SaveTime()
    {
        Directory.CreateDirectory(Storage.Folder);
        string path = Path.Combine(Storage.Folder, "Time.txt");
        File.WriteAllText(path + ".tmp", $"{hours.Value:0}-{minutes.Value:0}-{seconds.Value:0}");
        File.Move(path + ".tmp", path, true);
    }
}
