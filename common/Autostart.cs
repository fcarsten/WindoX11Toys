using System;
using System.Reflection;
using Microsoft.Win32;

namespace WindoX11Toys
{
    /// <summary>The per-user "start at sign-in" entry, also shown in Task Manager under Startup apps.</summary>
    internal static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        const double DelayMinutes = 5;

        static string Exe { get { return "\"" + Assembly.GetExecutingAssembly().Location + "\""; } }

        public static bool IsEnabled(string name)
        {
            using (RegistryKey run = Registry.CurrentUser.OpenSubKey(RunKey))
            {
                string command = run == null ? null : run.GetValue(name) as string;
                // An entry for a copy that has since been moved does not count.
                if (command == null || !command.StartsWith(Exe, StringComparison.OrdinalIgnoreCase)) return false;
            }
            using (RegistryKey approved = Registry.CurrentUser.OpenSubKey(ApprovedKey))
            {
                // Task Manager and Settings switch an entry off by making the first byte odd.
                var state = approved == null ? null : approved.GetValue(name) as byte[];
                return state == null || state.Length == 0 || state[0] % 2 == 0;
            }
        }

        public static void Enable(string name, ToyOptions current)
        {
            string command = Exe + " " + current.ToArguments(DelayMinutes);
            // Windows ignores longer entries.
            if (command.Length > 260) throw new System.IO.IOException("The path of " + name + ".exe is too long. Move it to a shorter folder.");
            using (RegistryKey run = Registry.CurrentUser.CreateSubKey(RunKey))
                run.SetValue(name, command);
            ClearApproval(name);
        }

        public static void Disable(string name)
        {
            using (RegistryKey run = Registry.CurrentUser.OpenSubKey(RunKey, true))
                if (run != null) run.DeleteValue(name, false);
            ClearApproval(name);
        }

        static void ClearApproval(string name)
        {
            using (RegistryKey approved = Registry.CurrentUser.OpenSubKey(ApprovedKey, true))
                if (approved != null) approved.DeleteValue(name, false);
        }
    }
}
