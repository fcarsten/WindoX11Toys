using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;

namespace WindoX11Toys.XNeko
{
    /// <summary>
    /// Knows where the desktop icons are. Asks Explorer through its documented interfaces, and on
    /// a thread of its own because Explorer may take its time. If anything goes wrong there are
    /// just no icons.
    /// </summary>
    internal sealed class DesktopIcons
    {
        const int EveryMs = 2000;
        volatile List<Rectangle> found = new List<Rectangle>();
        volatile bool asking;
        double next = -1e9;

        /// <summary>The pictures without their names, in screen pixels. A new list after each look.</summary>
        public List<Rectangle> Found { get { return found; } }

        /// <summary>Looks again if it is time.</summary>
        public void Refresh(double nowMs)
        {
            if (asking || nowMs < next) return;
            next = nowMs + EveryMs;
            asking = true;
            var t = new Thread(() =>
            {
                try { found = Ask(); }
                catch (Exception) { found = new List<Rectangle>(); }     // no Explorer, for example
                finally { asking = false; }
            }) { IsBackground = true, Name = "desktop icons" };
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }

        static List<Rectangle> Ask()
        {
            var list = new List<Rectangle>();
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
                    folder.Item(i, out item);
                    try { folder.GetItemPosition(item, out at); }
                    finally { Marshal.FreeCoTaskMem(item); }
                    Native.ClientToScreen(icons, ref at);
                    list.Add(new Rectangle(at.X, at.Y, size, size));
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
