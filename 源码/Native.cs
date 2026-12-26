using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Diagnostics;

namespace HongYing {
internal static class Win {
    public const int Normal = 32512, Text = 32513, Wait = 32514, Hand = 32649, Starting = 32650;
    [StructLayout(LayoutKind.Sequential)] public struct Icon {
        public int isIcon, x, y;
        public IntPtr mask, color;
    }
    [StructLayout(LayoutKind.Sequential)] public struct Info {
        public int size, flags;
        public IntPtr cursor;
        public Point pos;
    }
    [StructLayout(LayoutKind.Sequential)] public struct Blend {
        public byte op, flags, alpha, format;
    }
    [StructLayout(LayoutKind.Sequential)] public struct Dib {
        public uint size;
        public int w, h;
        public ushort planes, bpp;
        public uint comp, bytes;
        public int xres, yres;
        public uint used, important;
    }
    [DllImport("user32.dll",SetLastError=true)] public static extern IntPtr LoadCursor(IntPtr mod,IntPtr id);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool SetSystemCursor(IntPtr cur, int id);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool GetCursorInfo(ref Info ci);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool GetIconInfo(IntPtr cur,out Icon ii);
    [DllImport("user32.dll",SetLastError=true)] public static extern IntPtr CopyIcon(IntPtr cur);
    [DllImport("user32.dll",SetLastError=true)] public static extern IntPtr CreateIconIndirect(ref Icon icon);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool DestroyCursor(IntPtr cur);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool SystemParametersInfo(uint action,uint param,IntPtr value,uint flags);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool ShowWindow(IntPtr hwnd,int command);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after,int x,int y,int w,int h,uint flags);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,ref Point pos,ref Size size,IntPtr src,ref Point start,uint key,ref Blend blend,uint flags);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Point point);
    [DllImport("gdi32.dll",SetLastError=true)] public static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32.dll",SetLastError=true)] public static extern IntPtr CreateDIBSection(IntPtr hdc,ref Dib header,uint usage,out IntPtr bits,IntPtr section,uint offset);
    [DllImport("gdi32.dll",SetLastError=true)] public static extern IntPtr CreateBitmap(int w, int h,uint planes,uint bpp,byte[] bytes);
    [DllImport("gdi32.dll",SetLastError=true)] public static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
    [DllImport("gdi32.dll",SetLastError=true)] public static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll",SetLastError=true)] public static extern bool DeleteDC(IntPtr hdc);
    [DllImport("kernel32.dll",SetLastError=true)] public static extern bool SetProcessShutdownParameters(int level,int flags);
    [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(int period);
    [DllImport("winmm.dll")] public static extern uint timeEndPeriod(int period);
    public static IntPtr Load(int id) { return LoadCursor(IntPtr.Zero,new IntPtr(id)); }
    public static Info Current() {
        Info ci = new Info(); ci.size = Marshal.SizeOf(typeof(Info));
        if (!GetCursorInfo(ref ci)) ci.flags = 0;
        return ci;
    }
    public static void Check(bool ok) { if(!ok) throw new Win32Exception(Marshal.GetLastWin32Error()); }
    public static void Free(ref Icon icon) {
        if (icon.color!=IntPtr.Zero) DeleteObject(icon.color);
        if (icon.mask!=IntPtr.Zero) DeleteObject(icon.mask);
    }
    public static Size Measure(IntPtr cur,out Point tip) {
        Win.Icon i; tip=Point.Empty;
        if(!GetIconInfo(cur,out i)) return Size.Empty;
        try {
            tip=new Point(i.x,i.y);
            using (Bitmap img=Bitmap.FromHbitmap(i.color!=IntPtr.Zero?i.color:i.mask))
                return new Size(img.Width,img.Height/(i.color==IntPtr.Zero?2:1));
        } finally { Free(ref i); }
    }
    public static IntPtr Surface(int w,int h,out IntPtr bits) {
        Dib b=new Dib(); b.size=40; b.w=w; b.h=-h; b.planes=1; b.bpp=32;
        IntPtr handle=CreateDIBSection(IntPtr.Zero,ref b,0,out bits,IntPtr.Zero,0);
        Check(handle!=IntPtr.Zero);
        return handle;
    }
}
}
