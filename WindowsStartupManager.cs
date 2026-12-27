using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Windows.Forms;

namespace VolumeController
{
    public static class WindowsStartupManager
    {
        public const string ShortcutFileName = "Controle de Volume.lnk";

        public static string StartupShortcutPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                    ShortcutFileName);
            }
        }

        public static bool IsEnabled()
        {
            return File.Exists(StartupShortcutPath);
        }

        public static void SetEnabled(bool enabled)
        {
            string shortcutPath = StartupShortcutPath;

            if (!enabled)
            {
                if (File.Exists(shortcutPath))
                {
                    File.Delete(shortcutPath);
                }
                return;
            }

            string exePath = Application.ExecutablePath;
            string workingDir = Path.GetDirectoryName(exePath);
            if (string.IsNullOrEmpty(workingDir))
            {
                workingDir = AppDomain.CurrentDomain.BaseDirectory;
            }

            CreateShortcut(shortcutPath, exePath, "--background", workingDir, "Controle de Volume do Windows");
        }

        public static void CreateShortcut(
            string shortcutPath,
            string targetPath,
            string arguments,
            string workingDirectory,
            string description)
        {
            string directory = Path.GetDirectoryName(shortcutPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            IShellLinkW link = (IShellLinkW)new ShellLinkComObject();
            try
            {
                link.SetPath(targetPath);
                if (!string.IsNullOrEmpty(arguments))
                {
                    link.SetArguments(arguments);
                }

                if (!string.IsNullOrEmpty(workingDirectory))
                {
                    link.SetWorkingDirectory(workingDirectory);
                }

                if (!string.IsNullOrEmpty(description))
                {
                    link.SetDescription(description);
                }

                IPersistFile file = (IPersistFile)link;
                file.Save(shortcutPath, false);
            }
            finally
            {
                Marshal.ReleaseComObject(link);
            }
        }

        [ComImport]
        [Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLinkComObject
        {
        }

        [ComImport]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("000214F9-0000-0000-C000-000000000046")]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, IntPtr pfd, uint fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            void GetHotkey(out ushort pwHotkey);
            void SetHotkey(ushort wHotkey);
            void GetShowCmd(out int piShowCmd);
            void SetShowCmd(int iShowCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
            void Resolve(IntPtr hwnd, uint fFlags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }
    }
}
