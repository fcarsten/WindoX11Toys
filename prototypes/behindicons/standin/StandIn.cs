using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

/// <summary>
/// A small window built like the Windows 11 desktop, to test behindicons without touching the
/// real one. Prints its handle and takes commands: front, rebuild, lose,
/// over, extra, hang, exit. With the argument bare there is no window for the wallpaper until it is
/// asked for or the command rebuild. With the argument deaf it does not react to being asked.
/// With the argument legacy it has the layout from before Windows 11 24H2.
/// </summary>
static class StandIn
{
    delegate IntPtr WndProc(IntPtr h, uint m, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WNDCLASS { public uint Style; public WndProc Proc; public int A, B; public IntPtr Instance, Icon, Cursor, Brush; public string Menu, Name; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClass(ref WNDCLASS c);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex, string cls, string name, int style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr p);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr DefWindowProc(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int t, uint f);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint c);
    [DllImport("gdi32.dll")] static extern IntPtr CreateSolidBrush(uint c);

    static readonly WndProc proc = DefWindowProc, hostProc = HostProc;
    static bool deaf;
    static IntPtr host, icons, wallpaper;

    static IntPtr HostProc(IntPtr h, uint m, IntPtr w, IntPtr l)
    {
        if (m == 0x052C)
        {
            Console.WriteLine("asked " + w + " " + l);
            if (!deaf && wallpaper == IntPtr.Zero && w == (IntPtr)0xD && l == (IntPtr)1) MakeWallpaper();
            return IntPtr.Zero;
        }
        return DefWindowProc(h, m, w, l);
    }

    static void Register(string name, uint color)
    {
        var c = new WNDCLASS { Proc = name == "StandInDesktop" ? hostProc : proc, Name = name, Brush = CreateSolidBrush(color) };
        RegisterClass(ref c);
    }

    static IntPtr Child(string cls, int ex, int w, int h)
    {
        IntPtr c = CreateWindowEx(ex, cls, "", 0x50000000, 0, 0, w, h, host, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        if (c == IntPtr.Zero) throw new System.ComponentModel.Win32Exception();
        return c;
    }

    [STAThread]
    static void Main(string[] args)
    {
        deaf = args.Length > 0 && args[0] == "deaf";
        Register("StandInDesktop", 0); Register("WorkerW", 0x806040); Register("SHELLDLL_DefView", 0xFF00FF); Register("Icon", 0x40FFFF);
        // Topmost, not activated, not on the taskbar; the third style is what the real one has.
        host = CreateWindowEx(8 | 0x80 | 0x8000000 | (args.Length > 0 && args[0] == "legacy" ? 0 : 0x200000), "StandInDesktop", "", unchecked((int)0x90000000), 40, 900, 360, 240, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        icons = Child("SHELLDLL_DefView", 0x80000, 360, 240);
        SetLayeredWindowAttributes(icons, 0xFF00FF, 255, 1);          // only the "icon" is opaque
        CreateWindowEx(0, "Icon", "", 0x50000000, 150, 60, 60, 60, icons, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        if (args.Length == 0 || (args[0] != "bare" && !deaf)) MakeWallpaper();
        Console.WriteLine(host.ToInt64());
        var ui = new WindowsFormsSynchronizationContext();
        var reader = new Thread(() =>
        {
            for (string line = Console.ReadLine(); line != null; line = Console.ReadLine()) { string l = line; ui.Send(o => Do(l), null); }
            Environment.Exit(0);
        }) { IsBackground = true };
        reader.Start();
        Application.Run();
    }

    static void MakeWallpaper()
    {
        wallpaper = Child("WorkerW", 0x80000, 360, 240);
        SetLayeredWindowAttributes(wallpaper, 0, 255, 2);
        SetWindowPos(wallpaper, (IntPtr)1, 0, 0, 0, 0, 0x13);
    }

    static void Do(string command)
    {
        switch (command)
        {
            case "front":                  // brings the window that is behind the icons to the front
                SetWindowPos(GetWindow(icons, 2), IntPtr.Zero, 0, 0, 0, 0, 0x13); break;
            case "rebuild":
                if (wallpaper != IntPtr.Zero) DestroyWindow(wallpaper);
                MakeWallpaper(); break;
            case "lose": DestroyWindow(wallpaper); wallpaper = IntPtr.Zero; break;
            case "extra": Child("Icon", 0, 5, 5); break;
            case "over": SetWindowPos(wallpaper, icons, 0, 0, 0, 0, 0x13); break;       // directly behind the icons
            case "hang": Thread.Sleep(3000); break;
            case "exit": Environment.Exit(0); break;
        }
        Console.WriteLine("done " + command);
    }
}
