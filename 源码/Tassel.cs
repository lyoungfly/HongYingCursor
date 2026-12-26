using System;
using System.Drawing;

namespace HongYing {
// Angular links conserve strand length. Air drag follows the opposite cursor
// velocity, while inertia and damping vary from the bound neck to the loose ends.
public sealed class Tassel {
    const int N=16;
    readonly float[] bend=new float[N+1],rate=new float[N+1],accel=new float[N+1],rest=new float[N+1];
    readonly float[] sx=new float[N+1],sy=new float[N+1],nx=new float[N+1],ny=new float[N+1];
    readonly float[] body=new float[N+1],wave=new float[N+1],sheen=new float[N+1];
    readonly Silk silk;
    readonly int size;
    readonly float spread;
    readonly bool ribbon,pendant;
    readonly PointF socket;
    float previousOffset,previousY;
    float ox,oy,windX,windY,pressure,roll,slack;
    double last=-1,lastMove;
    int side=-1;
    bool streak;
    public bool Moving {get;private set;}
    public bool Trailing {get{return streak;}}
    public Rectangle Bounds {get;private set;}
    public PointF Root {get{return new PointF(sx[0],sy[0]);}}
    public PointF End {get{return new PointF(sx[N],sy[N]);}}
    public PointF Joint(int i){return new PointF(sx[i],sy[i]);}
    public float Length {get{return size*.622f;}}
    static float Sin(double a){return (float)Math.Sin(a);}
    static float Cos(double a){return (float)Math.Cos(a);}
    static float Limit(float x,float a,float b){return x<a?a:x>b?b:x;}
    static float Unit(float x){return x<=0?0:x>=1?1:x;}
    static float Ease(float x){x=Unit(x);return x*x*(3-2*x);}
    // Offset from the insertion point to the brass pivot in the closed artwork.
    internal static float FanPin(int n){return (float)Math.Round(n*18.0/56)*.81f;}
    public Tassel(int n,int length,bool fan=false) {
        pendant=fan;
        if(fan){
            // The clasp stays below the insertion point, even on a full backswing.
            size=Math.Max(5,(int)(n*.318f));spread=n*.32f;
            socket=new PointF(.5f+n*.020f,.5f+FanPin(n));
        }else{
            size=Spear.Span(n);spread=Spear.Breadth(n)*.807f;socket=Spear.Knot(n);
        }
        ribbon=!fan && length>=0;silk=ribbon?new Silk(n,Math.Max(0,length)):null;
        for(int i=0;i<=N;i++){
            float t=i/(float)N;
            rest[i]=fan?.74f*(1-Ease(t*2.38f))+.079f-.105f*Sin(t*5.5f):-.118f-.745f*Sin(t*6.5+.03)+.145f*Sin(t*10.1);
        }
        Clear();
    }
    void Rest() {
        for(int i=0;i<=N;i++){bend[i]=rest[i];rate[i]=0;}
        windX=windY=pressure=roll=slack=0;side=-1;
    }
    public void Clear() {
        last=-1;previousOffset=previousY=0; Moving=streak=false;Rest();if(silk!=null)silk.Clear();Bounds=Rectangle.Empty;
    }
    void Integrate(float dt,float vx,float vy) {
        float k=1-(float)Math.Exp(-dt*36);
        windX+=(vx-windX)*k;windY+=(vy-windY)*k;
        float speed=(float)Math.Sqrt(windX*windX+windY*windY);
        float force=speed/(speed+265f);
        pressure+=(force-pressure)*(1-(float)Math.Exp(-dt*22));
        if(Math.Abs(windX)>Math.Max(42,.14f*speed))side=windX>0?-1:1;
        // Gravity dominates small movements. Keep one side when travelling straight
        // down, avoiding oscillation between +pi and -pi at the top of the arc.
        float away=-windX, down=(pendant?148:225)-windY;
        if(down<0 && Math.Abs(away)<speed*.145f)away=side*speed*.145f;
        float direction=Limit((float)Math.Atan2(away,down),-2.18f,2.28f);
        float weight=Unit(force*1.24f);
        roll+=dt*(6+speed*.006f);
        slack+=(pressure-slack)*dt*9;
        for(int i=0;i<=N;i++){
            float t=i/(float)N;
            float freedom=pendant?.37f+.63f*Ease(t*3.9f):.16f+.84f*Ease(t*3.8f);
            float w=weight*freedom;
            float equilibrium=rest[i]*(1-w)+direction*w;
            equilibrium+=Sin(roll-5.2*t)*.145f*t*pressure;
            float omega=(28-13.2f*t)*(1+.54f*pressure);
            float damping=.405f-.18f*t+.26f*pressure;
            if(pendant){omega*=1.31f;damping+=.025f;}
            float curve=0;
            if(i>0)curve+=bend[i-1]-rest[i-1]-bend[i]+rest[i];
            if(i<N)curve+=bend[i+1]-rest[i+1]-bend[i]+rest[i];
            accel[i]=omega*omega*(equilibrium-bend[i])-2*omega*damping*rate[i]+curve*590;
        }
        for(int i=0;i<=N;i++) {
            rate[i]=Limit(rate[i]+accel[i]*dt,-39,39);
            bend[i]=Limit(bend[i]+rate[i]*dt,-2.44f,2.54f);
        }
    }
    void Geometry(float x,float y) {
        sx[0]=x+socket.X;sy[0]=y+socket.Y;
        for(int i=0;i<=N;i++) {
            float t=i/(float)N, angle=bend[i];
            nx[i]=Cos(angle);ny[i]=-Sin(angle);
            if(i<N){sx[i+1]=sx[i]-ny[i]*Length/N;sy[i+1]=sy[i]+nx[i]*Length/N;}
            float full=.023f+.057f*Sin(Math.Pow(t,.79)*Math.PI);
            body[i]=spread*full*(1-.26f*pressure)*(.42f+.58f*(1-Ease((t-.61f)*2.56f)));
            if(pendant){
                // Short twisted cord, bead, then a gently flared silk brush.
                body[i]=spread*(.019f+.060f*Ease((t-.19f)*3.2f)+.014f*t)*(1-.21f*pressure);
            }
            wave[i]=size*(.004f+.018f*t)*Sin(8.1*t-1.8+slack*Sin(roll)*1.1);
            float h=.5f+.5f*Sin(12*t+.84f*angle+slack*.7f*Sin(roll));
            sheen[i]=h*h;
        }
    }
    // Desktop coordinates are those of the pointer hotspot. A stationary strand
    // remains visible, but needs no allocation or further painting after settling.
    public bool Step(double now,float x,float y,float offset=0) {
        return StepPose(now,x,y,offset,offset);
    }
    // Motion of the ferrule contributes to the swing but never counts as
    // pointer travel, so a click in place cannot spawn a long ribbon.
    internal bool StepPose(double now,float x,float y,float offset,float offsetY) {
        float dx=x-ox,dy=y-oy;
        bool first=last<0 || now<last || now-last>.18 || dx*dx+dy*dy>480*480;
        if(first) {
            Clear();last=now;lastMove=now-2;ox=x;oy=y;dx=dy=0;
        }
        bool moved=dx!=0 || dy!=0;
        float impulse=offset-previousOffset,impulseY=offsetY-previousY;
        previousOffset=offset;previousY=offsetY;
        bool turning=impulse!=0 || impulseY!=0;
        if(moved || turning)lastMove=now;
        if(!first && !moved && !turning && !Moving){last=now;return false;}
        float dt=Limit((float)(now-last),.001f,.075f);
        float kick=impulse*(pendant?18f/size*4.9f:44f/size*1.9f);
        float vx=(dx+kick)/dt,vy=(dy+(pendant?-.24f*kick:impulseY*(44f/size)*1.9f))/dt, v=(float)Math.Sqrt(vx*vx+vy*vy);
        if(v>4000){vx*=4000/v;vy*=4000/v;}
        int steps=(int)Math.Ceiling(dt*300);
        for(int i=0;i<steps;i++)Integrate(dt/steps,vx,vy);
        last=now; ox=x;oy=y;
        Moving=now-lastMove<(pendant?.83:1.10);
        if(!Moving)Rest();
        if(pendant)offset=offsetY=0;
        Geometry(x+offset,y+offsetY);
        streak=ribbon && silk.Step(now,sx[11],sy[11],moved);
        float pad=.15f*spread+3;
        float left=sx[0],right=left,top=sy[0],bottom=top;
        for(int i=1;i<=N;i++){
            left=Math.Min(left,sx[i]);right=Math.Max(right,sx[i]);
            top=Math.Min(top,sy[i]);bottom=Math.Max(bottom,sy[i]);
        }
        Bounds=Rectangle.FromLTRB((int)Math.Floor(left-pad),(int)Math.Floor(top-pad),(int)Math.Ceiling(right+pad),(int)Math.Ceiling(bottom+pad));
        if(streak)Bounds=Rectangle.Union(Bounds,silk.Bounds);
        return true;
    }
    struct Fiber {
        public float offset,phase,curl,radius,reach,value,alpha,lag;
        public Fiber(float offset,float phase,float curl,float radius,float reach,float value,float alpha,float lag){
            this.offset=offset;this.phase=phase;this.curl=curl;this.radius=radius;
            this.reach=reach;this.value=value;this.alpha=alpha;this.lag=lag;
        }
    }
    static Fiber[] Fibers() {
        // Fixed seed keeps the same hairs through the entire gesture.
        Random rng=new Random(337);Fiber[] hairs=new Fiber[72];
        hairs[0]=new Fiber(-.1f,.1f,.05f,.77f,.97f,.36f,1,0);
        for(int j=1;j<hairs.Length;j++){
            bool group=j<=11,fly=j>=64;
            float u=(float)rng.NextDouble();
            float pos=group?(j-6)/6f:fly?(j%2==0?-1:1)*(.94f+u*.34f):u*1.87f-.93f;
            hairs[j]=new Fiber(pos,(float)rng.NextDouble()*6.28f,
              (fly?.42f:group?.14f:.20f),group?.22f+(float)rng.NextDouble()*.09f:.037f+(float)rng.NextDouble()*.031f,
              (group?.73f:.81f)+(float)rng.NextDouble()*(group?.23f:.225f), .39f+(float)rng.NextDouble()*.58f,
              group?.96f:fly?.44f:.84f, ((float)rng.NextDouble()-.5f)*(fly?.042f:.015f));
        }
        return hairs;
    }
    static readonly Fiber[] fibers=Fibers();
    // Fine strands for the large still and cursors. The live small sizes
    // preserve the low-cost articulated bundle used for desktop motion.
    static readonly Fiber[] detail=FineStrands();
    static Fiber[] FineStrands() {
        Random random=new Random(44);
        Fiber[] result=new Fiber[430];
        for(int i=0;i<result.Length;i++) {
            float d=(float)random.NextDouble();
            float u=2f*d-1f;
            result[i]=new Fiber(u*1.042f,(float)random.NextDouble()*6.283f,.105f+.095f*d,
                .0035f+.012f*(float)random.NextDouble(),.73f+.33f*(float)random.NextDouble(),
                .14f+.96f*(float)random.NextDouble(),.29f+.37f*(float)random.NextDouble(),.002f*u);
        }
        return result;
    }
    float[] stamp=new float[0]; uint[] behind=new uint[0];
    struct FilamentPoint {
        public float x,y,r,red,green,blue;
    }
    FilamentPoint Vertex(Fiber f,int i) {
        float t=i/(float)N;
        float flare=Sin(t*3.141593f);
        float lane=f.offset+f.curl*Sin(7.6*t+f.phase+slack*.6f)*flare;
        float drift=f.lag*size*t*Limit(rate[i]/11,-1,1);
        float free=Ease((t-.41f)*1.72f);
        float strandEnd=size*free*(.068f*Sin(f.phase+1.35f)+.039f*Sin(f.phase*3+7*t+.8*slack*Sin(roll)));
        float offset=lane*body[i]+wave[i]*Cos(f.phase)*t+drift+strandEnd;
        if(pendant)offset=lane*body[i]+wave[i]*Cos(f.phase)*t+.6f*drift+.32f*strandEnd;
        float tail=1-Ease((t-f.reach+.26f)/.27f);
        float shine=Unit(1-Math.Abs(lane+.24f-.29f*Sin(6.2*t+slack))*1.7f);
        float glint=sheen[i]*(.27f+.73f*shine);
        float tone=(.32f+.79f*f.value)*(.89f+.19f*shine);
        FilamentPoint p;
        p.x=sx[i]-Bounds.X+nx[i]*offset-.5f;
        p.y=sy[i]-Bounds.Y+ny[i]*offset-.5f;
        p.r=((body[i]*f.radius)+.145f)*tail;
        if(size>120 && f.alpha<.85f)p.r=Math.Min(p.r,.92f);
        p.red=Limit((168+87*shine+89*glint)*tone-15,43,255);
        p.green=(7+14*shine+72*glint*glint)*tone;
        p.blue=(12+8*shine+39*glint*glint)*tone;
        if(pendant){
            p.red=Limit(p.red*1.16f+12,64,255);p.green*=.85f;
            if(i<4){p.r=.19f+spread*.015f;p.red=186;p.green=21;p.blue=12;}
        }
        return p;
    }
    // Analytic antialiasing at the native display size. Use the maximum coverage
    // within one continuous hair, then alpha-composite it over the other hairs.
    unsafe void Span(IntPtr bits,int stride,FilamentPoint a,FilamentPoint b,float opacity,int id) {
        float dx=b.x-a.x,dy=b.y-a.y,inv=1/Math.Max(.0001f,dx*dx+dy*dy),pad=Math.Max(a.r,b.r)+.8f;
        int lx=Math.Max(0,(int)(Math.Min(a.x,b.x)-pad)),rx=Math.Min(Bounds.Width-1,(int)(Math.Max(a.x,b.x)+pad));
        int ly=Math.Max(0,(int)(Math.Min(a.y,b.y)-pad)),ry=Math.Min(Bounds.Height-1,(int)(Math.Max(a.y,b.y)+pad));
        for(int y=ly;y<=ry;y++) {
            uint* row=(uint*)((byte*)bits+y*stride);
            for(int x=lx;x<=rx;x++){
                float u=Unit(((x-a.x)*dx+(y-a.y)*dy)*inv);
                float px=x-a.x-u*dx,py=y-a.y-u*dy;
                float rad=a.r+u*(b.r-a.r),d2=px*px+py*py;
                if(d2>(rad+.54f)*(rad+.54f))continue;
                float cov=opacity*Unit(rad+.54f-(float)Math.Sqrt(d2))*Unit(rad*2.45f);
                if(cov<.006f)continue;
                int index=y*Bounds.Width+x;
                float mark=id+cov;
                if(stamp[index]>=mark)continue;
                if(stamp[index]<id)behind[index]=row[x];
                stamp[index]=mark;
                uint old=behind[index];
                float trans=1-cov;
                int a1=(int)(255*cov+(old>>24)*trans+.5f);
                int r=(int)((a.red+(b.red-a.red)*u)*cov+((old>>16)&255)*trans+.5f);
                int g=(int)((a.green+(b.green-a.green)*u)*cov+((old>>8)&255)*trans+.5f);
                int blue=(int)((a.blue+(b.blue-a.blue)*u)*cov+(old&255)*trans+.5f);
                row[x]=(uint)((a1<<24)|(r<<16)|(g<<8)|blue);
            }
        }
    }
    public unsafe void Render(IntPtr bits,int stride) {
        int w=Bounds.Width,h=Bounds.Height;
        if(w<=0||h<=0||stride<4*w)throw new ArgumentException("Invalid overlay surface");
        if(stamp.Length<w*h){int len=Math.Max(stamp.Length*2,w*h);stamp=new float[len];behind=new uint[len];}
        Array.Clear(stamp,0,w*h);
        for(int y=0;y<h;y++){
            uint* p=(uint*)((byte*)bits+y*stride);
            for(int x=0;x<w;x++)p[x]=0;
        }
        if(streak) {
            int offset=(silk.Bounds.Y-Bounds.Y)*stride+(silk.Bounds.X-Bounds.X)*4;
            silk.Render(IntPtr.Add(bits,offset),stride);
        }
        int count=fibers.Length+(size>120?detail.Length:0);
        for(int j=0;j<count;j++){
            Fiber f=j<fibers.Length?fibers[j]:detail[j-fibers.Length];
            int first=pendant && j!=0?4:0;
            FilamentPoint a=Vertex(f,first);
            for(int i=first+1;i<=N;i++){
                FilamentPoint b=Vertex(f,i);Span(bits,stride,a,b,f.alpha,2*j+1);
                if(i>2 && b.r<=.001f)break;
                a=b;
            }
        }
        if(pendant){
            FilamentPoint knot=new FilamentPoint();
            knot.x=sx[4]-Bounds.X-.5f;knot.y=sy[4]-Bounds.Y-.5f;
            knot.r=.20f+.047f*spread;knot.red=103;knot.green=43;knot.blue=13;
            Span(bits,stride,knot,knot,1,2*count+2);
            knot.x-=knot.r*.21f;knot.y-=knot.r*.25f;knot.r*=.64f;
            knot.red=255;knot.green=194;knot.blue=88;
            Span(bits,stride,knot,knot,1,2*count+4);
        }
    }
}
}
