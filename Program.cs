using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace VolumeController
{
    internal static class Program
    {
        private const string SingleInstanceMutexName = @"Local\VolumeController_SingleInstance_Mutex_v1";
        private const string ShowWindowEventName = @"Local\VolumeController_ShowWindow_Event_v1";

        [STAThread]
        private static void Main(string[] args)
        {
            bool startInBackground = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--background", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(args[i], "-b", StringComparison.OrdinalIgnoreCase))
                    {
                        startInBackground = true;
                        break;
                    }
                }
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    if (!startInBackground)
                    {
                        try
                        {
                            using (EventWaitHandle existingEvent = EventWaitHandle.OpenExisting(ShowWindowEventName))
                            {
                                existingEvent.Set();
                            }
                        }
                        catch
                        {
                        }
                    }

                    return;
                }

                TryEnableDpiAwareness();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                using (EventWaitHandle showWindowEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowWindowEventName))
                using (ManualResetEventSlim exitEvent = new ManualResetEventSlim(false))
                {
                    AppSettings settings = AppSettings.Load();
                    using (MainForm mainForm = new MainForm(settings, startInBackground))
                    {
                        Thread listenerThread = new Thread((ThreadStart)delegate
                        {
                            WaitHandle[] handles = new WaitHandle[] { showWindowEvent, exitEvent.WaitHandle };
                            while (true)
                            {
                                int index = WaitHandle.WaitAny(handles);
                                if (index == 0)
                                {
                                    mainForm.ShowAndActivate();
                                }
                                else
                                {
                                    break;
                                }
                            }
                        });
                        listenerThread.IsBackground = true;
                        listenerThread.Start();

                        try
                        {
                            Application.Run(mainForm);
                        }
                        finally
                        {
                            exitEvent.Set();
                        }
                    }
                }
            }
        }

        private static void TryEnableDpiAwareness()
        {
            try
            {
                SetProcessDPIAware();
            }
            catch
            {
            }
        }

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();
    }
}
