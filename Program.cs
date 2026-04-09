using System;
using System.IO;
using System.Windows.Forms;

namespace Automute
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) =>
            {
                File.AppendAllText("focusmute_crash.log",
                    string.Format("[{0}] UI Thread: {1}\n\n", DateTime.Now, e.Exception));
                MessageBox.Show(e.Exception.ToString(), "Focusmute Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                File.AppendAllText("focusmute_crash.log",
                    string.Format("[{0}] AppDomain: {1}\n\n", DateTime.Now, e.ExceptionObject));
                MessageBox.Show(e.ExceptionObject.ToString(), "Focusmute Fatal Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }
    }
}
