using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;

namespace HongYing {
// Windows holds only the text contact point. One animated fan is drawn
// beneath it, including the fully folded frame and its hanging cord.
internal static class Companion {
    public static bool Weapon(int role){return role==Win.Normal || role==Win.Hand;}
    public static bool Loading(int role){return role==Win.Wait || role==Win.Starting;}
    public static Point Tip(int n,int role){
        int p=role==Win.Text?n/2:Spear.Tip(n);
        return new Point(p,p);
    }
    internal static Rectangle Shield(int n,int role) {
        int d=2*(int)Math.Round(n*(role==Win.Wait?11.0:9.0)/56)+1;
        int margin=Math.Max(2,(int)Math.Round(n*3.0/56));
        return new Rectangle(n-d-margin,margin,d,d);
    }
    internal static Rectangle Fan(int n) {
        int h=2*(int)Math.Round(n*18.0/56)+1;
        int w=2*Math.Max(2,(int)Math.Round(n*3.2/56))+1;
        return new Rectangle(n/2-w/2,n/2-h/2,w,h);
    }
    // Keep the original PNGs in resources. Decode each only when first used.
    sealed class Source {
        public readonly byte[] data;
        public readonly int width;
        public Source(string key){
            using(Stream input=Assembly.GetExecutingAssembly().GetManifestResourceStream("HongYing."+key+".png")){
                if(input==null)throw new InvalidDataException(key);
                using(Bitmap b=new Bitmap(input)){
                    width=b.Width;
                    data=Spear.Pixels(b,PixelFormat.Format32bppArgb);
                }
            }
        }
    }
    static readonly Lazy<Source> fan=new Lazy<Source>(()=>new Source("Fan"));
    static readonly Lazy<Source> bronze=new Lazy<Source>(()=>new Source("Bronze"));
    static readonly Lazy<Source> shield=new Lazy<Source>(()=>new Source("Shield"));
    static float Unit(float x){return x<0?0:x>1?1:x;}
    static byte Byte(float c){return (byte)Math.Min(255,Math.Max(0,c+.5f));}
    // Sample in linear light with separate alpha, using the bounds of the
    // actual artwork. Restore local contrast once, at the destination size.
    public static Bitmap Knuckle(int n){
        int span=Spear.Span(n);
        return Detail(n,false,new Rectangle(0,0,span,span),true);
    }
    static Bitmap Detail(int n,bool paper,Rectangle rect,bool fist=false) {
        Source src=fist?bronze.Value:paper?fan.Value:shield.Value;
        Rectangle crop=fist?new Rectangle(0,0,src.width,src.width):
            paper?new Rectangle(207,8,306,2156):new Rectangle(5,8,1230,1239);
        int w=rect.Width,h=rect.Height;
        int taps=Math.Min(32,Math.Max(6,(crop.Width+w-1)/w));
        float[] tone=new float[w*h*4];
        byte[] raw=src.data;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            double a=0,r=0,g=0,b=0;
            for(int v=0;v<taps;v++){
                int sy=crop.Y+(int)((y+(v+.5)/taps)*crop.Height/h);
                for(int u=0;u<taps;u++){
                    int sx=crop.X+(int)((x+(u+.5)/taps)*crop.Width/w);
                    // The pendant is articulated separately, attached at the brass pin.
                    if(paper && sy>=1912 && sx>=411)continue;
                    int p=4*(sy*src.width+sx),alpha=raw[p+3];
                    if(alpha<8)continue;
                    b+=alpha*raw[p]*raw[p];g+=alpha*raw[p+1]*raw[p+1];r+=alpha*raw[p+2]*raw[p+2];a+=alpha;
                }
            }
            if(a==0)continue;
            int k=4*(y*w+x);
            tone[k]=(float)Math.Sqrt(b/a);
            tone[k+1]=(float)Math.Sqrt(g/a);
            tone[k+2]=(float)Math.Sqrt(r/a);
            tone[k+3]=(float)(a/(taps*taps*255.0));
        }
        byte[] pixels=new byte[w*h*4];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            int k=4*(y*w+x);
            float coverage=tone[k+3];if(coverage<.035f)continue;
            float sum=0,weight=0;
            for(int yy=Math.Max(0,y-1);yy<=Math.Min(h-1,y+1);yy++)
            for(int xx=Math.Max(0,x-1);xx<=Math.Min(w-1,x+1);xx++) {
                int p=4*(yy*w+xx);
                sum+=(.21f*tone[p+2]+.72f*tone[p+1]+.07f*tone[p])*tone[p+3];
                weight+=tone[p+3];
            }
            float light=.21f*tone[k+2]+.72f*tone[k+1]+.07f*tone[k];
            float signal=light*(paper?1.06f:1.21f)+(light-sum/weight)*(paper?.63f:1.07f);
            float a=Unit((coverage-.14f)*1.39f);
            float blue=signal+(tone[k]-light)*1.33f,green=signal+(tone[k+1]-light)*1.23f,red=signal+(tone[k+2]-light)*1.38f;
            if(paper){
                // Preserve the lacquered ribs and tiny pendant on dark editors.
                float v=(y+.5f)/h,u=Math.Abs((x+.5f)/w-.5f);
                if(v>.46f && v<.985f && u>.215f-.09f*v && a>.24f) {
                    red=Math.Max(red,151);green=Math.Max(green,102);blue=Math.Max(blue,52);
                }
                // The binding is aligned to the exact insertion point.
                if(Math.Abs(y-h/2)<=n/164 && a>.6f) {
                    bool center=Math.Abs(x-w/2)<=n/164;
                    red=center?255:173;green=center?213:24;blue=center?123:12;
                }
            } else if(fist){
                // Keep narrow patinated bronze edges distinct from the open holes.
                float gain=1-Unit((w-44)/150f);
                float mid=light*(1.03f+.04f*gain)+(light-sum/weight)*(.30f+.46f*gain);
                blue=mid+(tone[k]-light)*1.04f;
                green=mid+(tone[k+1]-light)*1.04f;
                red=mid+(tone[k+2]-light)*1.10f;
                a=Unit((coverage-.09f)*1.22f);
            } else {
                double dx=x+.5-w*.5,dy=y+.5-h*.5;
                double edge=w*.5-Math.Sqrt(dx*dx+dy*dy);
                a=Unit((float)edge+.5f);
                // Resolve the fine steel lip even on a 13-pixel disk.
                if(edge<Math.Max(.85,w*.028)){
                    float rim=(float)(176-54*(dx+dy)/w*2);
                    red=rim+13;green=rim+5;blue=rim-6;
                }
            }
            pixels[k]=Byte(Math.Min(255,blue)*a);pixels[k+1]=Byte(Math.Min(255,green)*a);
            pixels[k+2]=Byte(Math.Min(255,red)*a);pixels[k+3]=Byte(255*a);
        }
        if(!fist)return BitmapOf(w,h,pixels);
        // Native cursors and the foreground layer use the same n x n canvas.
        byte[] frame=new byte[n*n*4];
        for(int row=0;row<h;row++)Buffer.BlockCopy(pixels,4*row*w,frame,4*row*n,4*w);
        frame[0]=165;frame[1]=226;frame[2]=255;frame[3]=255;
        return BitmapOf(n,n,frame);
    }
    static Bitmap BitmapOf(int w,int h,byte[] bytes) {
        var b=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
        BitmapData map=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,b.PixelFormat);
        try{Marshal.Copy(bytes,0,map.Scan0,bytes.Length);}finally{b.UnlockBits(map);}
        return b;
    }
    // This tiny gold stud and its surrounding lacquer are the only pixels
    // in the native I-beam. They stay visible on either light or dark text.
    static Bitmap TextContact(int n){
        Bitmap mark=new Bitmap(n,n,PixelFormat.Format32bppPArgb);
        int c=n/2,outer=Math.Max(1,(int)Math.Round(n/80f));
        for(int y=-outer;y<=outer;y++)for(int x=-outer;x<=outer;x++){
            float r=(float)Math.Sqrt(x*x+y*y)/outer;
            if(r>1.12f && outer>1)continue;
            Color paint=r>1.12f?Color.FromArgb(122,72,32,14):
                r<.48f?Color.FromArgb(255,255,238,167):
                r<.87f?Color.FromArgb(255,183,79,24):
                x==0?Color.FromArgb(235,67,29,14):Color.FromArgb(255,145,27,12);
            mark.SetPixel(c+x,c+y,paint);
        }
        return mark;
    }
    public static Bitmap Folded(int n) {
        Rectangle rect=Fan(n);
        using(Bitmap frame=new Bitmap(n,n,PixelFormat.Format32bppPArgb)){
            using(Bitmap ornament=Detail(n,true,rect))
            using(Graphics g=Graphics.FromImage(frame))g.DrawImageUnscaled(ornament,rect.Location);
            byte[] pixels=Spear.Pixels(frame,PixelFormat.Format32bppPArgb);
            FanLeaf.Pin(pixels,n,n);
            return BitmapOf(n,n,pixels);
        }
    }
    public static Bitmap Render(int n,int role,bool rigged) {
        if(Weapon(role))return Spear.Render(n,role==Win.Hand,rigged);
        if(role==Win.Text){
            if(rigged)return TextContact(n);
            using(Bitmap folded=Folded(n))return Spear.RestFrame(n,folded,true);
        }
        if(!Loading(role))throw new ArgumentOutOfRangeException("role");
        Rectangle rect=Shield(n,role);
        using(Bitmap ornament=Detail(n,false,rect)){
            Bitmap frame=Spear.Render(n,false,rigged);
            using(Graphics g=Graphics.FromImage(frame))g.DrawImageUnscaled(ornament,rect.Location);
            return frame;
        }
    }
    // One warm specular highlight traverses the rim. The central lion never
    // rotates. Keep both the head of the highlight and its tail outside the disk.
    public const int Steps=48;
    public static byte[] Reflection(int n,int role,int phase){
        Rectangle r=Shield(n,role);
        double cx=r.Left+r.Width*.5,cy=r.Top+r.Height*.5,rad=r.Width*.5;
        double scale=Math.Max(.69,n/56.0),theta=phase*(2*Math.PI/Steps)-Math.PI/2;
        double hx=(rad+1.1*scale)*Math.Cos(theta),hy=(rad+1.1*scale)*Math.Sin(theta);
        byte[] pixels=new byte[4*n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            double u=x+.5-cx,v=y+.5-cy,dist=(Math.Sqrt(u*u+v*v)-rad)/scale;
            if(dist<-.5 || dist>3.2)continue;
            double arc=(theta-Math.Atan2(v,u)+Math.PI*4)%(2*Math.PI);
            double t=Math.Max(0,1-arc/2.55);
            double head=Math.Sqrt((u-hx)*(u-hx)+(v-hy)*(v-hy))/scale;
            double intensity=Unit((float)(1.5-head));
            double band=Unit((float)((.53+.53*t-Math.Abs(dist-.98))*scale+.5));
            double a=Math.Max(intensity,band*Math.Sqrt(t));
            if(a<.004)continue;
            t=Math.Max(t,intensity);
            int k=4*(y*n+x);
            pixels[k]=Byte((float)((21+64*t*t+148*intensity)*a));
            pixels[k+1]=Byte((float)((50+132*t+69*intensity)*a));
            pixels[k+2]=Byte((float)((199+56*Math.Sqrt(t))*a));
            pixels[k+3]=Byte((float)(255*a));
        }
        return pixels;
    }
    public static Bitmap Glint(int n,int role,int phase){return BitmapOf(n,n,Reflection(n,role,phase));}
}
// Reuse one cycle at the active size. No allocation or source decoding on
// subsequent cycles, including while the pointer remains stationary.
internal sealed class RimCache {
    readonly int size;
    readonly byte[][] frames=new byte[2*Companion.Steps][];
    public RimCache(int n){size=n;}
    public byte[] At(int role,double now){
        int phase=(int)(now*Companion.Steps/(role==Win.Wait?.8:1.0))%Companion.Steps;
        int key=phase+(role==Win.Wait?0:Companion.Steps);
        if(frames[key]==null)frames[key]=Companion.Reflection(size,role,phase);
        return frames[key];
    }
}
}
