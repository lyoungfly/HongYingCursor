using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using HongYing;

// The preview uses the desktop motion, particle pool, silk and blade renderer.
// All button edges here are synthetic time samples, never system input.
class StrikePreview {
    const int W=888,H=378;
    sealed class Panel:IDisposable {
        public readonly SpearAction action;
        readonly Tassel hair;
        readonly Point tip;
        readonly Bitmap image,contact;
        readonly byte[] metal;
        public Panel(int x,int y,int size,bool link=false){
            tip=new Point(x,y);action=new SpearAction(size);hair=new Tassel(size,1);
            image=Spear.Render(size,link,true);metal=Spear.Pixels(image,PixelFormat.Format32bppPArgb);
            contact=Spear.Contact(size);
        }
        public void Step(double t,bool left,bool right){
            action.Step(t,tip,left,left,right,right);
            hair.StepPose(t,tip.X,tip.Y,action.KnotShift.X,action.KnotShift.Y);
        }
        public unsafe void Draw(Graphics g,Bitmap layer){
            byte[] weapon=action.Frame(metal,tip);
            Rectangle r=hair.Bounds;
            if(weapon!=null)r=Rectangle.Union(r,new Rectangle(action.At,new Size(action.Canvas,action.Canvas)));
            if(action.Drops.Count>0)r=Rectangle.Union(r,action.Drops.Bounds);
            BitmapData d=layer.LockBits(new Rectangle(0,0,r.Width,r.Height),ImageLockMode.WriteOnly,layer.PixelFormat);
            try{
                for(int y=0;y<r.Height;y++)for(int x=0;x<r.Width;x++)((int*)((byte*)d.Scan0+y*d.Stride))[x]=0;
                int ofs=(hair.Bounds.Y-r.Y)*d.Stride+4*(hair.Bounds.X-r.X);
                hair.Render(IntPtr.Add(d.Scan0,ofs),d.Stride);
                action.Drops.Draw(d.Scan0,d.Stride,r);
                if(weapon!=null)Strike.Blit(d.Scan0,d.Stride,r,action.At,weapon,action.Canvas);
            }finally{layer.UnlockBits(d);}
            g.DrawImage(layer,r,new Rectangle(Point.Empty,r.Size),GraphicsUnit.Pixel);
            g.DrawImageUnscaled(action.Active?contact:image,tip);
        }
        public void Dispose(){image.Dispose();contact.Dispose();}
    }
    static Bitmap Back(bool combo) {
        Bitmap b=new Bitmap(W,H,PixelFormat.Format32bppPArgb);
        using(Graphics g=Graphics.FromImage(b))
        using(var fill=new LinearGradientBrush(new Point(0,0),new Point(0,270),Color.FromArgb(16,22,30),Color.FromArgb(28,40,48)))
        using(var ivory=new SolidBrush(Color.FromArgb(242,237,224)))
        using(var sep=new Pen(Color.FromArgb(49,217,193,148)))
        using(var title=new Font("Microsoft YaHei UI",18,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var sub=new Font("Microsoft YaHei UI",13,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var label=new SolidBrush(Color.FromArgb(238,209,158)))
        using(var soft=new SolidBrush(Color.FromArgb(156,176,186)))
        using(var ink=new SolidBrush(Color.FromArgb(97,64,42)))
        using(var c=new StringFormat()){
            g.FillRectangle(fill,0,0,W,270);g.FillRectangle(ivory,0,270,W,H-270);
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            c.Alignment=c.LineAlignment=StringAlignment.Center;
            string[] labels=combo?new[]{"左键  ·  突刺","右键一击  ·  挑","右键二击  ·  刺","右键三击  ·  拨"}:new[]{"左键突刺  ·  实速","左键突刺  ·  四倍慢放"};
            for(int i=0;i<labels.Length;i++){
                int width=W/labels.Length,x=width*i+width/2;
                if(i>0)g.DrawLine(sep,width*i,24,width*i,246);
                g.DrawString(labels[i],title,label,new PointF(x,35),c);
                g.DrawString(combo?"三倍慢放":i==0?"单击与连点":"枪尖留下朱红光点",sub,soft,new PointF(x,242),c);
            }
            g.DrawString("默认尺寸  ·  实速",title,ink,new PointF(130,307),c);
            g.DrawString(combo?"左键一次，再连按三次右键":"连续点击，逐次回弹",sub,ink,new PointF(130,338),c);
            g.DrawString(combo?"突刺":"银刃",sub,ink,new PointF(311,324),c);
            g.DrawString(combo?"挑    刺    拨":"金刃",sub,ink,new PointF(593,324),c);
        }
        return b;
    }
    static void Export(string ff,bool combo){
        string name=combo?"枪法与朱红光点":"左键突刺";
        string args="-v error -y -f rawvideo -pix_fmt bgra -s "+W+"x"+H+" -r 60 -i pipe:0 "+
            "-map 0:v:0 -an -c:v libx264 -threads 3 -crf 13 -pix_fmt yuv420p -movflags +faststart \"预览\\"+name+".mp4\" "+
            "-filter_complex \"[0:v]fps=30,split[a][b];[a]palettegen=stats_mode=full:max_colors=255[p];[b][p]paletteuse=dither=bayer:bayer_scale=5:diff_mode=rectangle[gif]\" -map \"[gif]\" -loop 0 \"预览\\"+name+".gif\"";
        var command=new ProcessStartInfo(ff,args);
        command.CreateNoWindow=true;command.UseShellExecute=false;command.RedirectStandardInput=true;
        Panel[] panels=combo?new[]{new Panel(78,112,112),new Panel(300,112,112),new Panel(522,112,112),new Panel(744,112,112)}:
            new[]{new Panel(182,112,112),new Panel(626,112,112)};
        using(var enc=Process.Start(command))
        using(var bg=Back(combo))
        using(var layer=new Bitmap(540,540,PixelFormat.Format32bppPArgb))
        using(var frame=new Bitmap(W,H,PixelFormat.Format32bppPArgb))
        using(var g=Graphics.FromImage(frame))
        using(var left=new Panel(381,302,56))
        using(var right=new Panel(690,302,56,!combo)){
            var bytes=new byte[W*H*4];

            for(int tick=0;tick<480;tick++){
                double t=tick/120.0;
                if(combo){
                    // Replay one fixed phase of the chain in each column.
                    int loop=tick%240;
                    for(int j=0;j<4;j++){
                        double local=2+loop/360.0;
                        if(loop==0){
                            panels[j].action.Clear();
                            for(int q=j-1;q>0;q--)panels[j].action.Step(2.0-.59*q,Point.Empty,false,false,true,false);
                        }
                        panels[j].Step(local,loop==76 && j==0,loop==76 && j>0);
                    }
                }else{
                    panels[0].Step(t,tick==51||tick==204||tick==229||tick==258||tick==370,false);
                    panels[1].Step(t/4,tick==51,false);
                }
                left.Step(t,combo?(tick==57||tick==291):(tick==51||tick==204||tick==229||tick==258||tick==370),false);
                right.Step(t,!combo && (tick==111||tick==228||tick==248||tick==279||tick==395),combo && (tick==121||tick==183||tick==245||tick==360||tick==405||tick==451));
                if(tick%2!=0)continue;
                g.DrawImageUnscaled(bg,0,0);
                foreach(Panel p in panels)p.Draw(g,layer);
                left.Draw(g,layer);right.Draw(g,layer);
                if(combo && tick==118)frame.Save(@"预览\枪法与朱红光点.png",ImageFormat.Png);
                if(combo && (tick==82||tick==94||tick==114||tick==124||tick==142||tick==190||tick==314||tick==352||tick==420))
                    frame.Save(@"开发验证\招式"+tick+".png",ImageFormat.Png);
                BitmapData data=frame.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,frame.PixelFormat);
                try{Marshal.Copy(data.Scan0,bytes,0,bytes.Length);}finally{frame.UnlockBits(data);}
                enc.StandardInput.BaseStream.Write(bytes,0,bytes.Length);
            }
            enc.StandardInput.Close();enc.WaitForExit();
            if(enc.ExitCode!=0)throw new InvalidOperationException("演示导出失败");
            foreach(Panel p in panels)p.Dispose();
        }
    }
    static void Main(string[] args){Export(args[0],true);if(args.Length==1)Export(args[0],false);}
}
