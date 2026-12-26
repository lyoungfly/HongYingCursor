using System;
using System.Drawing;
using System.Collections.Generic;

namespace HongYing {
// Coordinates are in physical desktop pixels. All durations are in seconds.
public sealed class Silk {
    struct Sample {
        public float x,y;
        public double time;
        public Sample(float x,float y,double time){this.x=x;this.y=y;this.time=time;}
    }
    struct Knot {
        public float x,y,r,fade,light,flip;
        public Knot(float x,float y,float r,float fade,float light,float flip) {
            this.x=x;this.y=y;this.r=r;this.fade=fade;this.light=light;this.flip=flip;
        }
    }
    readonly List<Sample> points=new List<Sample>(100);
    readonly Sample[] arc=new Sample[160];
    readonly Knot[][] strand={new Knot[230],new Knot[230],new Knot[230]};
    byte[] closest = new byte[0];
    int count;
    double lastMove=-10, lastTick=-10;
    float life,limit,scale,travel;
    public Rectangle Bounds {get;private set;}
    static float Min(float x,float y){return x<y?x:y;}
    static float Max(float x,float y){return x>y?x:y;}
    static float Unit(float x){return x<0?0:x>1?1:x;}
    static float Ease(float x){x=Unit(x);return x*x*(3-2*x);}
    static float Length(float x,float y){return (float)Math.Sqrt(x*x+y*y);}
    static float Sin(double phase){return (float)Math.Sin(phase);}
    static float Cos(double phase){return (float)Math.Cos(phase);}
    public Silk(int size,int length) {Configure(size,length);}
    public void Configure(int size,int length) {
        Clear(); scale=size/56f;
        limit=Min(620f,(length==0?195:length==2?560:355)*(.70f+.30f*scale));
        life=length==0?.235f:length==2?.515f:.355f;
    }
    public void Clear() {
        points.Clear();lastMove=lastTick=-10;travel=0;count=0;Bounds=Rectangle.Empty;
    }
    public bool Step(double now,float x,float y,bool emitting=true) {
        if(now<lastTick || now-lastTick>.135) Clear();
        lastTick=now;
        if(points.Count==0) {points.Add(new Sample(x,y,now));return false;}
        Sample head=points[points.Count-1];
        float jump=Length(x-head.x,y-head.y);
        if(jump>Max(480,limit*1.45f)) {Clear();return Step(now,x,y);}
        if(emitting && jump>.01f) {
            if(now-lastMove>.045)points[points.Count-1]=new Sample(head.x,head.y,now-.012);
            lastMove=now;
            travel+=jump;
            if(travel>100000)travel-=100000;
            points.Add(new Sample(x,y,now));
        }
        while(points.Count>1 && (points[1].time<now-life || points.Count>=arc.Length))points.RemoveAt(0);
        if(points.Count<2 || now-lastMove>life){count=0;Bounds=Rectangle.Empty;return false;}
        // Clip at both an age and an arc length. Stationary samples never pile up at the head.
        float length=0;
        int m=1;arc[0]=new Sample(points[points.Count-1].x,points[points.Count-1].y,0);
        for(int i=points.Count-2;i>=0;i--) {
            Sample a=points[i+1], b=points[i];
            float d=Length(b.x-a.x,b.y-a.y);
            if(d<.001f)continue;
            float f=Min(1,(limit-length)/d);
            if(b.time<now-life)f=Min(f,Unit((float)((a.time-(now-life))/Math.Max(.00001,a.time-b.time))));
            if(f<=0)break;
            length+=f*d;
            arc[m++]=new Sample(a.x+(b.x-a.x)*f,a.y+(b.y-a.y)*f,length);
            if(f<1 || length>=limit)break;
        }
        float hold=(float)(now-lastMove)/life;
        float wake=Ease(length/(26*scale))*(1-Ease((hold-.04f)/.86f));
        if(wake<.009f || length<1 || m<2){count=0;Bounds=Rectangle.Empty;return false;}
        count=Math.Min(229,Math.Max(5,(int)Math.Ceiling(length/3.25f)+1));
        float minX=x,minY=y,maxX=x,maxY=y;
        int prev=1,cur=1,next=1;
        double phase=now*5.8-travel/(64*scale);
        for(int i=0;i<count;i++) {
            float u=i/(float)(count-1),d=length*u, s=d/scale;
            float spread=Min(13*scale,Min(d,length-d)*.65f);
            Sample a=At(d-spread,ref prev,m),b=At(d,ref cur,m),c=At(d+spread,ref next,m);
            float qx=(a.x+2*b.x+c.x)*.25f, qy=(a.y+2*b.y+c.y)*.25f;
            float attach=1-Ease(d/Min(70*scale,Max(8,length)));
            qx+=attach*(x-arc[0].x);qy+=attach*(y-arc[0].y);
            float taper=1-u, flare=Ease(s/35)*wake, drag=Ease(s/17)*wake;
            float wave=Sin(.038*s+phase), lift=Sin(.024*s+phase*.73), tilt=Sin(.026*s+phase-.25+.53*lift);
            float f=Max(.025f,1-u*u)*wake*.91f;
            // Silk departs from the dense curl of the red horsehair.
            float bow=drag*(1-Ease((s-13)/68));
            float dx=scale*(1.5f*bow+flare*(4.6f*lift+3.4f*wave));
            float dy=scale*(3.6f*bow+flare*(4.6f*wave+3.7f*lift+3f+hold*19+7*u*u));
            float radius=scale*(1.34f+3.68f*(float)Math.Abs(tilt))*(.57f+.43f*Ease(s/32))*(.10f+.90f*taper)*(.55f+.45f*wake);
            float shine=.5f+.5f*Cos(.047*s+phase+.83*tilt);
            float px=qx+dx,py=qy+dy;
            strand[0][i]=new Knot(px,py,radius, f,shine, tilt);
            float swing=Sin(.032*s+phase+1.65);
            strand[1][i]=new Knot(px+scale*flare*(4.4f*swing-2.0f),py+scale*flare*(7.7f*swing-4.8f),scale*(.58f+1.0f*shine)*(.1f+.9f*taper),f*.78f,1-shine,-tilt);
            strand[2][i]=new Knot(px+scale*flare*(-4.1f*wave+1.2f),py+scale*flare*(7.7f*tilt+4f),scale*(.21f+.48f*taper),f*.81f,shine,0);
            for(int j=0;j<3;j++) {
                Knot k=strand[j][i];
                minX=Min(minX,k.x-k.r);maxX=Max(maxX,k.x+k.r);
                minY=Min(minY,k.y-k.r);maxY=Max(maxY,k.y+k.r);
            }
        }
        Bounds=Rectangle.FromLTRB((int)Math.Floor(minX)-2,(int)Math.Floor(minY)-2,(int)Math.Ceiling(maxX)+2,(int)Math.Ceiling(maxY)+2);
        return true;
    }
    Sample At(float d,ref int index,int len) {
        while(index<len-1 && arc[index].time<d)index++;
        Sample a=arc[index-1],b=arc[index];
        float t=Unit((float)((d-a.time)/(b.time-a.time)));
        return new Sample(a.x+(b.x-a.x)*t,a.y+(b.y-a.y)*t,0);
    }
    // Render straight into a 32-bit premultiplied DIB. Short overlapping spans avoid
    // cracks at tight turns. Each pixel is shaded across the width of the folded fabric.
    public unsafe void Render(IntPtr bits,int stride) {
        int width=Bounds.Width,height=Bounds.Height;
        if(count==0 || width<=0 || height<=0)return;
        if(stride<width*4)throw new ArgumentOutOfRangeException("stride");
        if(closest.Length<width*height)closest=new byte[Math.Max(width*height,closest.Length*2)];
        Array.Clear(closest,0,width*height);
        for(int y=0;y<height;y++){
            uint* p=(uint*)((byte*)bits+y*stride);
            for(int i=0;i<width;i++)p[i]=0;
        }
        for(int j=2;j>=0;j--) {
            for(int s=count-1;s>0;s--) {
                Knot a=strand[j][s],b=strand[j][s-1];
                float x=a.x-Bounds.Left-.5f, y=a.y-Bounds.Top-.5f,dx=b.x-a.x,dy=b.y-a.y;
                float sq=dx*dx+dy*dy;
                if(sq<.0001f)continue;
                float inv=1f/sq, norm=(float)Math.Sqrt(inv);
                float pad=Max(a.r,b.r)+1;
                int left=Math.Max(0,(int)(Min(x,x+dx)-pad)), top=Math.Max(0,(int)(Min(y,y+dy)-pad));
                int right=Math.Min(width-1,(int)(Max(x,x+dx)+pad)),bottom=Math.Min(height-1,(int)(Max(y,y+dy)+pad));
                for(int iy=top;iy<=bottom;iy++) {
                    uint* line=(uint*)((byte*)bits+iy*stride);
                    float vy=iy-y;
                    for(int ix=left;ix<=right;ix++) {
                        float vx=ix-x;
                        float t=(vx*dx+vy*dy)*inv;
                        float v=Unit(t);
                        float rad=a.r+(b.r-a.r)*v;
                        float xx=vx-v*dx,yy=vy-v*dy;
                        float dist2=xx*xx+yy*yy;
                        if(dist2>(rad+.52f)*(rad+.52f))continue;
                        float z=(float)Math.Sqrt(dist2);
                        float coverage=Unit(rad+.52f-z);
                        int alpha=(int)(250f*coverage*(a.fade+(b.fade-a.fade)*v));
                        if(alpha<2)continue;
                        int at=iy*width+ix;
                        int layer=(2-j)*85;
                        int score=layer+1+(int)(83f*Unit(1-z/(rad+.53f)));
                        if(score<=closest[at] || (closest[at]<=layer && alpha<(int)(line[ix]>>24)))continue;
                        closest[at]=(byte)score;
                        float face=Unit(z/(rad+.01f));
                        float beam=a.light+(b.light-a.light)*v;
                        float side=(vx*dy-vy*dx)*norm/(rad+.01f);
                        float ridge=side-.55f*(a.flip+(b.flip-a.flip)*v);
                        float glint=Unit(1.0f-(float)Math.Abs(ridge)*4.6f);
                        int red,green,blue;
                        if(j==2) {
                            red=(int)(182+66*beam);green=(int)(14+35*beam);blue=24;
                        } else {
                            float edge=Ease((face-.67f)*3.5f);
                            float sat=1-face;
                            float sheen=glint*glint;
                            float fold=Unit(1-(float)Math.Abs(ridge+.32f)*3.7f);
                            float thread=(Sin(side*15.5+ridge*3)*7.5f+Sin(side*29.2-ridge)*4)*Unit((rad-1)*.25f);
                            float rim=Ease((face-.77f)*6)*beam;
                            float gloss=sheen*sheen*(.35f+.65f*beam);
                            red=(int)Min(255,133+beam*54+sat*30+glint*67-edge*44-fold*40+thread+rim*58);
                            green=(int)(6+beam*8+sat*7+gloss*71+thread*.33f+rim*18);
                            blue=(int)(12+sat*4+gloss*39+thread*.33f+rim*9);
                        }
                        line[ix]=(uint)((alpha<<24)|((red*alpha/255)<<16)|((green*alpha/255)<<8)|(blue*alpha/255));
                    }
                }
            }
        }
    }
}
}





