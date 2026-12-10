namespace CleanRam2026;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.ThreadException += (_, e) => MessageBox.Show(
            "Không thể hoàn tất thao tác.\n" + e.Exception.Message, "CleanRAM 2026",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}
