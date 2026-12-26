using System;
using System.Drawing;
using System.Drawing.Imaging;
using HongYing;
partial class Checks {
    static void CheckBronze(){
        foreach(bool legacy in new[]{false,true}){
            var settings=new Settings{Link=legacy};
            Verify(settings.BronzeHand&&!settings.GoldLink,"the bronze hand supersedes the old gold setting");
        }
        Point hot=new Point(-81,355);
        foreach(int n in Settings.Sizes)using(Bitmap icon=Companion.Knuckle(n))
        using(Bitmap idle=Spear.Render(n,false,true)){
            int s=Spear.Span(n);
            Verify(icon.GetPixel(0,0).A==255 && Companion.Tip(n,Win.Hand)==Point.Empty,"hand hot spot");
            foreach(Point p in new[]{new Point(94,105),new Point(203,127),new Point(307,162),new Point(406,211),new Point(212,256)})
                Verify(icon.GetPixel(p.X*s/498,p.Y*s/498).A==0,"open knuckle silhouette");
            byte[] raw=Spear.Pixels(idle,PixelFormat.Format32bppPArgb);
            var strike=new SpearAction(n);
            strike.Step(0,hot,true,true,false,false);
            strike.Step(.052,hot,false,false,false,false);
            Verify(strike.Frame(raw,hot)==raw && strike.At.X<hot.X && strike.At==strike.Drops.Last,"left click uses the original spear and ember origin");
            strike.Step(.197,hot,false,false,false,false);
            Verify(!strike.Active,"standard spear recovery time");
        }
        Console.WriteLine("Bronze hover, separate ordinary spear jab, contact and recovery across 9 sizes PASS");
    }
    static void CheckHandSlot(){
        long original=CursorSlot.Fingerprint(Win.Load(Win.Hand));
        long normal=CursorSlot.Fingerprint(Win.Load(Win.Normal));
        var settings=new Settings{Link=false};
        using(CursorSlot hand=new CursorSlot(Win.Hand)){
            foreach(int n in Settings.Sizes){
                hand.SetLink(n,settings);
                var h=Win.Load(Win.Hand);
                Point tip;
                Verify(Win.Measure(h,out tip)==new Size(n,n)&&tip==Point.Empty,"native hand anchor");
                Verify(CursorSlot.IsBronzeHand(h,n)&&CursorSlot.IsSpear(Win.Hand),"hand matches bronze and crash recovery");
                Verify(hand.BeginStrike(n)==null,"hand gets no spear or punch overlay");
                Verify(CursorSlot.Fingerprint(Win.Load(Win.Normal))==normal,"hand did not change arrow");
            }
            settings.BronzeHand=false;settings.Link=true;hand.SetLink(56,settings);
            Verify(settings.GoldLink&&!CursorSlot.IsBronzeHand(Win.Load(Win.Hand),56)&&hand.BeginStrike(56)!=null,"optional gold link");
            hand.EndStrike();settings.Link=false;hand.SetLink(56,settings);
            Verify(CursorSlot.Fingerprint(Win.Load(Win.Hand))==original,"restore system hand");
            settings.BronzeHand=true;hand.SetLink(56,settings);
        }
        Verify(CursorSlot.Fingerprint(Win.Load(Win.Hand))==original,"restore on exit");
        Console.WriteLine("Native hand / 32649: bronze colour/silhouette, 9 hot spots, no strike, gold, restore PASS");
    }
}
