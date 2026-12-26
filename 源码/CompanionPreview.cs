using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using HongYing;

class CompanionPreview {
    const int W=800,H=326,edge=109;
    static int Center(int j){return 224+230*j;}
    static readonly int[] roles={Win.Starting,Win.Wait,Win.Text};
    static Bitmap Back(){
        Bitmap result=new Bitmap(W,H,PixelFormat.Format32bppPArgb);
        using(Graphics g=Graphics.FromImage(result))
        using(LinearGradientBrush field=new LinearGradientBrush(new Point(0,0),new Point(0,236),Color.FromArgb(17,23,30),Color.FromArgb(27,39,46)))
        using(var ivory=new SolidBrush(Color.FromArgb(242,237,224)))
        using(var title=new SolidBrush(Color.FromArgb(239,213,163)))
        using(var dim=new SolidBrush(Color.FromArgb(166,180,185)))
        using(var dark=new SolidBrush(Color.FromArgb(82,65,51)))
        using(var seal=new SolidBrush(Color.FromArgb(167,49,32)))
        using(var rule=new Pen(Color.FromArgb(52,208,188,158)))
        using(var baseRule=new Pen(Color.FromArgb(52,122,88,50)))
        using(var name=new Font("Microsoft YaHei UI",18,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var size=new Font("Georgia",23,FontStyle.Italic,GraphicsUnit.Pixel))
        using(var caption=new Font("Microsoft YaHei UI",14,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var format=new StringFormat()){
            g.FillRectangle(field,0,0,W,H);
            g.FillRectangle(ivory,0,236,W,H-236);
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            format.Alignment=format.LineAlignment=StringAlignment.Center;
            g.DrawString("3×",size,title,new PointF(54,110),format);
            g.DrawString("放大细节",caption,dim,new PointF(54,142),format);
            g.DrawString("1×",size,seal,new PointF(54,267),format);
            g.DrawString("默认尺寸",caption,dark,new PointF(54,296),format);
            string[] names={"后台加载","忙碌等待","文本选择"};
            for(int j=0;j<3;j++){
                int cx=Center(j);
                g.DrawString(names[j],name,title,new PointF(cx,32),format);
                g.DrawLine(rule,edge+230*j,22,edge+230*j,214);
                g.DrawLine(baseRule,edge+230*j,252,edge+230*j,310);
            }
        }
        return result;
    }
    static void Main(string[] args){
        var pipe=new ProcessStartInfo(args[0],"-v error -y -f rawvideo -pix_fmt bgra -s "+W+"x"+H+
            " -r 30 -i pipe:0 -filter_complex \"[0:v]split[a][b];[a]palettegen=stats_mode=full:max_colors=255[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle\" -loop 0 \"预览\\枪盾与合扇.gif\"");
        pipe.UseShellExecute=false;pipe.CreateNoWindow=true;pipe.RedirectStandardInput=true;
        using(var encoder=Process.Start(pipe))
        using(var back=Back())
        using(var frame=new Bitmap(W,H,PixelFormat.Format32bppPArgb))
        using(var g=Graphics.FromImage(frame)){
            Bitmap[,] cursors=new Bitmap[2,3];
            for(int row=0;row<2;row++)for(int j=0;j<3;j++)cursors[row,j]=Companion.Render(row==0?168:56,roles[j],false);
            var bytes=new byte[W*H*4];
            for(int f=0;f<120;f++){
                g.DrawImageUnscaled(back,0,0);
                for(int row=0;row<2;row++)for(int j=0;j<3;j++){
                    int n=row==0?168:56;
                    int x=Center(j)-(j==2?n/2:(int)Math.Round(n*.467)),y=(row==0?135:281)-(j==2?n/2:Spear.Span(n)/2);
                    if(j!=2){
                        int phase=(int)(f*Companion.Steps/(j==0?30.0:24.0))%Companion.Steps;
                        using(var arc=Companion.Glint(n,roles[j],phase))g.DrawImageUnscaled(arc,x,y);
                    }
                    g.DrawImageUnscaled(cursors[row,j],x,y);
                }
                if(f==4)frame.Save(@"预览\枪盾与合扇.png",ImageFormat.Png);
                var data=frame.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,frame.PixelFormat);
                try{Marshal.Copy(data.Scan0,bytes,0,bytes.Length);}finally{frame.UnlockBits(data);}
                encoder.StandardInput.BaseStream.Write(bytes,0,bytes.Length);
            }
            foreach(Bitmap b in cursors)b.Dispose();
            encoder.StandardInput.Close();encoder.WaitForExit();
            if(encoder.ExitCode!=0)throw new InvalidOperationException("GIF 写入失败");
        }
    }
}
