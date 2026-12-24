using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WindoX11Toys
{
    /// <summary>
    /// Knows when the toys should take a rest. While nobody can see them, because the PC is
    /// locked or the display is off, they stop altogether. While energy saver is on they
    /// stand still. Uses documented notifications only; without them the toys just carry on.
    /// </summary>
    internal static class Rest
    {
        // From winnt.h. Windows 11 24H2 replaced the first of the two for energy saver.
        static readonly Guid BatterySaver = new Guid("E00958C0-C213-4ACE-AC77-FECCED2EEEA5");
        static readonly Guid EnergySaver = new Guid("550E8400-E29B-41D4-A716-446655440000");
        static readonly Guid SessionDisplay = new Guid("2B84C20E-AD23-4DDF-93DB-05FFBD7EFCA5");

        static ToyOptions opt;
        static Listener listener;
        static bool locked, disconnected, displayOff, batterySaver, energySaver;

        /// <summary>Raised when any of the properties may have changed.</summary>
        public static event Action Changed;

        /// <summary>True while nobody can see the toys.</summary>
        public static bool Away { get { return locked || disconnected || displayOff; } }

        /// <summary>True while the toys should save energy by standing still.</summary>
        public static bool Saving { get { return (batterySaver || energySaver) && opt != null && !opt.IgnoreSaver; } }

        // Its name depends on the version of Windows.
        static string Saver { get { return energySaver ? "energy saver" : "battery saver"; } }

        public static string Status { get { return Saving ? "Resting while " + Saver + " is on" : null; } }

        /// <summary>For a notice to the user.</summary>
        public static string Explanation(string program)
        {
            return "It stands still while " + Saver + " is on, and goes on by itself afterwards. Click here to keep " + program + " going anyway.";
        }

        public static bool IgnoreSaver
        {
            get { return opt.IgnoreSaver; }
            set { opt.IgnoreSaver = value; RaiseChanged(); }
        }

        public static void Start(ToyOptions options)
        {
            opt = options;
            listener = new Listener();
        }

        public static void Stop()
        {
            if (listener != null) listener.Dispose();
            listener = null;
        }

        static void RaiseChanged() { if (Changed != null) Changed(); }

        static void OnSession(int what)
        {
            switch (what)
            {
                case 1: case 3: disconnected = false; break;     // connected, at the PC or remotely
                case 2: case 4: disconnected = true; break;      // another user took over, for example
                case 7: locked = true; break;
                case 8: locked = false; break;
                default: return;
            }
            RaiseChanged();
        }

        static void OnPower(Guid setting, int value)
        {
            if (setting == SessionDisplay) displayOff = value == 0;      // 2 is dimmed
            else if (setting == BatterySaver) batterySaver = value != 0;
            else if (setting == EnergySaver) energySaver = value != 0;
            else return;
            RaiseChanged();
        }

        /// <summary>A window that is never shown and receives the notifications.</summary>
        sealed class Listener : NativeWindow, IDisposable
        {
            const int WM_POWERBROADCAST = 0x218, PBT_POWERSETTINGCHANGE = 0x8013, WM_WTSSESSION_CHANGE = 0x2B1;

            readonly IntPtr[] settings = new IntPtr[3];
            readonly Timer retry = new Timer { Interval = 30000 };
            bool sessions;

            public Listener()
            {
                CreateHandle(new CreateParams { Caption = "WindoX11Toys.Rest" });
                // Windows answers each of these with the current value.
                Guid[] wanted = { SessionDisplay, BatterySaver, EnergySaver };
                for (int i = 0; i < wanted.Length; i++)
                    settings[i] = Native.RegisterPowerSettingNotification(Handle, ref wanted[i], 0);
                // This one can fail if it is too early after the PC was started.
                sessions = Native.WTSRegisterSessionNotification(Handle, 0);
                retry.Tick += delegate
                {
                    sessions = sessions || Native.WTSRegisterSessionNotification(Handle, 0);
                    retry.Enabled = !sessions;
                };
                retry.Enabled = !sessions;
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_WTSSESSION_CHANGE) OnSession((int)m.WParam);
                else if (m.Msg == WM_POWERBROADCAST && (int)m.WParam == PBT_POWERSETTINGCHANGE && m.LParam != IntPtr.Zero)
                {
                    // A GUID, the length of the data, and the data.
                    if (Marshal.ReadInt32(m.LParam, 16) >= 4)
                        OnPower((Guid)Marshal.PtrToStructure(m.LParam, typeof(Guid)), Marshal.ReadInt32(m.LParam, 20));
                    m.Result = (IntPtr)1;
                    return;
                }
                base.WndProc(ref m);
            }

            public void Dispose()
            {
                retry.Dispose();
                foreach (IntPtr s in settings) if (s != IntPtr.Zero) Native.UnregisterPowerSettingNotification(s);
                if (sessions) Native.WTSUnRegisterSessionNotification(Handle);
                DestroyHandle();
            }
        }
    }
}
