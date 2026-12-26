using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;

namespace WindoX11Toys
{
    /// <summary>
    /// Shows a picture with transparency in a window by means of DirectComposition, which is
    /// documented. The usual UpdateLayeredWindow reports success for a window on the desktop
    /// of Windows 11 24H2, but nothing appears.
    ///
    /// The interfaces are called through their tables, as there is no wrapper for them in .NET.
    /// </summary>
    internal sealed class Compositor : IDisposable
    {
        const int DXGI_FORMAT_B8G8R8A8_UNORM = 87, DXGI_ALPHA_MODE_PREMULTIPLIED = 1, D3D11_CREATE_DEVICE_BGRA_SUPPORT = 0x20;
        const int Hardware = 1, Warp = 5;

        [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr adapter, int type, IntPtr software, int flags, IntPtr levels, uint count, uint sdk, out IntPtr device, out int level, out IntPtr context);
        [DllImport("dcomp.dll")] static extern int DCompositionCreateDevice(IntPtr dxgi, ref Guid iid, out IntPtr device);

        [StructLayout(LayoutKind.Sequential)] struct Box { public int Left, Top, Front, Right, Bottom, Back; }
        [StructLayout(LayoutKind.Sequential)] struct TextureKind { public int Width, Height, Levels, Count, Format, Samples, Quality, Usage, Bind, Access, Other; }

        delegate int Plain(IntPtr self);
        delegate int TakeOne(IntPtr self, IntPtr a);
        delegate int GetOne(IntPtr self, out IntPtr result);
        delegate int GetTarget(IntPtr self, IntPtr hwnd, int topmost, out IntPtr result);
        delegate int GetSurface(IntPtr self, uint width, uint height, int format, int alpha, out IntPtr result);
        delegate int BeginDraw(IntPtr self, ref Native.RECT part, ref Guid iid, out IntPtr texture, out Native.POINT at);
        delegate int MakeTexture(IntPtr self, ref TextureKind kind, IntPtr data, out IntPtr texture);
        delegate void CopyPart(IntPtr self, IntPtr to, uint toSub, uint x, uint y, uint z, IntPtr from, uint fromSub, ref Box box);
        delegate void Upload(IntPtr self, IntPtr texture, uint sub, ref Box box, IntPtr data, uint rowBytes, uint sliceBytes);

        static T Method<T>(IntPtr o, int index) where T : class
        {
            IntPtr table = Marshal.ReadIntPtr(o);
            return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(table, index * IntPtr.Size), typeof(T));
        }

        static void Must(int result, string what)
        {
            if (result < 0) throw new ExternalException(what + " failed", result);
        }

        readonly Size size;
        IntPtr device, context, composition, target, visual, surface, picture;
        Plain commit, endDraw;
        BeginDraw beginDraw;
        Upload upload;
        CopyPart copyPart;
        bool drawn;

        /// <summary>True if the graphics card is used, false if the processor does its work.</summary>
        public bool UsesHardware { get; private set; }

        /// <summary>Throws an ExternalException if it does not work.</summary>
        public Compositor(IntPtr hwnd, Size size)
        {
            this.size = size;
            try { Create(hwnd); }
            catch { Dispose(); throw; }
        }

        void Create(IntPtr hwnd)
        {
            int level;
            UsesHardware = D3D11CreateDevice(IntPtr.Zero, Hardware, IntPtr.Zero, D3D11_CREATE_DEVICE_BGRA_SUPPORT, IntPtr.Zero, 0, 7, out device, out level, out context) >= 0;
            if (!UsesHardware)
                Must(D3D11CreateDevice(IntPtr.Zero, Warp, IntPtr.Zero, D3D11_CREATE_DEVICE_BGRA_SUPPORT, IntPtr.Zero, 0, 7, out device, out level, out context), "Direct3D");
            IntPtr dxgi;
            var dxgiId = new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
            Must(Marshal.QueryInterface(device, ref dxgiId, out dxgi), "IDXGIDevice");
            var compositionId = new Guid("C37EA93A-E7AA-450D-B16F-9746CB0407F3");
            try { Must(DCompositionCreateDevice(dxgi, ref compositionId, out composition), "DirectComposition"); }
            finally { Marshal.Release(dxgi); }
            Must(Method<GetTarget>(composition, 6)(composition, hwnd, 1, out target), "CreateTargetForHwnd");
            Must(Method<GetOne>(composition, 7)(composition, out visual), "CreateVisual");
            Must(Method<GetSurface>(composition, 8)(composition, (uint)size.Width, (uint)size.Height, DXGI_FORMAT_B8G8R8A8_UNORM, DXGI_ALPHA_MODE_PREMULTIPLIED, out surface), "CreateSurface");
            Must(Method<TakeOne>(visual, 15)(visual, surface), "SetContent");
            Must(Method<TakeOne>(target, 3)(target, visual), "SetRoot");
            commit = Method<Plain>(composition, 3);
            beginDraw = Method<BeginDraw>(surface, 3);
            endDraw = Method<Plain>(surface, 4);
            upload = Method<Upload>(context, 48);
            copyPart = Method<CopyPart>(context, 46);
            const int ForShaders = 8;
            var kind = new TextureKind { Width = size.Width, Height = size.Height, Levels = 1, Count = 1, Format = DXGI_FORMAT_B8G8R8A8_UNORM, Samples = 1, Bind = ForShaders };
            Must(Method<MakeTexture>(device, 5)(device, ref kind, IntPtr.Zero, out picture), "CreateTexture2D");
        }

        /// <summary>
        /// Shows the changed parts of the picture, which has rows of premultiplied BGRA. Throws like the constructor.
        ///
        /// The graphics driver keeps what it is sent for some frames, so large parts cost much memory.
        /// Opening the surface for every small part costs much time. So the small parts go to a
        /// second picture on the graphics card, and the card copies the area around them.
        /// </summary>
        public void Present(IntPtr pixels, List<Rectangle> changed)
        {
            const int Few = 8;
            var all = new Rectangle(Point.Empty, size);
            if (!drawn) changed = new List<Rectangle> { all };
            Rectangle around = Rectangle.Empty;
            foreach (Rectangle r in changed)
            {
                Rectangle part = Rectangle.Intersect(r, all);
                if (part.Width <= 0 || part.Height <= 0) continue;
                Box box = BoxOf(part);
                upload(context, picture, 0, ref box, pixels + (part.Y * size.Width + part.X) * 4, (uint)size.Width * 4, 0);
                around = around.IsEmpty ? part : Rectangle.Union(around, part);
            }
            if (around.IsEmpty) return;
            if (changed.Count > Few) Copy(around);
            else foreach (Rectangle r in changed) Copy(Rectangle.Intersect(r, all));
            Must(commit(composition), "Commit");
            drawn = true;
        }

        static Box BoxOf(Rectangle r) { return new Box { Left = r.Left, Top = r.Top, Front = 0, Right = r.Right, Bottom = r.Bottom, Back = 1 }; }

        // From the second picture to the window.
        void Copy(Rectangle r)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            var part = new Native.RECT { Left = r.Left, Top = r.Top, Right = r.Right, Bottom = r.Bottom };
            var textureId = new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c");
            IntPtr texture;
            Native.POINT at;
            Must(beginDraw(surface, ref part, ref textureId, out texture, out at), "BeginDraw");
            Box box = BoxOf(r);
            copyPart(context, texture, 0, (uint)at.X, (uint)at.Y, 0, picture, 0, ref box);
            Marshal.Release(texture);
            Must(endDraw(surface), "EndDraw");
        }

        static void Free(ref IntPtr o) { if (o != IntPtr.Zero) Marshal.Release(o); o = IntPtr.Zero; }

        public void Dispose()
        {
            Free(ref picture);
            Free(ref surface);
            Free(ref visual);
            Free(ref target);
            Free(ref composition);
            Free(ref context);
            Free(ref device);
        }
    }
}
