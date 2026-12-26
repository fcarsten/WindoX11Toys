using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace WindoX11Toys
{
    internal struct DesktopIcon : IEquatable<DesktopIcon>
    {
        /// <summary>The picture without the name, in screen pixels.</summary>
        public Rectangle Picture;
        /// <summary>Stays the same when the icon is moved. Negative, so it is never the handle of a window.</summary>
        public IntPtr Id;

        public bool Equals(DesktopIcon other) { return Picture == other.Picture && Id == other.Id; }
    }

    /// <summary>
    /// Knows where the desktop icons are. Asks Explorer through its documented interfaces, and on
    /// a thread of its own because Explorer may take its time. If anything goes wrong there are
    /// just no icons.
    /// </summary>
    internal sealed class DesktopIcons
    {
        // Someone who moves icons should not have to wait for a reaction.
        const int EveryMs = 2000, SoonMs = 200, RecentMs = 1500, IdleMs = 20000;
        readonly object gate = new object();
        bool wanted, running;                // guarded by gate
        volatile List<DesktopIcon> found = new List<DesktopIcon>();
        volatile bool asking;
        double last = -1e9;

        /// <summary>A new list after each change.</summary>
        public List<DesktopIcon> Found { get { return found; } }

        /// <summary>Looks again if it is time.</summary>
        public void Refresh(double nowMs)
        {
            if (asking || nowMs < last + SoonMs || (nowMs < last + EveryMs && !DesktopInUse())) return;
            last = nowMs;
            asking = true;
            lock (gate)
            {
                wanted = true;
                Monitor.Pulse(gate);
                if (running) return;
                running = true;
            }
            var t = new Thread(Work) { IsBackground = true, Name = "desktop icons" };
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }

        // One thread for all the questions: the handles of a thread that has ended stay open until
        // the next garbage collection, and that can take hours. It ends when nobody asks any more.
        void Work()
        {
            while (true)
            {
                lock (gate)
                {
                    while (!wanted)
                        if (!Monitor.Wait(gate, IdleMs) && !wanted)
                        {
                            running = false;
                            return;
                        }
                    wanted = false;
                }
                List<DesktopIcon> now;
                try { now = Ask(); }
                catch (Exception) { now = new List<DesktopIcon>(); }     // no Explorer, for example
                if (!now.SequenceEqual(found)) found = now;
                asking = false;
            }
        }

        // To move icons, the desktop has to be the active window.
        static bool DesktopInUse()
        {
            IntPtr h = Native.GetForegroundWindow();
            if (h == IntPtr.Zero) return false;
            if (h != Native.GetShellWindow())
            {
                string cls = Native.ClassOf(h);
                if (cls != "Progman" && cls != "WorkerW") return false;
            }
            var input = new Native.LASTINPUTINFO { Size = 8 };
            return Native.GetLastInputInfo(ref input) && unchecked((uint)Environment.TickCount - input.Time) < RecentMs;
        }

        // A checksum of what Explorer calls the item. It has no other meaning.
        static IntPtr IdOf(IntPtr item)
        {
            uint sum = 2166136261;
            for (int at = 0, size; (size = (ushort)Marshal.ReadInt16(item, at)) > 1; at += size)
                for (int i = 0; i < size; i++) sum = unchecked((sum ^ Marshal.ReadByte(item, at + i)) * 16777619);
            return (IntPtr)(-1 - (int)(sum & 0x3FFFFFFF));
        }

        static List<DesktopIcon> Ask()
        {
            var list = new List<DesktopIcon>();
            var held = new List<object>();
            try
            {
                var windows = (IShellWindows)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
                held.Add(windows);
                object here = 0, root = null, desktop, browser, view;     // 0 is the desktop folder
                int hwnd;
                const int SWC_DESKTOP = 8, SWFO_NEEDDISPATCH = 1;
                if (windows.FindWindowSW(ref here, ref root, SWC_DESKTOP, out hwnd, SWFO_NEEDDISPATCH, out desktop) != 0 || desktop == null) return list;
                held.Add(desktop);
                Guid service = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"), id = typeof(IShellBrowser).GUID;     // STopLevelBrowser
                ((IServiceProvider)desktop).QueryService(ref service, ref id, out browser);
                held.Add(browser);
                ((IShellBrowser)browser).QueryActiveShellView(out view);
                held.Add(view);

                IntPtr window;
                ((IShellView)view).GetWindow(out window);
                IntPtr icons = Native.FindWindowEx(window, IntPtr.Zero, "SysListView32", null);
                if (icons == IntPtr.Zero) icons = window;
                var folder = (IFolderView2)view;
                uint flags;
                const uint FWF_NOICONS = 0x1000, SVGIO_ALLVIEW = 2;
                folder.GetCurrentFolderFlags(out flags);
                if ((flags & FWF_NOICONS) != 0 || !Native.IsWindowVisible(icons)) return list;
                int mode, size, count;
                folder.GetViewModeAndIconSize(out mode, out size);
                folder.ItemCount(SVGIO_ALLVIEW, out count);
                for (int i = 0; i < Math.Min(count, 500); i++)
                {
                    IntPtr item;
                    Native.POINT at;
                    IntPtr name;
                    folder.Item(i, out item);
                    try { folder.GetItemPosition(item, out at); name = IdOf(item); }
                    finally { Marshal.FreeCoTaskMem(item); }
                    Native.ClientToScreen(icons, ref at);
                    list.Add(new DesktopIcon { Picture = new Rectangle(at.X, at.Y, size, size), Id = name });
                }
                return list;
            }
            finally { foreach (object o in held) if (o != null) Marshal.ReleaseComObject(o); }
        }

        // Only the methods with names are used. The others keep the places in the tables.

        [ComImport, Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
        interface IShellWindows
        {
            void A1(); void A2(); void A3(); void A4(); void A5(); void A6(); void A7(); void A8();
            [PreserveSig] int FindWindowSW(ref object location, ref object root, int kind, out int hwnd, int options, [MarshalAs(UnmanagedType.IDispatch)] out object found);
        }

        [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IServiceProvider
        {
            void QueryService(ref Guid service, ref Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object found);
        }

        [ComImport, Guid("000214E3-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellView { void GetWindow(out IntPtr hwnd); }

        [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellBrowser
        {
            void A1(); void A2(); void A3(); void A4(); void A5(); void A6(); void A7(); void A8(); void A9(); void A10(); void A11(); void A12();
            void QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object view);
        }

        [ComImport, Guid("1AF3A467-214F-4298-908E-06B03E0B39F9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFolderView2
        {
            void A1(); void A2(); void A3();
            void Item(int index, out IntPtr item);
            void ItemCount(uint what, out int count);
            void A6(); void A7(); void A8();
            void GetItemPosition(IntPtr item, out Native.POINT at);
            void A10(); void A11(); void A12(); void A13(); void A14();
            void B1(); void B2(); void B3(); void B4(); void B5(); void B6(); void B7(); void B8();
            void GetCurrentFolderFlags(out uint flags);
            void B10(); void B11(); void B12(); void B13(); void B14(); void B15(); void B16(); void B17(); void B18(); void B19();
            void GetViewModeAndIconSize(out int mode, out int size);
        }
    }
}
