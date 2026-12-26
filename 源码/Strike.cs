using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace HongYing {
// Timed in seconds rather than frames. The offset is visual and never fed
// back to Windows. Rapid presses start from the pose already on screen.
public sealed class Strike {
    public const double Duration=.196;
    double start=-10,fade=-10;
    float initial,release;
    PointF origin;
    public bool Active {get;private set;}
    public float Offset {get;private set;}
    public int Count {get;private set;}
    public void Clear(){start=fade=-10;initial=release=Offset=0;Active=false;}
    static float Smooth(double x){
        float u=(float)Math.Min(1,Math.Max(0,x));
        return u*u*(3-2*u);
    }
    public float Update(double t,PointF hotspot,int n,bool press,bool held) {
        if(press){
            Count++;start=t;fade=-10;origin=hotspot;Active=true;initial=Offset;
        }
        if(!Active)return 0;
        double a=t-start;
        if(a<0 || a>=Duration){Clear();return 0;}
        float dx=hotspot.X-origin.X,dy=hotspot.Y-origin.Y;
        if(fade<0 && held && dx*dx+dy*dy>=25) {
            fade=t;release=Offset;
        }
        if(fade>=0) {
            Offset=release*(1-Smooth((t-fade)/.036));
            if(t-fade>=.036)Clear();
            return Offset;
        }
        float reach=Math.Min(22f,Spear.Span(n)*.216f);
        if(a<.052)Offset=initial+(-reach-initial)*Smooth(a/.052);
        else if(a<.128)Offset=reach*(-1+1.19f*Smooth((a-.052)/.076));
        else Offset=.19f*reach*(1-Smooth((a-.128)/.068));
        return Offset;
    }
    // Composite the exact cached cursor pixels on top of the moving hair.
    // Both layers have the same origin and the hotspot stays in screen space.
    public static unsafe void Blit(IntPtr ptr,int stride,Rectangle bounds,Point at,byte[] bgra,int size) {
        if(bgra==null || bgra.Length!=size*size*4 ||
           !bounds.Contains(new Rectangle(at,new Size(size,size))) || bounds.Width*4>stride)
            throw new ArgumentException("Invalid strike surface");
        for(int y=0;y<size;y++){
            byte* row=(byte*)ptr+(y+at.Y-bounds.Y)*stride+4*(at.X-bounds.X);
            for(int x=0;x<size;x++){
                int p=(y*size+x)*4, a=bgra[p+3]; if(a==0)continue;
                byte* q=row+4*x;
                for(int c=0;c<4;c++)q[c]=(byte)Math.Min(255,bgra[p+c]+(q[c]*(255-a)+127)/255);
            }
        }
    }
}
// The input sink and the high-bit sample may describe the same physical press.
// A held button is never auto-repeated. Ignore held buttons on activation.
internal sealed class ButtonPress {
    bool held;
    double accepted=-10;
    public void Reset(bool down){held=down;accepted=-10;}
    public bool Sample(double now,bool down,bool edge) {
        bool pressed=(down && !held) || edge;
        held=down;
        if(!pressed || now-accepted<.020)return false;
        accepted=now;return true;
    }
}
}
