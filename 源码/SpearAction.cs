using System;
using System.Drawing;

namespace HongYing {
// Tip is relative to the unmoving system hot spot. Angles are in radians in
// screen space. Rotation and translation never feed into Windows input.
internal struct Pose {
    public float X,Y,Angle;
    public Pose(float dx,float dy,float radians){X=dx;Y=dy;Angle=radians;}
    public PointF Map(float x,float y){
        float c=(float)Math.Cos(Angle),s=(float)Math.Sin(Angle);
        return new PointF(X+c*x-s*y,Y+s*x+c*y);
    }
    public static Pose Blend(Pose a,Pose b,double t){
        float u=(float)Math.Max(0,Math.Min(1,t));u=u*u*(3-2*u);
        return new Pose(a.X+(b.X-a.X)*u,a.Y+(b.Y-a.Y)*u,a.Angle+(b.Angle-a.Angle)*u);
    }
}
// Each stroke has a different preparation, extension and follow-through.
// The grip drives a rigid weapon, with the knot transformed with the blade.
internal sealed class SpearAction {
    public const double Chain=.90;
    public readonly Embers Drops=new Embers();
    readonly Strike straight=new Strike();
    readonly int size,span,margin,canvas;
    readonly byte[] buffer;
    readonly PointF socket;
    readonly bool dots;
    double lastRight=-10,start=-10,release=-10,phase;
    int combo;
    Point anchor;
    Pose first,stopping;
    bool emitted;
    public int Move {get;private set;} // -1 left jab, 0 rest, 1 lift, 2 lunge, 3 parry
    public bool Active {get{return Move!=0;}}
    public Pose Current {get;private set;}
    public PointF KnotShift {get;private set;}
    public int Canvas {get;private set;}
    public Point At {get;private set;}
    public SpearAction(int n,bool particles=true){
        size=n;span=Spear.Span(n);dots=particles;socket=Spear.Knot(n);
        margin=(int)Math.Ceiling(span*.94)+5;canvas=margin+2*span+6;
        buffer=new byte[canvas*canvas*4];Canvas=n;
    }
    public void Clear(){
        lastRight=-10;combo=0;Drops.Clear();End();
    }
    void End(){
        Move=0;straight.Clear();start=release=-10;Current=new Pose();KnotShift=PointF.Empty;Canvas=size;
    }
    Pose Turn(float angle,float dx,float dy){
        float handle=span*.68f,c=(float)Math.Cos(angle),s=(float)Math.Sin(angle);
        return new Pose(handle*(1-c+s)+dx*span,handle*(1-c-s)+dy*span,angle);
    }
    Pose Swing(Pose a,Pose b,double t){
        // Interpolate the hand, then rotate the pole about it. Interpolating
        // tip positions directly would cut a straight chord across the arc.
        float grip=span*.68f;
        PointF h0=a.Map(grip,grip),h1=b.Map(grip,grip);
        Pose hand=Pose.Blend(new Pose(h0.X,h0.Y,a.Angle),new Pose(h1.X,h1.Y,b.Angle),t);
        PointF tip=hand.Map(-grip,-grip);
        return new Pose(tip.X,tip.Y,hand.Angle);
    }
    static double Apex(int move){return move==1?.105:move==2?.078:move==3?.126:.052;}
    static double Finish(int move){return move==1?.263:move==2?.221:.292;}
    Pose Route(double age){
        Pose wind,peak,follow;
        double prep;
        if(Move==1){
            prep=.037;wind=Turn(-.23f,.041f,.050f);
            peak=Turn(.638f,-.182f,-.227f);follow=Turn(-.056f,.012f,.022f);
        }else if(Move==2){
            prep=.028;wind=Turn(.052f,.089f,.083f);
            peak=Turn(0,-.37f,-.37f);follow=Turn(.005f,.059f,.059f);
        }else{
            prep=.048;wind=Turn(.437f,.063f,-.053f);
            peak=Turn(-.87f,-.182f,-.215f);follow=Turn(.087f,.026f,-.018f);
        }
        double peakTime=Apex(Move),end=Finish(Move),back=peakTime+(end-peakTime)*.67;
        if(age<prep)return Swing(first,wind,age/prep);
        if(age<peakTime)return Swing(wind,peak,(age-prep)/(peakTime-prep));
        if(age<back)return Swing(peak,follow,(age-peakTime)/(back-peakTime));
        return Swing(follow,new Pose(),(age-back)/(end-back));
    }
    public void Step(double now,Point hot,bool left,bool down,bool right,bool rightHeld){
        Drops.Tick(now,hot);
        if(left || right){
            first=Current;anchor=hot;start=now;release=-10;emitted=false;
            if(left){lastRight=-10;combo=0;Move=-1;}
            else{
                combo=now>=lastRight && now-lastRight<=Chain?combo%3+1:1;
                lastRight=now;Move=combo;straight.Clear();
            }
        }
        if(!Active)return;
        phase=now-start;
        int dx=hot.X-anchor.X,dy=hot.Y-anchor.Y;
        if(phase<0 || phase>.5 || Math.Abs(dx)>480 || Math.Abs(dy)>480){End();return;}
        bool drag=(Move<0?down:rightHeld) && dx*dx+dy*dy>=25;
        if(drag && release<0){release=now;stopping=Current;combo=0;lastRight=-10;}
        if(release>=0){
            if(now-release>=.036){End();return;}
            Current=Pose.Blend(stopping,new Pose(),(now-release)/.036);
        }else{
            if(Move<0){
                float d=straight.Update(now,hot,size,left,down);
                if(!straight.Active){End();return;}
                // A rapid hand-off from a rotated stance has no single-frame pop.
                Current=Math.Abs(first.Angle)>.0001f && phase<.052
                    ?Pose.Blend(first,new Pose(-Math.Min(22f,span*.216f),-Math.Min(22f,span*.216f),0),phase/.052)
                    :new Pose(d,d,0);
            }else{
                if(phase>=Finish(Move)){End();return;}
                Current=Route(phase);
            }
            if(!emitted && phase>=Apex(Move)){
                emitted=true;
                if(dots && (Move==-1 || Move==2)){
                    int d=(int)Math.Round(Move<0?Math.Min(22f,span*.216f):span*.37f);
                    Drops.Emit(start+Apex(Move),new Point(hot.X-d,hot.Y-d),span,Move==2);
                    Drops.Tick(now,hot);
                }
            }
        }
        Pose pose=Current;
        pose.X=(float)Math.Round(pose.X);pose.Y=(float)Math.Round(pose.Y);
        // Rotate around the centre of the first pixel. Tassel coordinates
        // are measured from the upper left corner of that pixel.
        PointF knot=pose.Map(socket.X-.5f,socket.Y-.5f);
        KnotShift=new PointF(knot.X+.5f-socket.X,knot.Y+.5f-socket.Y);
    }
    // A thin edge reflection follows only the cutting part of the arc.
    // Sample its path in time so the curve looks the same at 60 and 144 Hz.
    void Trace(){
        if((Move!=1 && Move!=3) || release>=0)return;
        double apex=Apex(Move),prep=Move==1?.037:.048;
        double end=Math.Min(phase,apex),begin=Math.Max(prep,phase-.075);
        if(end<=begin)return;
        float scale=span/44f;
        double steps=Math.Max(1,Math.Ceiling((end-begin)*2700));
        for(int j=0;j<=steps;j++){
            double time=begin+(end-begin)*j/steps;
            Pose p=Route(time);
            float u=(float)((time-prep)/(apex-prep));
            float weight=(float)(1-(phase-time)/.075)*(float)Math.Sin(Math.PI*u);
            if(weight<=0)continue;
            float x=margin+p.X,y=margin+p.Y;
            Embers.Dot(buffer,canvas,x,y,scale*(.64f+weight*1.7f),.14f*weight,194,13,13);
            Embers.Dot(buffer,canvas,x,y,scale*.43f,.55f*weight,255,170,99);
            PointF edge=p.Map(2.25f*scale,2.25f*scale);
            Embers.Dot(buffer,canvas,edge.X+margin,edge.Y+margin,.37f*scale,.33f*weight,202,33,20);
        }
    }
    public byte[] Frame(byte[] steel,Point hot){
        if(steel==null || !Active){Canvas=size;At=hot;return null;}
        int tx=(int)Math.Round(Current.X),ty=(int)Math.Round(Current.Y);
        if(Math.Abs(Current.Angle)<.0005 && (Move<0 || Move==2 || release>=0)){
            At=new Point(hot.X+tx,hot.Y+ty);Canvas=size;return steel;
        }
        Canvas=canvas;At=new Point(hot.X-margin,hot.Y-margin);
        Array.Clear(buffer,0,buffer.Length);Trace();
        float c=(float)Math.Cos(Current.Angle),s=(float)Math.Sin(Current.Angle);
        int ox=margin+tx,oy=margin+ty;
        float endX=ox+(span-1)*(c-s),endY=oy+(span-1)*(c+s);
        int pad=(int)Math.Ceiling(span*.23f)+4;
        int x0=Math.Max(0,(int)Math.Min(ox,endX)-pad),x1=Math.Min(canvas-1,(int)Math.Max(ox,endX)+pad);
        int y0=Math.Max(0,(int)Math.Min(oy,endY)-pad),y1=Math.Min(canvas-1,(int)Math.Max(oy,endY)+pad);
        for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
            float u=(x-ox)*c+(y-oy)*s,v=(y-oy)*c-(x-ox)*s;
            if(u<=-1 || v<=-1 || u>=span || v>=span)continue;
            int i=(int)Math.Floor(u),j=(int)Math.Floor(v),outAt=4*(y*canvas+x);
            float fx=u-i,fy=v-j;
            float a=Sample(steel,i,j,fx,fy,3);
            if(a<.4f)continue;
            float sharpen=Math.Min(1.21f,255/a);
            float keep=1-a*sharpen/255;
            for(int k=0;k<3;k++){
                float value=Sample(steel,i,j,fx,fy,k);
                buffer[outAt+k]=(byte)Math.Min(255,(int)(value*sharpen+buffer[outAt+k]*keep+.5f));
            }
            buffer[outAt+3]=(byte)Math.Min(255,(int)(a*sharpen+buffer[outAt+3]*keep+.5f));
        }
        return buffer;
    }
    float Sample(byte[] src,int x,int y,float u,float v,int channel){
        int p=4*(y*size+x)+channel,row=size*4;
        float a=x<0 || y<0?0:src[p];
        float b=y<0?0:src[p+4],c=x<0?0:src[p+row],d=src[p+row+4];
        return (a+(b-a)*u)*(1-v)+(c+(d-c)*u)*v;
    }
}


// Short-lived vermilion dots stay at the point of extension in screen space.
// A bounded ring of bursts allows a fast double-click to leave two marks.
internal sealed class Embers {
    public const double Lifetime=.435;
    struct Spark {public float x,y,r,life,fall,heat;}
    sealed class Burst{
        public bool live;
        public double start;
        public Point center;
        public float scale;
        public readonly Spark[] specks=new Spark[23];
    }
    readonly Burst[] pool={new Burst(),new Burst(),new Burst(),new Burst(),new Burst(),new Burst()};
    readonly Random random=new Random(416);
    int cursor;
    double time;
    byte[] tile;
    public int Count {get;private set;}
    public int Total {get;private set;}
    public Point Last {get;private set;}
    public Rectangle Bounds {get;private set;}
    public void Clear(){
        foreach(var b in pool)b.live=false;
        Count=0;Bounds=Rectangle.Empty;
    }
    float Random01(){return (float)random.NextDouble();}
    public void Emit(double now,Point at,int span,bool deep){
        Burst b=pool[cursor];cursor=(cursor+1)%pool.Length;
        b.live=true;b.center=Last=at;b.start=now;b.scale=span/44f*(deep?1.11f:1);
        Total++;
        for(int k=0;k<b.specks.Length;k++){
            double angle=2.39996*k+Random01()*.65;
            float distance=k==0?0:k<9?1.75f+Random01()*4.7f:6.3f+Random01()*8.9f;
            Spark spark=new Spark();
            spark.x=distance*((float)Math.Cos(angle)-.10f);
            spark.y=distance*((float)Math.Sin(angle)-.13f);
            spark.r=k==0?2.58f:k<9?.86f+Random01()*1.08f:.48f+Random01()*.67f;
            spark.heat=Random01();spark.fall=Random01()*4.5f;
            spark.life=k==0?1:.62f+.38f*Random01();b.specks[k]=spark;
        }
    }
    public void Tick(double now,Point hot){
        time=now;Count=0;Rectangle area=Rectangle.Empty;
        foreach(Burst b in pool){
            if(!b.live)continue;
            if(time-b.start>=Lifetime || time<b.start || Math.Abs(hot.X-b.center.X)>320 || Math.Abs(hot.Y-b.center.Y)>320){
                b.live=false;continue;
            }
            int radius=(int)Math.Ceiling(b.scale*24)+2;
            var r=new Rectangle(b.center.X-radius,b.center.Y-radius,radius*2+1,radius*2+1);
            area=Count==0?r:Rectangle.Union(r,area);Count++;
        }
        Bounds=area;
    }
    public static void Dot(byte[] buf,int n,float x,float y,float radius,float opacity,int red,int green,int blue){
        int left=Math.Max(0,(int)Math.Floor(x-radius-.55f)),right=Math.Min(n-1,(int)(x+radius+.55f));
        int top=Math.Max(0,(int)Math.Floor(y-radius-.55f)),bottom=Math.Min(n-1,(int)(y+radius+.55f));
        for(int iy=top;iy<=bottom;iy++)for(int ix=left;ix<=right;ix++){
            float dx=ix-x,dy=iy-y;
            float v=radius+.53f-(float)Math.Sqrt(dx*dx+dy*dy);
            if(v<=0)continue;
            float a=opacity*Math.Min(1,v),remain=1-a;
            int k=(iy*n+ix)*4;
            buf[k]=(byte)(blue*a+buf[k]*remain+.5f);
            buf[k+1]=(byte)(green*a+buf[k+1]*remain+.5f);
            buf[k+2]=(byte)(red*a+buf[k+2]*remain+.5f);
            buf[k+3]=(byte)(255*a+buf[k+3]*remain+.5f);
        }
    }
    public void Draw(IntPtr bits,int stride,Rectangle area){
        foreach(Burst b in pool){
            if(!b.live)continue;
            float s=b.scale,t=(float)((time-b.start)/Lifetime);
            int c=(int)Math.Ceiling(s*24)+2,n=c*2+1;
            if(tile==null || tile.Length!=4*n*n)tile=new byte[4*n*n];
            else Array.Clear(tile,0,tile.Length);
            float fade=1-t*t;
            Dot(tile,n,c,c,6.8f*s*(1-.39f*t),.12f*fade,224,4,15);
            for(int k=b.specks.Length-1;k>=0;k--){
                Spark p=b.specks[k];float u=t/p.life;
                if(u>=1)continue;
                float travel=.10f+.90f*(1-(float)Math.Pow(1-u,3.8));
                float x=c+p.x*travel*s,y=c+(p.y*travel+p.fall*t*t)*s;
                float r=Math.Max(.47f,s*p.r*(1-.54f*u)),a=1-u*u;
                Dot(tile,n,x,y,r+.28f*s,.74f*a,115,1,10);
                Dot(tile,n,x-.09f*s,y-.12f*s,r,a,174+(int)(81*p.heat),5+(int)(32*p.heat),17);
                if(k<9)Dot(tile,n,x-r*.24f,y-r*.27f,r*.48f,.90f*a,255,38+(int)(78*p.heat),25);
            }
            if(t<.19f)Dot(tile,n,c,c,1.72f*s,(1-t/.19f),255,218,136);
            Strike.Blit(bits,stride,area,new Point(b.center.X-c,b.center.Y-c),tile,n);
        }
    }
}
}
