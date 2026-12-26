using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using HongYing;
class Export {
    static void Main() {
        Directory.CreateDirectory("指针");Directory.CreateDirectory("预览");
        int[] sizes={24,32,40,48,56,64,72,80,96,128,192,256};
        Spear.Export(@"指针\红缨枪_银刃.cur",sizes,false,false);
        Spear.Export(@"指针\红缨枪_金刃.cur",sizes,true,false);
        Spear.ExportFrames(@"指针\青铜指虎.cur",sizes,false,Companion.Knuckle,n=>Point.Empty);
        foreach(int role in new int[]{Win.Text,Win.Wait,Win.Starting}) {
            string name=role==Win.Text?"合扇_文本选择":role==Win.Wait?"枪盾_忙碌":"枪盾_后台加载";
            Spear.ExportFrames(@"指针\"+name+".cur",sizes,false,n=>Companion.Render(n,role,false),n=>Companion.Tip(n,role));
        }
        Spear.Export(@"源码\HongYing.ico",new int[]{16,24,32,40,48,64,96,128,256},false,true);
        using(Bitmap hero=Spear.Render(512,false))hero.Save(@"预览\银刃.png",ImageFormat.Png);
        using(Bitmap hero=Spear.Render(512,true))hero.Save(@"预览\金刃.png",ImageFormat.Png);
    }
}
