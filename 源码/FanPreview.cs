using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using HongYing;

class FanPreview{
    const int W=840,H=344;
    static double Smooth(double x){x=Math.Min(1,Math.Max(0,x));return x*x*(3-2*x);}
    static int Shift(double t,double start,double length,int dist){return (int)Math.Round(dist*Smooth((t-start)/length));}
    public static void Draw(Graphics g,Bitmap layer,FanMotion fan,Bitmap body,Point aim){
        Rectangle r=fan.Cord.Bounds;r=Rectangle.Union(r,new Rectangle(fan.Origin(aim),new Size(fan.Canvas,fan.Canvas)));
        BitmapData d=layer.LockBits(new Rectangle(0,0,r.Width,r.Height),ImageLockMode.WriteOnly,layer.PixelFormat);
        unsafe {for(int y=0;y<r.Height;y++)for(int x=0;x<r.Width;x++)((int*)((byte*)d.Scan0+y*d.Stride))[x]=0;}
        int offset=(fan.Cord.Bounds.Y-r.Y)*d.Stride+(fan.Cord.Bounds.X-r.X)*4;
        fan.Cord.Render(IntPtr.Add(d.Scan0,offset),d.Stride);
        Strike.Blit(d.Scan0,d.Stride,r,fan.Origin(aim),fan.Frame,fan.Canvas);
        layer.UnlockBits(d);
        g.DrawImage(layer,r,new Rectangle(Point.Empty,r.Size),GraphicsUnit.Pixel);
        g.DrawImageUnscaled(body,aim.X-body.Width/2,aim.Y-body.Width/2);
    }

    static Bitmap Back(){
        Bitmap image=new Bitmap(W,H,PixelFormat.Format32bppPArgb);
        using(Graphics g=Graphics.FromImage(image))
        using(LinearGradientBrush brush=new LinearGradientBrush(new Point(0,0),new Point(0,250),Color.FromArgb(17,23,30),Color.FromArgb(27,39,46)))
        using(var ivory=new SolidBrush(Color.FromArgb(242,237,224)))
        using(var title=new SolidBrush(Color.FromArgb(239,213,163)))
        using(var dim=new SolidBrush(Color.FromArgb(155,172,181)))
        using(var sep=new Pen(Color.FromArgb(55,209,190,155)))
        using(var mark=new SolidBrush(Color.FromArgb(134,56,34)))
        using(var rule=new Pen(Color.FromArgb(85,142,108,67)))
        using(var heading=new Font("Microsoft YaHei UI",17,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var sub=new Font("Microsoft YaHei UI",13,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var c=new StringFormat()){
            c.Alignment=c.LineAlignment=StringAlignment.Center;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.FillRectangle(brush,0,0,W,H);
            g.FillRectangle(ivory,0,250,W,H-250);
            string[] names={"红穗随动","左键开合","四倍慢放"};
            for(int i=0;i<3;i++){
                int x=i*280+140;
                g.DrawString(names[i],heading,title,new PointF(x,29),c);
                if(i>0)g.DrawLine(sep,x-140,22,x-140,228);
            }
            g.DrawString("拖动选字",heading,mark,new PointF(104,286),c);
            g.DrawString("默认尺寸",sub,mark,new PointF(104,311),c);
            g.DrawLine(rule,204,271,204,323);
            g.DrawLine(rule,260,323,780,323);
        }
        return image;
    }
    static void Main(string[] args){
        string options="-v error -y -f rawvideo -pix_fmt bgra -s "+W+"x"+H+" -r 60 -i pipe:0 ";
        var command=new ProcessStartInfo(args[0],options+
            "-map 0:v:0 -an -c:v libx264 -threads 3 -crf 13 -pix_fmt yuv420p -movflags +faststart \"预览\\折扇开合.mp4\" "+
            "-filter_complex \"[0:v]fps=30,split[a][b];[a]palettegen=stats_mode=full:max_colors=255[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle[gif]\" -map \"[gif]\" -loop 0 \"预览\\折扇开合.gif\"");
        command.CreateNoWindow=true;command.UseShellExecute=false;command.RedirectStandardInput=true;
        using(var encoder=Process.Start(command))
        using(var bg=Back())
        using(var body=Companion.Render(168,Win.Text,true))
        using(var small=Companion.Render(56,Win.Text,true))
        using(var layer=new Bitmap(400,400,PixelFormat.Format32bppPArgb))
        using(var frame=new Bitmap(W,H,PixelFormat.Format32bppPArgb))
        using(var g=Graphics.FromImage(frame))
        using(var type=new Font("Microsoft YaHei UI",20,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var ink=new SolidBrush(Color.FromArgb(58,53,45)))
        using(var selection=new SolidBrush(Color.FromArgb(196,216,222)))
        using(var center=new StringFormat()){
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            center.Alignment=center.LineAlignment=StringAlignment.Center;
            byte[] pixels=new byte[W*H*4];
            string message="清风入袖，推窗望月，一扇开合见山河。";
            var moving=new FanMotion(168);var fast=new FanMotion(168);
            var slow=new FanMotion(168);var select=new FanMotion(56);
            Point second=new Point(420,121),third=new Point(700,121);
            for(int tick=0;tick<480;tick++){
                double t=tick/120.0;
                Point first=new Point(140+Shift(t,.18,.26,82)-Shift(t,.57,.38,164)+Shift(t,1.43,.30,146)-Shift(t,1.79,.31,117)+Shift(t,2.32,.21,130)-Shift(t,2.81,.39,77),
                    122-Shift(t,.25,.31,11)+Shift(t,.71,.23,24)-Shift(t,1.35,.42,21)+Shift(t,2.44,.36,12)-Shift(t,2.9,.28,4));
                moving.Step(t,first,false,false);
                fast.Step(t,second,tick==48||tick==166||tick==200||tick==313||tick==387,false);
                slow.Step(t/4,third,tick==34 || tick==264,false);
                int left=306,cell=24,begin=10;
                int dx=Shift(t,.635,.975,7*cell)-Shift(t,2.50,.78,7*cell);
                Point fourth=new Point(left+begin*cell+dx,296);
                select.Step(t,fourth,tick==72,t>=.6 && t<3.36);
                if(tick%2!=0)continue;
                g.DrawImageUnscaled(bg,0,0);
                int span=(int)Math.Round(dx/(double)cell);
                if(span>0)g.FillRectangle(selection,left+begin*cell,280,span*cell,32);
                for(int j=0;j<message.Length;j++)g.DrawString(message.Substring(j,1),type,ink,new PointF(left+cell*j+cell/2,296),center);
                Draw(g,layer,moving,body,first);Draw(g,layer,fast,body,second);Draw(g,layer,slow,body,third);Draw(g,layer,select,small,fourth);
                if(tick==176)frame.Save(@"预览\折扇开合.png",ImageFormat.Png);
                if(tick==104 || tick==176 || tick==316)frame.Save(@"开发验证\开合"+tick+".png",ImageFormat.Png);
                var data=frame.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,frame.PixelFormat);
                try{Marshal.Copy(data.Scan0,pixels,0,pixels.Length);}finally{frame.UnlockBits(data);}
                encoder.StandardInput.BaseStream.Write(pixels,0,pixels.Length);
            }
            encoder.StandardInput.Close();encoder.WaitForExit();
            if(encoder.ExitCode!=0)throw new InvalidOperationException("折扇预览导出失败");
        }
    }
}
