// Offline art for the cursor.  All coordinates describe a 2-D relief in icon space.
// Build with Framework csc /optimize+ /out:开发验证\BronzeArt.exe 源码\BronzeArt.cs
// From the repository root run 开发验证\BronzeArt.exe
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
class BronzeArt {
    const int N=1024;
    const double co=.94437637,si=.32886665;
    enum Finish { Air,Cast,Rim,Gold,Recess,Silk,Edge,Eye }
    struct Sample {
        public double z;
        public Finish m;
        public Sample(double height,Finish metal){ z=height;m=metal; }
    }
    static double Clamp(double x){return x<0?0:x>1?1:x;}
    static double Len(double x,double y){return Math.Sqrt(x*x+y*y);}
    static double Union(double a,double b,double k){
        double q=Math.Max(k-Math.Abs(a-b),0);
        return Math.Min(a,b)-q*q/(4*k);
    }
    static double Seg(double x,double y,double a,double b,double c,double d){
        double u=c-a,v=d-b;
        double t=Clamp(((x-a)*u+(y-b)*v)/(u*u+v*v));
        return Len(x-a-u*t,y-b-v*t);
    }
    static double Bell(double x){return 1/(1+x*x);}
    static double Frac(double x){return x-Math.Floor(x);}
    static double Hash(int i,int j){
        unchecked{uint u=(uint)(i*32423+j*963317);
            u=(u^(u>>13))*0x85ebca6bu;u=(u^(u>>16))*0xc2b2ae35u;
            return (u^(u>>15))*(1.0/4294967296.0);}
    }
    static double Noise(double x,double y){
        int i=(int)Math.Floor(x),j=(int)Math.Floor(y);
        double a=x-i,b=y-j;a*=a*(3-2*a);b*=b*(3-2*b);
        return (Hash(i,j)*(1-a)+Hash(i+1,j)*a)*(1-b)+(Hash(i,j+1)*(1-a)+Hash(i+1,j+1)*a)*b;
    }
    static Sample Mask(double x,double y,double r){
        double top=37+Math.Sqrt(Math.Max(0,1-r*r/1296))*8;
        if(r>30)return new Sample(34+4*(36-r)/6+3*Bell((r-33.2)/1.3),Finish.Gold);
        if(r>27)return new Sample(36+3*Bell((r-28)/1.3),Finish.Recess);
        x=Math.Abs(x);
        // A stylized, symmetrical tiger mask, bossed brows and relief fangs.
        double eye=Len((x-11)*.75,(y+3)+(x-11)*.41);
        double brow=Seg(x,y,3,-7,20,-16);
        brow=Math.Min(brow,Seg(x,y,21,-16,20,-9));
        double nose=Len(.62*x,y-6);
        double cheek=Seg(x,y,10,5,21,0);
        double band=Seg(x,y,0,-19,10,-21);
        band=Math.Min(band,Seg(x,y,0,-13,6,-15));
        double tooth=Seg(x,y,11,12,9,21);
        double jaw=Math.Abs(Len(x*.85,y-7)-11);
        if(eye<3.3)return new Sample(top+4-eye,Finish.Eye);
        if(nose<4)return new Sample(top+4-nose,Finish.Rim);
        if(brow<3.7||cheek<2.8||tooth<2.2||band<1.6||jaw<1.5||x<2.5&&y<2)
            return new Sample(top+5*Bell(brow/3)+4*Bell(cheek/2.5)+3*Bell(jaw/2)+4*Bell(tooth/2)+3*Bell(x/3)+2*Bell(band/2),Finish.Gold);
        return new Sample(top-4+1.5*Math.Cos(x*.34+y*.44),Finish.Recess);
    }
    static Sample Surface(double X,double Y){
        double x=(X-94)*co+(Y-102)*si,y=(Y-102)*co-(X-94)*si;
        double u=Math.Abs(x-165);
        double block=Math.Max(u-165,Math.Abs(y-13)-47);
        double rings=500,hole=500,angle=0;
        for(int i=0;i<4;i++){
            double a=x-i*110,b=y+(i==1||i==2?16:0);
            double radius=Len(a,b);
            rings=Union(rings,radius-69,8);
            if(radius<hole){hole=radius;angle=Math.Atan2(a,b);}
        }
        double d=Union(rings,block,13);
        // Red lacquered silk spans the palm arch between two carved bronze caps.
        double s=Math.Max(0,u-91),bow=y-170+.0011*u*u;
        double handle=Len(s,bow)-25;
        double arm=Seg(u,y,162,33,147,111)-23;
        arm=Union(arm,Seg(u,y,147,111,96,161)-23,17);
        d=Union(d,arm,22);
        d=Union(d,handle,15);
        double peak=(X+Y)*.70710678,side=(X-Y)*.70710678;
        double fang=Math.Max(97-peak,0);
        double spine=Math.Max(Math.Abs(side)-peak*.445,peak-101);
        d=Union(d,spine,3);
        d=Math.Max(d,35-hole);
        double seal=Len(u,y-173);
        if(seal<36)return Mask(u,y-173,seal);
        if(d>=0)return new Sample(-50,Finish.Air);
        double e=-d;
        double z=11+10*Math.Sqrt(Clamp(e/11))+3.8*(1-Math.Exp(-e*.07));
        Finish m=Finish.Cast;
        if(e<2.1){m=Finish.Recess;z-=2.2-e;}
        else if(e<9)m=Finish.Rim;
        // Two levels of chamfer, an incised line and a gilt bead.
        z+=1.8*Bell((e-5.9)/1.7)-2.2*Bell((e-10.2)/1.3);
        if(e>9.2&&e<11.2)m=Finish.Recess;
        if(hole<=53 && e>11){
            double q=hole-47;
            z+=2.8*Bell((q-1)/1.7)-2*Bell((q-4.6)/.95);
            m=q<3.45?Finish.Gold:Finish.Recess;
        }else if(hole<68 && e>=11){
            double rot=angle*19,rad=hole-58;
            double motif=Math.Min(Math.Abs(rad-3.6*Math.Sin(rot)),Math.Abs(rad+3.6*Math.Sin(rot)));
            z+=1.9*Bell(motif/1.15)-1;
            m=motif<1.35?Finish.Rim:Finish.Cast;
        }
        // Rivets at the joins and a series of chased chevrons.
        double join=Len(Math.Min(Math.Abs(u-110),u),y-(u>55?21:14));
        if(join<11){
            z=24+6*Math.Sqrt(Clamp(1-join*join/81));m=join>8?Finish.Recess:Finish.Gold;
        }
        if(y>61&&u>98&&e>11){
            double p=Frac((y+u*.49+Math.Abs(e-17)*.85)/14);
            z+=2.3*Math.Cos(6.283*p);m=p<.16||p>.84?Finish.Gold:Finish.Cast;
        }
        if(u<113 && Math.Abs(bow)<26 && y>116){
            double r=Clamp(1-bow*bow/(26*26));
            if(u>92){
                z=15+17*Math.Sqrt(r)+3*Math.Cos((u-94)*.745);
                m=u>99&&u<104?Finish.Recess:Finish.Gold;
            }else{
                double t=(u+bow*.29+bow*bow*.004)/13.7;
                double fold=Frac(t);
                z=14+19*Math.Sqrt(r)+2.0*Math.Sin(3.14*fold)-1.2*Bell(fold*18)+.28*Math.Sin(t*58);
                m=Finish.Silk;
            }
        }
        // The upper left ridge leads the eye to the exact native hot spot.
        if(spine<0 && peak<92 && hole>47){
            double ridge=(peak*.445-Math.Abs(side));
            double scroll=peak+Math.Abs(side)*.61;
            z=12+.31*ridge+.074*peak+3.5*Bell(side/2.2);
            m=side>0?Finish.Edge:Finish.Rim;
            if(ridge<2.4)m=Finish.Recess;
            else if(ridge<6){m=Finish.Gold;z+=1.7;}
            if(scroll>77){m=Finish.Gold;z+=3*Math.Cos(.49*scroll);}
        }
        return new Sample(z,m);
    }
    static byte Byte(double v){return (byte)Math.Max(0,Math.Min(255,(int)(v+.5)));}
    static Sample[] field=new Sample[N*N];
    static double Z(int x,int y){
        return x<0||x>=N||y<0||y>=N?-50:field[x+N*y].z;
    }
    static void Shade(byte[] data,int x,int y){
        int k=x+N*y;Sample p=field[k]; Finish m=p.m;
        bool wall=m==Finish.Air;
        if(wall){
            for(int j=1;j<26;j+=2)if(Z(x-j/3,y-j)>0){p=field[(x-j/3)+(y-j)*N];break;}
            if(p.m==Finish.Air)return;
        }
        double g=Hash(x,y),grain=Noise(.26*x,.26*y);
        double bruise=Noise(x*.039,y*.039)*.54+Noise(x*.11,y*.11)*.27+grain*.19;
        double scuff=Noise(.021*x-.002*y,.43*y+.32*x);
        bool gilt=m==Finish.Gold||m==Finish.Rim||m==Finish.Edge;
        double rough=gilt?.054:m==Finish.Cast?.17:.105;
        double nx=(Z(x-1,y)-Z(x+1,y))*.93+rough*(grain-.5+g*.43-.2);
        double ny=(Z(x,y-1)-Z(x,y+1))*.93+rough*(scuff-.5+g*.46-.23);
        double nz=1/Math.Sqrt(1+nx*nx+ny*ny);nx*=nz;ny*=nz;
        double key=Clamp(-.42*nx-.66*ny+.61*nz);
        double line=ny*2*nz+.37*nx+.0011*x-.0015*y;
        double gleam=Bell((line+.64)*8)+.37*Bell((line-.48)*21);
        double hit=Math.Pow(Clamp(-.399*nx-.524*ny+.752*nz),18);
        double edge=Math.Pow(Clamp(.79*nx-.44*ny+.418*nz),16);
        double light=(.27+.74*key+.33*gleam+.38*hit)*(.87+.24*bruise);
        double spec=(gleam*62+hit*158+edge*190)*(gilt?1:.48);
        light*=1+(g-.5)*.16+(grain-.5)*.21+(scuff-.5)*.17;
        double r=116,b=47,l=76;
        if(m==Finish.Gold){r=234;l=159;b=72;}
        if(m==Finish.Rim){r=184;l=131;b=78;}
        if(m==Finish.Edge){r=242;l=219;b=167;}
        if(m==Finish.Recess){r=50;l=32;b=22;spec*=.41;}
        if(m==Finish.Silk){r=193;l=17;b=14;spec*=.22;light*=1.08;}
        if(m==Finish.Eye){r=255;l=130;b=23;light+=.35;}
        if(wall){light=.46+.27*bruise+.07*g;r=85;l=62;b=39;spec=0;}
        double patina=(m==Finish.Cast||m==Finish.Recess||wall||m==Finish.Rim)?Clamp((bruise-(m==Finish.Rim?.66:.36))*3.3):0;
        r+=(38-r)*patina;l+=(110-l)*patina;b+=(93-b)*patina;
        double ao=1;
        if(!wall){
            for(int i=0;i<4;i++){
                int dx=i==0?-9:i==1?9:0,dy=i==2?-9:i==3?9:0;
                ao-=.12*Clamp((Z(x+dx,y+dy)-p.z-2)/6);
            }
        }
        data[4*k]=Byte((b*light+spec*.78)*ao);
        data[4*k+1]=Byte((l*light+spec*.97)*ao);
        data[4*k+2]=Byte((r*light+spec)*ao);
        data[4*k+3]=255;
    }
    public static void Main(){
        Parallel.For(0,N,delegate(int y){for(int x=0;x<N;x++)field[x+N*y]=Surface((x+.5)*498/N,(y+.5)*498/N);});
        byte[] data=new byte[N*N*4];
        Parallel.For(0,N,delegate(int y){for(int x=0;x<N;x++)Shade(data,x,y);});
        using(var bmp=new Bitmap(N,N,PixelFormat.Format32bppArgb)){
            var map=bmp.LockBits(new Rectangle(0,0,N,N),ImageLockMode.WriteOnly,bmp.PixelFormat);
            Marshal.Copy(data,0,map.Scan0,data.Length);bmp.UnlockBits(map);
            bmp.Save(@"原画\青铜指虎.png",ImageFormat.Png);
        }
    }
}
