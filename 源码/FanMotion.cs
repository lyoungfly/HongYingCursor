using System;
using System.Drawing;

namespace HongYing {
// Local visual state only. The hardware cursor and the insertion hot spot
// remain completely unchanged for the entire press, double-click and drag.
internal sealed class FanMotion {
    public const double Duration=.210;
    const int Frames=32;
    readonly byte[][] frames=new byte[Frames+1][];
    readonly int size;
    readonly Tassel cord;
    double start=-1;
    float from;
    Point anchor;
    public int Canvas {get;private set;}
    public int Count {get;private set;}
    public float Open {get;private set;}
    public bool Moving {get{return start>=0 || cord.Moving;}}
    public Tassel Cord {get{return cord;}}
    public bool Unfolding {get{return start>=0;}}
    public byte[] Frame {get;private set;}
    public bool Folded {get{return Frame==frames[0];}}
    public Point Origin(Point hot){return new Point(hot.X-Canvas/2,hot.Y-Canvas/2);}
    public FanMotion(int n){
        size=n;Canvas=2*(int)Math.Ceiling(n*.60);
        cord=new Tassel(n,-1,true);
        // The centre of every cached frame is the Windows hot spot. The
        // closed artwork is mutually exclusive with every spread pose.
        using(Bitmap rest=Companion.Folded(n)){
            byte[] src=Spear.Pixels(rest,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            frames[0]=new byte[4*Canvas*Canvas];
            int inset=(Canvas-size)/2;
            for(int y=0;y<size;y++)
                Buffer.BlockCopy(src,4*y*size,frames[0],4*((y+inset)*Canvas+inset),4*size);
        }
        Frame=frames[0];
    }
    public void Clear(){start=-1;Open=from=0;Frame=frames[0];cord.Clear();}
    static float Ease(double x){float u=(float)Math.Min(1,Math.Max(0,x));return u*u*(3-2*u);}
    public bool Step(double now,Point location,bool press,bool held){
        if(press){start=now;from=Open;anchor=location;Count++;}
        double dt=now-start;
        int dx=location.X-anchor.X,dy=location.Y-anchor.Y;
        // Cancel at the first deliberate drag, even if release and motion landed
        // in the same sample. Do not open on a drag entering the text area.
        int limit=held?3:6;
        if(start<0 || dt<0 || dt>=Duration || Math.Abs(dx)>=limit || Math.Abs(dy)>=limit ||
           dx*dx+dy*dy>=limit*limit){
            start=-1;Open=0;
        }else if(dt<.078)Open=from+(1-from)*Ease(dt/.078);
        else if(dt<.096)Open=1;
        else Open=1-Ease((dt-.096)/(Duration-.096));
        int key=(int)Math.Round(Open*Frames);
        byte[] old=Frame;
        if(frames[key]==null)frames[key]=FanLeaf.Draw(size,Canvas,key/(float)Frames);
        Frame=frames[key];
        // A short kick travels down the silk when the leaves accelerate.
        // The anchor itself does not translate.
        return cord.Step(now,location.X,location.Y,Open*size*.082f) || Frame!=old;
    }
}

// Fourteen ribs share a pivot. The middle bay straddles the insertion point.
// Radial ribs rotate about the lower brass pin. Each bay has two facets
// with a common valley, a continuous wash and its own incidence to the light.
internal static class FanLeaf {
    const int Bays=13;
    const int Samples=768;
    static readonly float[,] hills=Landscape();
    static float Clamp(float x){return x<0?0:x>1?1:x;}
    static float[,] Landscape(){
        float[,] a=new float[3,Samples+1];
        for(int k=0;k<3;k++){
            var random=new Random(502+k);
            for(int octave=0;octave<6;octave++){
                int period=96>>octave;
                float amplitude=.24f*(float)Math.Pow(.58,octave);
                float end=(float)random.NextDouble();
                for(int start=0;start<Samples;start+=period){
                    float prev=end;end=(float)random.NextDouble();
                    for(int j=0;j<period;j++){
                        float u=j/(float)period;
                        a[k,start+j]+=amplitude*(prev+u*(end-prev)-.5f);
                    }
                }
            }
            for(int i=0;i<Samples;i++){
                float x=i/(float)Samples;
                float peak=(float)Math.Exp(-Math.Pow((x-.265)/.089,2));
                a[k,i]+=.50f-k*.158f+.15f*(float)Math.Cos(14*x+k*1.7)+peak*.20f;
            }
            a[k,Samples]=a[k,Samples-1];
        }
        return a;
    }
    static float Ink(float u,float v){
        int ix=(int)(Clamp(u)*Samples);
        float value=0;
        for(int k=0;k<3;k++){
            float depth=hills[k,ix]-v;
            if(depth>0)value=Math.Max(value,(.27f+k*.21f)*(1-.78f*Clamp(depth*3.8f)));
        }
        return value;
    }
    static byte Channel(float x){return (byte)Math.Max(0,Math.Min(255,x+.5f));}
    // Draw the very same rivet over every pose, including the closed artwork.
    public static void Pin(byte[] data,int n,int canvas){
        float scale=n/56f,cy=canvas/2+Tassel.FanPin(n);
        int mid=canvas/2,rad=(int)Math.Ceiling(scale*1.56f+1);
        for(int y=(int)cy-rad;y<=(int)cy+rad;y++)for(int x=mid-rad;x<=mid+rad;x++){
            if(y<0 || y>=canvas || x<0 || x>=canvas)continue;
            float u=(x-mid)/scale,v=(y-cy)/scale;
            float r=(float)Math.Sqrt(u*u+v*v);
            float a=Clamp((1.54f-r)*scale+.5f);
            if(a<=0)continue;
            float shine=Clamp(.52f-.37f*(u+v));
            float rim=Clamp(1-Math.Abs(r-1.06f)*3.68f);
            float dome=Clamp((.82f-r)*4.9f);
            float red=55+(154+44*shine)*rim+(156+44*shine)*dome;
            float green=25+(87+76*shine)*rim+(90+109*shine)*dome;
            float blue=11+(30+63*shine)*rim+(22+108*shine)*dome;
            int k=4*(y*canvas+x);
            data[k]=Channel(blue*a+data[k]*(1-a));
            data[k+1]=Channel(green*a+data[k+1]*(1-a));
            data[k+2]=Channel(red*a+data[k+2]*(1-a));
            data[k+3]=Channel(255*a+data[k+3]*(1-a));
        }
    }
    public static byte[] Draw(int n,int canvas,float amount){
        byte[] pixels=new byte[canvas*canvas*4];
        float scale=n/56f;
        float half=(float)Math.Round(n*18.0/56),pivot=Tassel.FanPin(n);
        float reach=half+pivot+.5f,inner=pivot+.82f*scale;
        float span=.077f+amount*.948f;
        float sin=(float)Math.Sin(span),cos=(float)Math.Cos(span);
        float gap=span*2/Bays;
        float projected=(float)Math.Sin(gap*.5f)/(float)Math.Sin(1.025/Bays);
        float depth=(float)Math.Sqrt(Math.Max(0,1-projected*projected*.88f));
        // The guards lead slightly as the slack comes out of the paper.
        float lead=.48f*amount*(1-amount);
        int taps=n<=80?4:3;
        float average=1f/(taps*taps);
        int mid=canvas/2;
        int extent=(int)Math.Ceiling(reach*sin+1.5f*scale);
        for(int y=mid-(int)half-2;y<=mid+(int)half+1;y++)
        for(int x=Math.Max(0,mid-extent);x<=Math.Min(canvas-1,mid+extent);x++){
            float sumR=0,sumG=0,sumB=0,sumA=0;
            for(int j=0;j<taps;j++)for(int i=0;i<taps;i++){
                float h=pivot-(y-mid+(j+.5f)/taps-.5f),w=x-mid+(i+.5f)/taps-.5f;
                float r=(float)Math.Sqrt(w*w+h*h);
                if(r>reach+.06f*scale)continue;
                float r0,g0,b0,alpha=1;
                // Local coordinates of each ebony guard after rotating around
                // the pin. The short tails sweep in the opposite direction.
                float side=h>=0?Math.Abs(w):-Math.Abs(w);
                float along=side*sin+h*cos,across=(side*cos-h*sin)/scale;
                float width=.78f+.19f*Clamp(along/reach);
                float rr=r/scale;
                if(h<0){
                    // Overlapping ends of the ribs form a short rounded heel.
                    float heel=3.24f-.74f*amount;
                    if(rr>heel || across<-.92f)continue;
                    float trim=Clamp(1-Math.Min(heel-rr,across+.92f)*1.72f);
                    r0=48+145*trim;g0=24+95*trim;b0=13+37*trim;
                }else if(Math.Abs(across)<width && along<=reach){
                    float pos=across/width;
                    float line=Clamp(1-Math.Abs(pos-.31f)*2.5f);
                    float cap=Clamp(1-Math.Abs((reach-along)/scale-.68f)*1.36f);
                    float gold=Math.Max(line,cap);
                    r0=32+202*gold;g0=17+157*gold;b0=10+77*gold;
                    if(pos<-.51f && along>inner){r0=150;g0=30;b0=17;}
                }else{
                    if(h<=0 || across>0)continue;
                    float q=(float)Math.Atan2(w,h)/span;
                    float warp=q*(1+lead*(1-q*q));
                    float pos=Clamp((warp+1)*.5f)*(Bays-.00001f);
                    float frac=pos-(int)pos;
                    float valley=1-Math.Abs(2*frac-1);
                    float pitch=gap/(1+lead*(1-3*q*q));
                    float ribDistance=Math.Min(frac,1-frac)*pitch*rr;
                    // The folds deepen and the crests pack together as the
                    // radius stays constant and the angular spacing shrinks.
                    float rho=r+valley*scale*(.11f+.68f*depth);
                    if(rho>reach)continue;
                    if(rho<inner){
                        float thick=.56f-.095f*Clamp(r/inner);
                        if(ribDistance>thick)continue;
                        float bevel=Clamp(1-Math.Abs((frac<.5f?ribDistance:-ribDistance)+.13f)*3.6f);
                        float gold=.87f*bevel+.13f*(1-r/inner);
                        r0=45+164*gold;g0=23+112*gold;b0=15+48*gold;
                        alpha=.97f;
                    }else{
                        float u=pos/Bays,v=(rho-inner)/(reach-inner);
                        float shade=(frac<.5f?1:-1)*(.094f+.15f*depth);
                        float light=(1.026f+shade-.118f*valley-.075f*q);
                        float ink=Ink(u,v)*(.52f+.48f*Clamp(amount*3));
                        float fiber=(((int)(u*1371)+(int)(v*537))%7-3)*1.2f;
                        r0=(248-ink*239+fiber)*light;
                        g0=(224-ink*195+fiber)*light;
                        b0=(187-ink*145+fiber)*light;
                        float sunX=(u-.719f)*3.2f,sunY=v-.697f;
                        if(sunX*sunX+sunY*sunY<.0145f){
                            float a=Clamp((amount-.04f)*4.5f);
                            r0+=(199*light-r0)*a;g0+=(46*light-g0)*a;b0+=(22*light-b0)*a;
                        }
                        float band=Math.Min(reach-rho,rho-inner)/scale;
                        if(band<1.12f){
                            float line=Clamp(1-Math.Abs(band-.70f)*2.32f);
                            r0=(57+187*line)*light;g0=(27+148*line)*light;b0=(15+76*line)*light;
                        }else if(ribDistance<.115f){r0*=.77f;g0*=.75f;b0*=.72f;}
                        alpha=.97f;
                    }
                }
                sumA+=alpha;sumR+=Math.Min(255,r0)*alpha;
                sumG+=Math.Min(255,g0)*alpha;sumB+=Math.Min(255,b0)*alpha;
            }
            int index=4*(y*canvas+x);
            pixels[index]=Channel(sumB*average);pixels[index+1]=Channel(sumG*average);
            pixels[index+2]=Channel(sumR*average);pixels[index+3]=Channel(sumA*255*average);
        }
        Pin(pixels,n,canvas);
        return pixels;
    }
}
}
