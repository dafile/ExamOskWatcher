using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ExamOskWatcher
{
    static class Program
    {
        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        const int SW_HIDE = 0;

        static Timer checkTimer;
        static bool oskLaunched = false;
        static DateTime? examStartTime = null;
        static string targetProcess = "ExamClient_GD";
        static int delaySeconds = 3;

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Create hidden form to host the timer
            var form = new Form();
            form.ShowInTaskbar = false;
            form.WindowState = FormWindowState.Minimized;
            form.Load += (s, e) => ShowWindow(form.Handle, SW_HIDE);

            checkTimer = new Timer();
            checkTimer.Interval = 2000; // Check every 2 seconds
            checkTimer.Tick += CheckProcess;
            checkTimer.Start();

            Application.Run(form);
        }

        static void CheckProcess(object sender, EventArgs e)
        {
            Process[] procs = Process.GetProcessesByName(targetProcess);

            if (procs.Length > 0)
            {
                // ExamClient_GD is running
                if (!oskLaunched)
                {
                    if (examStartTime == null)
                    {
                        examStartTime = DateTime.Now;
                    }
                    else if ((DateTime.Now - examStartTime.Value).TotalSeconds >= delaySeconds)
                    {
                        // Delay reached, launch osk.exe
                        try
                        {
                            Process.Start("osk.exe");
                            oskLaunched = true;
                        }
                        catch { }
                    }
                }
            }
            else
            {
                // ExamClient_GD is not running, reset
                examStartTime = null;
                oskLaunched = false;
            }
        }
    }
}
