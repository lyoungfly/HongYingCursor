using System;
using System.IO;
using System.Reflection;
using System.Drawing;
using System.Drawing.Drawing2D;

using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace HongYing {
public sealed class Spear {
    // A single ImageGen RGBA original is embedded in the executable. Both pointer
    // states share it so that a link hover never shifts the point or the tassel.
    static readonly Bitmap source=LoadArtwork();
    static Bitmap LoadArtwork() {
        using(Stream s=Assembly.GetExecutingAssembly().GetManifestResourceStream("HongYing.Dragon.png")) {
            if(s==null)throw new InvalidDataException("未找到盘龙红缨枪原画。");
            using(Bitmap asset=new Bitmap(s)) {
                Bitmap b=new Bitmap(asset.Width,asset.Height,PixelFormat.Format32bppPArgb);
                using(Graphics g=Graphics.FromImage(b)){
                    g.CompositingMode=CompositingMode.SourceCopy;
                    g.DrawImageUnscaled(asset,0,0);
                }
                return b;
            }
        }
    }
    // The display footprint and the Win32 surface are deliberately independent.
    // In spear coordinates one axis runs along the shaft, the other across it.
    public static int Span(int n) {return 2*(int)Math.Round(n*22.0/56);}
    // Width and position refer to the original normalised spear axis. Keep
    // the tip and butt fixed while reallocating a shorter ferrule to the pole.
    const float BladeRoot=.293f, Socket=.400f, PoleStart=.468f;
    public static float Breadth(int n) {return n*(float)n/Span(n)*1.014f;}
    public static int Tip(int n){return 0;}
    static float Position(float t) {
        if(t<BladeRoot)return t*(.284f/BladeRoot);
        if(t<Socket)return .284f+(t-BladeRoot)*(.161f/(Socket-BladeRoot));
        if(t<PoleStart)return .445f+(t-Socket)*(.09f/(PoleStart-Socket));
        // The end cap reaches the source diagonal at 0.986. Keep the last displayed pixel opaque.
        return .535f+(t-PoleStart)*(.451f/(1-PoleStart));
    }
    static float Profile(float t) {
        float width=.46f+.335f*Smooth(0,.207f,t);
        width+=(.85f-.795f)*Smooth(.24f,.31f,t);
        width-=(.85f-.733f)*Smooth(.42f,.50f,t);
        return width;
    }
    public static PointF Knot(int n) {
        float t=Socket*Span(n), v=.05f*Breadth(n)*Profile(Socket);
        return new PointF(t-v,t+v);
    }


    static readonly byte[] texture=Pixels(source,PixelFormat.Format32bppPArgb);
    static float Clamp(float x){return x<0?0:x>1?1:x;}
    static float Smooth(float lo,float hi,float v){v=Clamp((v-lo)/(hi-lo));return v*v*(3-2*v);}
    static byte ToByte(float v){return (byte)Math.Min(255,Math.Max(0,(int)(v+.5f)));}
    static bool Rigid(float x,float y) {
        if(y<x)return true;
        x*=512;y*=512;
        if(x>=244)return y-x<=27+(x-244)*.148f;
        if(x>=229)return y<=258+(x-229)*.867f;
        if(x>=218)return y<=272-(x-218)*1.273f;
        if(x>=178)return y<=267+(x-178)*.105f;
        return y<=245;
    }
    public static Bitmap Render(int size,bool link,bool rigged=false) {

        Bitmap metal=Resolve(size,Span(size),Breadth(size),link);
        if(rigged)return metal;
        using(metal)return RestFrame(size,metal);
    }
    // Export the very same pose as the desktop renderer at rest, also for .cur.
    public static Bitmap RestFrame(int size,Bitmap metal,bool pendant=false) {
        Tassel pose=new Tassel(size,-1,pendant);
        int origin=pendant?size/2:0;
        pose.Step(0,origin,origin);
        Rectangle rect=pose.Bounds;
        Bitmap composite=new Bitmap(size,size,PixelFormat.Format32bppPArgb);
        using(Bitmap hair=new Bitmap(rect.Width,rect.Height,PixelFormat.Format32bppPArgb)) {
            BitmapData data=hair.LockBits(new Rectangle(0,0,rect.Width,rect.Height),ImageLockMode.WriteOnly,hair.PixelFormat);
            try{pose.Render(data.Scan0,data.Stride);}finally{hair.UnlockBits(data);}
            using(Graphics g=Graphics.FromImage(composite)) {
                g.DrawImageUnscaled(hair,rect.Location);
                g.DrawImageUnscaled(metal,0,0);
            }
        }
        return composite;
    }
    // Each output sample comes directly from the original RGBA texture. The
    // reconstruction sums coverage and radiance independently in linear light.
    internal static Bitmap Resolve(int canvas,int span,float cross,bool link) {
        int width=source.Width,height=source.Height;
        int taps=Math.Max(6,Math.Min(24,(width+span-1)/span));
        int stride=canvas*4;
        float[] data=new float[canvas*stride];
        for(int y=0;y<span;y++)for(int x=0;x<span;x++) {
            if(Math.Abs(x-y)>cross*.22f+2)continue;
            double ar=0,ag=0,ab=0,aa=0;
            for(int sy=0;sy<taps;sy++) for(int sx=0;sx<taps;sx++){
                float u=x+(sx+.5f)/taps, v=y+(sy+.5f)/taps;
                float axis=(u+v)*.5f/span;
                float p=Position(axis),q=(u-v)*.5f/(cross*Profile(axis));
                // A rounded cap avoids clipping the wrapped grip at the canvas edge.
                if(axis>.97f) {
                    float end=(axis-.97f)/.03f;
                    if(end*end+q*q*660f>1)continue;
                }
                float tx=p+q,ty=p-q;
                if(tx<0 || ty<0 || tx>=1 || ty>=1 || !Rigid(tx,ty))continue;
                int i=((int)(ty*height)*width+(int)(tx*width))*4;
                int a=texture[i+3];if(a<5)continue;
                double inv=1.0/a;
                ab+=texture[i]*texture[i]*inv;
                ag+=texture[i+1]*texture[i+1]*inv;
                ar+=texture[i+2]*texture[i+2]*inv;
                aa+=a;
            }
            if(aa==0)continue;
            int j=y*stride+x*4;
            data[j]=(float)Math.Sqrt(ab/aa);
            data[j+1]=(float)Math.Sqrt(ag/aa);
            data[j+2]=(float)Math.Sqrt(ar/aa);
            data[j+3]=(float)aa/(255*taps*taps);
        }
        byte[] dst=new byte[canvas*stride];
        for(int y=0;y<span;y++)for(int x=0;x<span;x++){
            int i=y*stride+x*4;
            float coverage=data[i+3];if(coverage<.012f)continue;
            float t=(x+y+1)*.5f/span;
            bool head=t<BladeRoot,shaft=t>PoleStart;
            float strength=Clamp((100f-span)/65f);
            float edge=Smooth(.275f,.625f,coverage);
            float alpha=edge;
            float brightness=.2126f*data[i+2]+.7152f*data[i+1]+.0722f*data[i];
            float weight=0,sum=0;
            for(int yy=Math.Max(0,y-1);yy<=Math.Min(span-1,y+1);yy++)
            for(int xx=Math.Max(0,x-1);xx<=Math.Min(span-1,x+1);xx++){
                int j=yy*stride+xx*4;
                float a=data[j+3];
                sum+=(.2126f*data[j+2]+.7152f*data[j+1]+.0722f*data[j])*a;
                weight+=a;
            }
            float detail=brightness-sum/weight;
            float contrast=.57f+strength*(shaft?1.62f:1.10f);
            float signal=brightness*(shaft?1.41f:head?1.14f:1.18f)+detail*contrast;
            // At native size the bright bevel needs an unbroken lead into the point.
            // Preserve a dark opposing plane so it reads against white as well.
            if(head && t<.225f) {
                float falloff=1-Smooth(.055f,.225f,t);
                if(x==y) {
                    alpha=1;
                    signal=signal*(1-.77f*falloff)+(.86f-.48f*Smooth(.02f,.10f,t))*.77f*falloff;
                }
                if(x==y+1)signal+=.19f*falloff;
                if(y==x+1)signal-=.12f*falloff;
            }
            float r=signal+(data[i+2]-brightness)*1.20f;
            float g=signal+(data[i+1]-brightness)*1.14f;
            float b=signal+(data[i]-brightness)*1.16f;
            if(head && link){r=1.36f*r+.065f;g=.87f*g+.016f;b*=.44f;}
            if(x==0 && y==0){alpha=1;r=1;g=link?.82f:1;b=link?.38f:1;}
            int a8=ToByte(alpha*255);
            dst[i+3]=(byte)a8;
            dst[i]=ToByte(Clamp(b)*a8);
            dst[i+1]=ToByte(Clamp(g)*a8);
            dst[i+2]=ToByte(Clamp(r)*a8);
        }
        Bitmap result=new Bitmap(canvas,canvas,PixelFormat.Format32bppPArgb);
        BitmapData map=result.LockBits(new Rectangle(0,0,canvas,canvas),ImageLockMode.WriteOnly,result.PixelFormat);
        try{Marshal.Copy(dst,0,map.Scan0,dst.Length);}finally{result.UnlockBits(map);}
        return result;
    }


    public static byte[] Pixels(Bitmap bmp,PixelFormat fmt) {
        BitmapData data=bmp.LockBits(new Rectangle(0,0,bmp.Width,bmp.Height),ImageLockMode.ReadOnly,fmt);
        try{byte[] px=new byte[data.Stride*bmp.Height]; Marshal.Copy(data.Scan0,px,0,px.Length);return px;}
        finally{bmp.UnlockBits(data);}
    }
    // A small, nontransparent contact glint at (0,0) keeps the system point
    // visible while the moving weapon is drawn by the click-through layer.
    public static Bitmap Contact(int size) {
        Bitmap mark=new Bitmap(size,size,PixelFormat.Format32bppPArgb);
        int w=Math.Max(4,Math.Min(7,size/14));
        for(int y=0;y<w;y++)for(int x=0;x<w;x++){
            if(x+y>=w+1)continue;
            Color c=(x==0 && y==0)?Color.FromArgb(255,255,246,207)
                :x+y<=w/2?Color.FromArgb(255,250,193,98)
                :Color.FromArgb(235,55,27,14);
            mark.SetPixel(x,y,c);
        }
        return mark;
    }
    public static IntPtr Create(int size,bool link) {
        using(Bitmap bmp=Render(size,link,true)) return CreateFrame(bmp);
    }
    public static IntPtr CreateFrame(Bitmap bmp,Point? hotspot=null) {
        int size=bmp.Width; {
            // The Win32 color bitmap uses premultiplied BGRA with a one-bit fallback mask.
            byte[] bgra=Pixels(bmp,PixelFormat.Format32bppPArgb);
            int stride=((size+15)/16)*2;
            byte[] mono=new byte[stride*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) if(bgra[(y*size+x)*4+3]==0)mono[stride*y+x/8]|=(byte)(128>>(x%8));
            Win.Icon i=new Win.Icon();
            Point tip=hotspot ?? new Point(Tip(size),Tip(size));
            i.x=tip.X;i.y=tip.Y;
            try {
                IntPtr bits; i.color=Win.Surface(size,size,out bits);
                Marshal.Copy(bgra,0,bits,bgra.Length);
                i.mask=Win.CreateBitmap(size,size,1,1,mono);
                Win.Check(i.mask!=IntPtr.Zero);
                IntPtr c=Win.CreateIconIndirect(ref i); Win.Check(c!=IntPtr.Zero);return c;
            } finally { Win.Free(ref i); }
        }
    }
    public static void Export(string file,int[] sizes,bool link,bool icon) {
        ExportFrames(file,sizes,icon,n=>Render(n,link),n=>new Point(Tip(n),Tip(n)));
    }
    public static void ExportFrames(string file,int[] sizes,bool icon,Func<int,Bitmap> render,Func<int,Point> hotspot) {
        using(BinaryWriter b=new BinaryWriter(File.Create(file))) {
            b.Write((ushort)0);b.Write((ushort)(icon?1:2));b.Write((ushort)sizes.Length);
            int offset=6+16*sizes.Length;
            foreach(int n in sizes) {
                int len=40+4*n*n+((n+31)/32)*4*n;
                b.Write((byte)n);b.Write((byte)n);b.Write((ushort)0);
                Point pt=hotspot(n);
                b.Write((ushort)(icon?1:pt.X));b.Write((ushort)(icon?32:pt.Y));b.Write(len);b.Write(offset);offset+=len;
            }
            foreach(int n in sizes) using(Bitmap bmp=render(n)) {
                b.Write(40);b.Write(n);b.Write(2*n);b.Write((ushort)1);b.Write((ushort)32);b.Write(0);
                b.Write(4*n*n);b.Write(0);b.Write(0);b.Write(0);b.Write(0);
                byte[] px=Pixels(bmp,PixelFormat.Format32bppArgb);
                int row=((n+31)/32)*4;
                byte[] mask=new byte[row*n];
                for(int y=n-1;y>=0;y--) {
                    b.Write(px,y*n*4,n*4);
                    for(int x=0;x<n;x++) if(px[(y*n+x)*4+3]==0)mask[(n-1-y)*row+x/8]|=(byte)(128>>(x%8));
                }
                b.Write(mask);
            }
        }
    }
}
}
