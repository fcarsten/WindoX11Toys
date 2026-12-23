using System;
using System.Reflection;
using Microsoft.Win32;

namespace WinRoach
{
    /// <summary>The per-user "start at sign-in" entry, also shown in Task Manager under Startup apps.</summary>
    internal static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        const string Name = "xroach";
        const double DelayMinutes = 5;

        static string Exe { get { return "\"" + Assembly.GetExecutingAssembly().Location + "\""; } }

        public static bool Enabled
        {
            get
            {
                using (RegistryKey run = Registry.CurrentUser.OpenSubKey(RunKey))
                {
                    string command = run == null ? null : run.GetValue(Name) as string;
                    // An entry for a copy that has since been moved does not count.
                    if (command == null || !command.StartsWith(Exe, StringComparison.OrdinalIgnoreCase)) return false;
                }
                using (RegistryKey approved = Registry.CurrentUser.OpenSubKey(ApprovedKey))
                {
                    // Task Manager and Settings switch an entry off by making the first byte odd.
                    var state = approved == null ? null : approved.GetValue(Name) as byte[];
                    return state == null || state.Length == 0 || state[0] % 2 == 0;
                }
            }
        }

        public static void Enable(Options current)
        {
            string command = Exe + " " + current.ToArguments(DelayMinutes);
            // Windows ignores longer entries.
            if (command.Length > 260) throw new System.IO.IOException("The path of xroach.exe is too long. Move it to a shorter folder.");
            using (RegistryKey run = Registry.CurrentUser.CreateSubKey(RunKey))
                run.SetValue(Name, command);
            ClearApproval();
        }

        public static void Disable()
        {
            using (RegistryKey run = Registry.CurrentUser.OpenSubKey(RunKey, true))
                if (run != null) run.DeleteValue(Name, false);
            ClearApproval();
        }

        static void ClearApproval()
        {
            using (RegistryKey approved = Registry.CurrentUser.OpenSubKey(ApprovedKey, true))
                if (approved != null) approved.DeleteValue(Name, false);
        }
    }
}
