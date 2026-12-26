using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Diagnostics;
using HongYing;

// Optional local showcase. No recording of the screen or of real mouse movement.
class Preview {
    const int W=864,H=432;
    const int FPS=60;
    static Random rng=new Random(197);
    static int Channel(double v){return (int)Math.Max(0,Math.Min(255,v));}
    static float Wave(double x){return (float)Math.Sin(x);}
    static float Noise(float x,float z) {
        return .23f*Wave(.014*x+z)+.15f*Wave(.032*x+2*z)+.105f*Wave(.071*x+z)+.043f*Wave(.128*x+3*z)
             + .026f*Wave(.274*x+5*z)+.017f*Wave(.52*x+4*z)+.011f*Wave(1.23*x+z);
    }
    static void Ridge(Graphics g, int idx, float baseY,float height,Color c1,Color c2) {
        var path=new List<PointF>();
        for(int i=0;i<=W;i++) {
            float hills=Wave(i*.008+idx*1.5)*.25f+Noise(i,idx*7.2f);
            float h=height*(.4f+.6f*(float)Math.Abs((i-450f)/460));
            float y=baseY-h*(.1f+hills+Math.Abs((i-450f)/460)*.35f);
            path.Add(new PointF(i,y));
        }
        path.Add(new PointF(W,H));path.Add(new PointF(0,H));
        using(LinearGradientBrush b=new LinearGradientBrush(new Point(0,(int)(baseY-height)),new Point(0,H+1),c1,c2))g.FillPolygon(b,path.ToArray());
    }
    static void Cloud(Graphics g,float x,float y,float w,float height,float alpha) {
        using(Pen pen=new Pen(Color.FromArgb((int)alpha,224,202,157),1.05f)) {
            pen.StartCap=pen.EndCap=LineCap.Round;
            g.DrawLine(pen,x,y,x+w*.8f,y);
            g.DrawArc(pen,x+w*.8f-height/2,y-height,height,height,270,180);
            g.DrawLine(pen,x+w*.8f,y-height,x+w*.62f,y-height);
            g.DrawArc(pen,x+w*.62f-height/2,y-height*2,height,height,90,180);
            g.DrawLine(pen,x+w*.62f,y-height*2,x+w,y-height*2);
            g.DrawLine(pen,x+w*.25f,y+4,x+w*.46f,y+4);
        }
    }
    static Bitmap Landscape() {
        Bitmap b=new Bitmap(W,H,PixelFormat.Format32bppPArgb);
        const float moonX=688,moonY=106,r=62;
        for(int y=0;y<H;y++)for(int x=0;x<W;x++) {
            double dx=x-moonX,dy=y-moonY,dist=Math.Sqrt(dx*dx+dy*dy);
            double v=(double)y/H;
            double glow=Math.Exp(-dist*dist/58000)+.19*Math.Exp(-dist*dist/8200);
            double mist=.77*Math.Exp(-Math.Pow((y-328)/80.0,2))*(.62+.21*Math.Sin(x*.006)+.1*Wave(.056*x+.015*y));
            double shade=.65+.35*x/W;
            double a=rng.NextDouble()*2.4-1.2;
            b.SetPixel(x,y,Color.FromArgb(255,Channel(10+11*v+38*glow+mist*48*shade+a),Channel(20+23*v+54*glow+mist*85*shade+a),Channel(32+24*v+57*glow+mist*89*shade+a)));
        }
        using(Graphics g=Graphics.FromImage(b)) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(LinearGradientBrush moon=new LinearGradientBrush(new PointF(0,moonY-r),new PointF(0,moonY+r+1),Color.FromArgb(245,230,189),Color.FromArgb(153,214,201,172)))
                g.FillEllipse(moon,moonX-r,moonY-r,r*2,r*2);
            using(Pen ring=new Pen(Color.FromArgb(85,255,228,164),.8f))g.DrawEllipse(ring,moonX-r-6,moonY-r-6,r*2+12,r*2+12);
            for(int i=0;i<74;i++) {
                float x=120+rng.Next(720),y=12+rng.Next(274);
                float rad=.33f+(float)rng.NextDouble()*1.15f;
                using(Brush dot=new SolidBrush(Color.FromArgb(rng.Next(50,155),245,221,173)))g.FillEllipse(dot,x,y,rad,rad);
            }
            Cloud(g,717,89,125,5,135);Cloud(g,544,155,121,5,110);Cloud(g,172,286,93,5,56);
            Ridge(g,1,328,135,Color.FromArgb(60,87,102),Color.FromArgb(96,120,129));
            Ridge(g,2,351,123,Color.FromArgb(29,53,70),Color.FromArgb(83,111,125));
            Ridge(g,3,377,141,Color.FromArgb(13,31,48),Color.FromArgb(56,83,95));
            Ridge(g,4,410,127,Color.FromArgb(13,26,39),Color.FromArgb(26,45,58));
            Ridge(g,5,447,149,Color.FromArgb(7,17,29),Color.FromArgb(11,22,34));
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            using(Font title=new Font("KaiTi",49,FontStyle.Regular,GraphicsUnit.Pixel))
            using(Brush brush=new SolidBrush(Color.FromArgb(248,230,194)))
            using(StringFormat center=new StringFormat()) {
                center.Alignment=StringAlignment.Center;center.LineAlignment=StringAlignment.Center;
                for(int i=0;i<3;i++)g.DrawString("红缨枪"[i].ToString(),title,brush,new RectangleF(32,48+51*i,62,60),center);
                using(Pen pen=new Pen(Color.FromArgb(151,202,174,117),.9f)) {
                    g.DrawLine(pen,104,59,104,196);
                    g.DrawPolygon(pen,new PointF[]{new PointF(104,200),new PointF(107,204),new PointF(104,208),new PointF(101,204)});
                }
                using(Brush seal=new SolidBrush(Color.FromArgb(197,49,39))) g.FillRectangle(seal,52,222,22,39);
                using(Font mark=new Font("SimSun",15,FontStyle.Bold,GraphicsUnit.Pixel)){
                    g.DrawString("长",mark,brush,new RectangleF(51,225,24,17),center);
                    g.DrawString("兵",mark,brush,new RectangleF(51,241,24,17),center);
                }
            }
        }
        return b;
    }
    // Slow glide, quick cast, abrupt stop, reversal, and a climbing turn.
    // Holds leave enough time to see the tassel overshoot and settle.
    static PointF Motion(double t) {
        if(t<.32)return new PointF(168,147);
        if(t<1.38) {
            float u=(float)((t-.32)/1.06);
            return new PointF(168+150*u*u,147+44*Wave(Math.PI*u*.76));
        }
        if(t<1.84) {
            float u=(float)((t-1.38)/.46);
            return new PointF(318+329*(.38f*u+.62f*u*u),177.12f-96*u-40*Wave(u*2.65));
        }
        if(t<3.0)return new PointF(647,62.24f);
        if(t<3.75) {
            float u=(float)((t-3)/.75);
            float q=1-(float)Math.Cos(u*1.570796);
            return new PointF(647-441*q,62.24f+105*q+92*Wave(q*Math.PI));
        }
        if(t<4.91)return new PointF(206,167.24f);
        if(t<6.05) {
            float u=(float)((t-4.91)/1.14);
            float q=.5f-.5f*(float)Math.Cos(u*Math.PI);
            return new PointF(206+439*q,167.24f+55*q-104*Wave(Math.PI*q));
        }
        if(t<6.95) {
            float u=(float)((t-6.05)/.90);
            float q=1-(float)Math.Cos(u*1.570796);
            return new PointF(645-477*q,222.24f-75.24f*q-66*Wave(Math.PI*q));
        }
        return new PointF(168,147);
    }


    static void Main(string[] args) {
        if(args.Length<1)return;
        bool check=args[0]=="still";
        Process ff=null;
        if(!check) {
            ProcessStartInfo inf=new ProcessStartInfo(args[0],"-v error -y -f rawvideo -pix_fmt bgra -s "+W+"x"+H+" -r "+FPS+@" -i pipe:0 -an -threads 4 -c:v libx264 -preset veryfast -crf 14 -pix_fmt yuv420p -movflags +faststart ""预览\红缨枪演示.mp4""");
            inf.RedirectStandardInput=true;inf.UseShellExecute=false;inf.CreateNoWindow=true;ff=Process.Start(inf);
        }
        const int n=112;
        using(Bitmap point=Spear.Contact(n))
        using(Bitmap background=Landscape())
        using(Bitmap spear=Spear.Render(n,false,true))
        using(Bitmap gold=Spear.Render(n,true,true))
        using(Bitmap buffer=new Bitmap(1024,1024,PixelFormat.Format32bppPArgb))
        using(Bitmap frame=new Bitmap(W,H,PixelFormat.Format32bppPArgb))
        using(Graphics g=Graphics.FromImage(frame)) {
            byte[] bytes=new byte[W*H*4];
            Tassel ribbon=new Tassel(n,1); Strike hit=new Strike();
            
            for(int i=0;i<(check?492:587)*2;i++) {
                double t=(i%984)/120.0;
                PointF p=Motion(t);
                int tick=i%984;
                if(tick==0)hit.Clear();
                bool press=tick==274 || tick==503 || tick==527 || tick==888;
                float offset=hit.Update(t,p,n,press,press);
                ribbon.Step(t,p.X,p.Y,offset);
                if(i%2==1 || (!check && i<190))continue;
                int j=(i/2)%492;
                if(check && j!=95 && j!=108 && j!=116 && j!=125 && j!=174 && j!=222 && j!=234 && j!=405)continue;
                g.DrawImageUnscaled(background,0,0);
                if(!ribbon.Bounds.IsEmpty){
                    Rectangle b=ribbon.Bounds;
                    BitmapData q=buffer.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
                    ribbon.Render(q.Scan0,q.Stride);buffer.UnlockBits(q);
                    g.DrawImage(buffer,b,new Rectangle(0,0,b.Width,b.Height),GraphicsUnit.Pixel);
                }
                g.DrawImageUnscaled(t>=1.81 && t<=3.12?gold:spear,(int)Math.Round(p.X+offset)-Spear.Tip(n),(int)Math.Round(p.Y+offset)-Spear.Tip(n));
                if(hit.Active)g.DrawImageUnscaled(point,(int)Math.Round(p.X),(int)Math.Round(p.Y));
                if(check)frame.Save(@"开发验证\show"+j+".png",ImageFormat.Png);
                if(j==95)frame.Save(@"预览\红缨枪.png",ImageFormat.Png);
                if(!check) {
                    BitmapData q=frame.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
                    Marshal.Copy(q.Scan0,bytes,0,bytes.Length);frame.UnlockBits(q);
                    ff.StandardInput.BaseStream.Write(bytes,0,bytes.Length);
                }
            }
        }
        if(ff!=null){ff.StandardInput.Close();ff.WaitForExit();Environment.ExitCode=ff.ExitCode;ff.Dispose();}
    }
}





