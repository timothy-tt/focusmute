namespace Automute;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            File.AppendAllText("automute_crash.log",
                $"[{DateTime.Now}] UI Thread: {e.Exception}\n\n");
            MessageBox.Show(e.Exception.ToString(), "Automute Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            File.AppendAllText("automute_crash.log",
                $"[{DateTime.Now}] AppDomain: {e.ExceptionObject}\n\n");
            MessageBox.Show(e.ExceptionObject.ToString(), "Automute Fatal Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        };

        ApplicationConfiguration.Initialize();
        Application.Run(new Form1());
    }
}
