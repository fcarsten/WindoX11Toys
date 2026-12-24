using System;
using System.Globalization;
using System.Reflection;
using Microsoft.Win32;

namespace WindoX11Toys
{
    /// <summary>The per-user "start at sign-in" entry, also shown in Task Manager under Startup apps.
    /// Except for the delay it starts the program without options, so with the user's settings.</summary>
    internal static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

        static string Exe { get { return "\"" + Assembly.GetExecutingAssembly().Location + "\""; } }

        static string EntryFor(double delay) { return Exe + (delay > 0 ? " -delay " + delay.ToString(CultureInfo.InvariantCulture) : ""); }

        // An entry for a copy that has since been moved does not count.
        static string OwnEntry(string name)
        {
            using (RegistryKey run = Registry.CurrentUser.OpenSubKey(RunKey))
            {
                string command = run == null ? null : run.GetValue(name) as string;
                return command != null && command.StartsWith(Exe, StringComparison.OrdinalIgnoreCase) ? command : null;
            }
        }

        /// <summary>
        /// Up to version 1.0.0 the options were in the entry. Returns them if they still are,
        /// otherwise null.
        /// </summary>
        public static string OldArguments(string name, double delay)
        {
            string entry = StorePackage.Exists ? null : OwnEntry(name);
            return entry == null || entry.Equals(EntryFor(delay), StringComparison.OrdinalIgnoreCase) ? null : entry.Substring(Exe.Length);
        }

        /// <summary>Takes the options out of an old entry. Does not switch it on or off.</summary>
        public static void Renew(string name, double delay)
        {
            using (RegistryKey run = Registry.CurrentUser.CreateSubKey(RunKey)) run.SetValue(name, EntryFor(delay));
        }

        public static bool IsEnabled(string name)
        {
            if (StorePackage.Exists) return StorePackage.StartsAtSignIn(name);
            if (OwnEntry(name) == null) return false;
            using (RegistryKey approved = Registry.CurrentUser.OpenSubKey(ApprovedKey))
            {
                // Task Manager and Settings switch an entry off by making the first byte odd.
                var state = approved == null ? null : approved.GetValue(name) as byte[];
                return state == null || state.Length == 0 || state[0] % 2 == 0;
            }
        }

        /// <param name="delay">Minutes to wait then.</param>
        public static void Enable(string name, double delay)
        {
            if (StorePackage.Exists) { StorePackage.StartAtSignIn(name, true); return; }
            // Windows ignores longer entries.
            if (EntryFor(delay).Length > 260) throw new System.IO.IOException("The path of " + name + ".exe is too long. Move it to a shorter folder.");
            Renew(name, delay);
            ClearApproval(name);
        }

        public static void Disable(string name)
        {
            if (StorePackage.Exists) { StorePackage.StartAtSignIn(name, false); return; }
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
