using System;
using System.Collections.Generic;

namespace WindoX11Toys
{
    /// <summary>
    /// Listens to the events that Windows sends when windows appear, disappear, move or change
    /// their order, so that nobody has to look all the time. The events arrive as messages in
    /// this program; nothing is loaded into others.
    /// </summary>
    internal sealed class WindowWatch : IDisposable
    {
        const uint EVENT_SYSTEM_FOREGROUND = 3, EVENT_SYSTEM_MINIMIZESTART = 0x16, EVENT_SYSTEM_MINIMIZEEND = 0x17,
            EVENT_OBJECT_DESTROY = 0x8001, EVENT_OBJECT_REORDER = 0x8004, EVENT_OBJECT_LOCATIONCHANGE = 0x800B,
            EVENT_OBJECT_CLOAKED = 0x8017, EVENT_OBJECT_UNCLOAKED = 0x8018;
        const uint OutOfContext = 0, SkipOwnProcess = 2;
        const uint GA_PARENT = 1;

        /// <summary>The windows that matter now. Set by the owner; others are ignored when they move or go.</summary>
        public readonly HashSet<IntPtr> Known = new HashSet<IntPtr>();

        /// <summary>False if Windows does not let us listen.</summary>
        public bool Listening { get; private set; }

        /// <summary>Something has changed since this was last set to false.</summary>
        public bool Changed;

        /// <summary>A known window has moved since this was last set to false.</summary>
        public bool Moved;

        /// <summary>Raised for each change.</summary>
        public event Action Stirred;

        readonly Native.WinEventProc callback;      // must stay alive as long as the hooks
        readonly List<IntPtr> hooks = new List<IntPtr>();
        readonly IntPtr root = Native.GetDesktopWindow();

        public WindowWatch()
        {
            callback = OnEvent;
            Listening = Listen(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND) &
                Listen(EVENT_SYSTEM_MINIMIZESTART, EVENT_SYSTEM_MINIMIZEEND) &
                Listen(EVENT_OBJECT_DESTROY, EVENT_OBJECT_REORDER) &
                Listen(EVENT_OBJECT_LOCATIONCHANGE, EVENT_OBJECT_LOCATIONCHANGE) &
                Listen(EVENT_OBJECT_CLOAKED, EVENT_OBJECT_UNCLOAKED);
            if (!Listening) Dispose();
        }

        bool Listen(uint first, uint last)
        {
            IntPtr hook = Native.SetWinEventHook(first, last, IntPtr.Zero, callback, 0, 0, OutOfContext | SkipOwnProcess);
            if (hook != IntPtr.Zero) hooks.Add(hook);
            return hook != IntPtr.Zero;
        }

        // Many of these are about the mouse pointer, buttons and the like. Leave quickly.
        void OnEvent(IntPtr hook, uint what, IntPtr h, int part, int child, uint thread, uint time)
        {
            if (h == IntPtr.Zero || child != 0) return;
            if (what == EVENT_OBJECT_REORDER) { if (h != root) return; }       // the order of the top-level windows
            else if (part != 0) return;                                        // not the window itself
            else if (what == EVENT_OBJECT_LOCATIONCHANGE || what == EVENT_OBJECT_DESTROY)
            {
                if (!Known.Contains(h)) return;
                Moved = true;
            }
            else if (Native.GetAncestor(h, GA_PARENT) != root) return;
            Changed = true;
            if (Stirred != null) Stirred();
        }

        public void Dispose()
        {
            foreach (IntPtr h in hooks) Native.UnhookWinEvent(h);
            hooks.Clear();
        }
    }
}
