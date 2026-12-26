using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using HongYing;

partial class Checks {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr LoadImage(IntPtr mod,string f,uint type,int w,int h,int flags);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr p,int kind);
    static float Fling(float vx,float vy, int fps, double hold, int level) {
        Tassel a=new Tassel(56,level);
        int end=fps+(int)Math.Round(hold*fps);
        for(int i=0;i<=end;i++) {
            float x=vx*Math.Min(i-fps,0)/fps,y=vy*Math.Min(i-fps,0)/fps;
            a.Step(i/(double)fps,x,y);
            if(level<0)Verify(!a.Trailing,"disabled trail emitted");
            if(i<fps)continue;
            Verify(Math.Abs(a.Root.X-Spear.Knot(56).X)<.001 && Math.Abs(a.Root.Y-Spear.Knot(56).Y)<.001,"root drift");
            double sum=0;
            for(int j=0;j<16;j++){
                PointF b=a.Joint(j),c=a.Joint(j+1);
                sum+=Math.Sqrt((c.X-b.X)*(c.X-b.X)+(c.Y-b.Y)*(c.Y-b.Y));
            }
            Verify(Math.Abs(sum-a.Length)<.001,"joint length");
        }
        if(hold>1.12)Verify(!a.Trailing && !a.Moving && !a.Step((end+1.0)/fps,0,0),"idle layer did not settle");
        return vy==0?a.End.X-a.Root.X:a.End.Y-a.Root.Y;
    }
    static void Dynamics() {
        foreach(int fps in new int[]{60,120,180}) {
            float rest=Fling(0,0,fps,0,-1),slow=Fling(160,0,fps,0,1),right=Fling(1200,0,fps,0,1),
                left=Fling(-1200,0,fps,0,-1),swing=Fling(1200,0,fps,.20,1),
                back=Fling(1200,0,fps,.36,1),done=Fling(1200,0,fps,1.16,1);
            Console.WriteLine("Hz {0}: rest {1:F2}, slow {2:F2}, fast {3:F2}, reverse {4:F2}, 200ms {5:F2}, 360ms {6:F2}, settled {7:F2}",fps,rest,slow,right,left,swing,back,done);
            Verify(right<slow-6 && slow<rest-3 && left>19,"velocity response");
            Verify(swing>rest+4 && back<rest-1 && Math.Abs(done-rest)<.02,"swing / settle");
            Verify(Fling(0,1350,fps,0,0)<0 && Fling(0,-1350,fps,0,0)>Spear.Span(56)*.48f,"vertical response");
        }
        foreach(int n in Settings.Sizes) {
            using(Bitmap hardware=Spear.Render(n,false,true))using(Bitmap full=Spear.Render(n,false)) {
                Tassel restPose=new Tassel(n,-1);restPose.Step(0,0,0);
                Point sample=Point.Round(restPose.Joint(9));
                Verify(hardware.GetPixel(sample.X,sample.Y).A==0,"static tassel still present");
                Verify(hardware.Size==new Size(n,n) && full.Size==hardware.Size,"canvas changed");
                int span=Spear.Span(n);
                Verify(n!=56 || span==44,"nominal span");
                Verify(hardware.GetPixel(span-2,span-2).A>0,"shaft missing");
                byte[] raw=Spear.Pixels(hardware,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                double area=0;
                for(int p=0;p<raw.Length;p+=4) {
                    int a=raw[p+3];
                    if(raw[p]>a || raw[p+1]>a || raw[p+2]>a) throw new Exception("invalid alpha");
                    if(a>0 && (p/4%n>=span || p/(4*n)>=span))throw new Exception("footprint");
                    area+=a/255.0;
                }
                if(n==56){
                    // The 44 px bounding box is fixed. The old coverage target
                    // applied to the wide shaft, so check the new silhouette by region.
                    Verify(area>260 && area<290,"slender silhouette");
                    double tipMass=0,poleMass=0;
                    for(int y=0;y<span;y++)for(int x=0;x<span;x++){
                        double coverage=raw[4*(y*n+x)+3]/255.0;
                        if(x+y<10)tipMass+=coverage;
                        if(x+y>=50 && x+y<80)poleMass+=coverage;
                    }
                    Console.WriteLine("Default coverage {0:F1}; tip {1:F1}; pole {2:F1}",area,tipMass,poleMass);
                    Verify(tipMass<15 && tipMass>=5,"point taper");
                    Verify(poleMass<110 && poleMass>=65,"pole width");
                }
                for(int k=0;k<span;k++)Verify(hardware.GetPixel(k,k).A>100,"broken core");
                Verify(full.GetPixel(sample.X,sample.Y).A>100,"static export missing tassel");
                Verify(hardware.GetPixel(0,0).A>15,"hotspot invisible");
            }
        }
    }


    static void ClickMotion() {
        ButtonPress key=new ButtonPress();key.Reset(false);
        Verify(key.Sample(.1,true,true),"single");
        Verify(!key.Sample(.11,true,true) && !key.Sample(.35,true,false),"long hold");
        Verify(!key.Sample(.36,false,false) && key.Sample(.38,true,false),"second press");
        Verify(!key.Sample(.39,false,false) && key.Sample(.50,false,true),"short tap");
        foreach(int fps in new int[]{60,120,180}){
            Point origin=new Point(-137,240);Strike action=new Strike();Tassel hair=new Tassel(56,1);
            float min=0,max=0,swing=0,after=0,rest=0;
            for(int i=-5;i<=2*fps;i++){
                double t=i/(double)fps;
                float d=action.Update(t,origin,56,i==0,i>=0 && i<fps);
                hair.Step(t+1,origin.X,origin.Y,d);
                Verify(Math.Abs(hair.Root.X-origin.X-Spear.Knot(56).X-d)<.001,"socket");
                Verify(!hair.Trailing,"stationary click emitted a long trail");
                float x=hair.End.X-hair.Root.X;
                if(i==-1)rest=x;
                if(t>=.2)after=Math.Max(after,Math.Abs(x-rest));
                min=Math.Min(min,d);max=Math.Max(max,d);swing=Math.Max(swing,Math.Abs(x-rest));
                if(t>=.20)Verify(d==0 && !action.Active,"strike ends");
            }
            Verify(min<-Spear.Span(56)*.20f && max>Spear.Span(56)*.037f && action.Count==1 && swing>2 && after>.25f,"impulse");
            Console.WriteLine("Click {0} Hz, forward {1:F1}, rebound {2:F1}, hair swing {3:F1}, residual {4:F2}",fps,-min,max,swing,after);
            action.Clear();
            for(int i=0;i<160;i++){
                float v=action.Update(i*.005,origin,56,i==0 || i==17 || i==45,false);
                Verify(v>=-Spear.Span(56)*.218f && v<=Spear.Span(56)*.043f,"bounded burst");
            }
            Verify(action.Count==4 && !action.Active,"retrigger");
            action.Clear();
            for(int j=0;j<90;j++) {
                Point p=origin;if(j>=8)p.Offset(j,3);
                float v=action.Update(j*.005,p,56,j==0,true);
                if(j>16)Verify(v==0 && !action.Active,"drag clears");
            }
        }
    }
    static void CheckSpearActions(){
        Point aim=new Point(-190,79);
        foreach(int n in Settings.Sizes)using(Bitmap image=Spear.Render(n,false,true)){
            int span=Spear.Span(n);
            byte[] body=Spear.Pixels(image,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            var action=new SpearAction(n);
            var hair=new Tassel(n,1);
            for(int step=0;step<4;step++){
                double now=.58*step;
                for(int i=0;i<=100;i++){
                    double t=now+i/200.0;
                    action.Step(t,aim,step==0 && i==0,false,step>0 && i==0,false);
                    if(i==0)Verify(action.Move==(step==0?-1:step),"combo");
                    PointF shift=action.KnotShift;
                    hair.StepPose(t,aim.X,aim.Y,shift.X,shift.Y);
                    PointF knot=Spear.Knot(n),end=action.Current.Map(knot.X-.5f,knot.Y-.5f);
                    Verify(Math.Abs(hair.Root.X-aim.X-end.X-.5f)<.501 && Math.Abs(hair.Root.Y-aim.Y-end.Y-.5f)<.501 && !hair.Trailing,"silk attachment");
                    if(i==21 && step==1)Verify(action.Current.Angle>.6f && action.Current.Y<-.45f*span,"lift");
                    if(i==16 && step==2)Verify(action.Current.X<-.36f*span && Math.Abs(action.Current.Angle)<.01,"deep thrust");
                    if(i==25 && step==3)Verify(action.Current.Angle<-.82f && action.Current.X<-.41f*span,"lateral");
                    if(i==14 && step==0){
                        int d=(int)Math.Round(Math.Min(22f,span*.216f));
                        Verify(action.Drops.Last==new Point(aim.X-d,aim.Y-d),"impact position");
                    }
                    if(i==64)Verify(!action.Active && action.KnotShift==PointF.Empty,"return to rest");
                    if(action.Active){
                        byte[] f=action.Frame(body,aim);
                        int w=action.Canvas;
                        Verify(f!=null && f.Length==4*w*w,"transformed body");
                        int tx=aim.X+(int)Math.Round(action.Current.X)-action.At.X;
                        int ty=aim.Y+(int)Math.Round(action.Current.Y)-action.At.Y;
                        Verify(tx>=0 && ty>=0 && tx<w && ty<w && f[4*(ty*w+tx)+3]>225,"visible tip");
                        if(w!=n && i%4==0){
                            for(int j=0;j<f.Length;j+=4){
                                int a=f[j+3];if(a==0)continue;
                                int x=j/4%w,y=j/(w*4);
                                if(f[j]>a || f[j+1]>a || f[j+2]>a || x==0 || y==0 || x==w-1 || y==w-1)
                                    throw new Exception("clipped or invalid premultiplication");
                            }
                        }
                    }
                }
            }
            Verify(action.Drops.Total==2 && action.Drops.Count==0,"two distinct impacts");
            action.Step(2.39,aim,false,false,true,true);
            Verify(action.Move==1,"wrap");
            action.Step(2.50,aim,false,false,false,true);
            action.Step(2.51,new Point(aim.X+5,aim.Y),false,false,false,true);
            action.Step(2.56,aim,false,false,false,true);
            Verify(!action.Active,"right drag");
            action.Step(2.63,aim,false,false,true,false);
            Verify(action.Move==1,"reset after drag");
            action.Step(2.75,aim,false,false,true,false);
            Verify(action.Move==2,"quick repeat");
            action.Step(3.84,aim,false,false,true,false);
            Verify(action.Move==1,"timeout");
            action.Step(3.93,aim,true,true,false,false);
            action.Step(4.0,aim,false,false,false,false);
            Point impact=action.Drops.Last;
            action.Step(4.09,new Point(aim.X+75,aim.Y-13),false,false,false,false);
            Verify(action.Drops.Count==1 && action.Drops.Last==impact && action.Drops.Bounds.Contains(impact),"fixed world mark");
            action.Step(4.56,aim,false,false,false,false);
            Verify(action.Drops.Count==0 && action.Drops.Bounds.IsEmpty,"fade");
            action.Step(4.60,aim,true,true,false,false);
            action.Step(4.61,new Point(aim.X+6,aim.Y),false,true,false,false);
            action.Step(4.71,aim,false,false,false,false);
            Verify(!action.Active && action.Drops.Count==0,"no particle on drag");
            action.Step(4.80,aim,false,false,true,true);
            AssertRapid(n,aim,body);
        }
        var disabled=new SpearAction(56,false);
        disabled.Step(0,aim,true,true,false,false);
        disabled.Step(.09,aim,false,false,false,false);
        Verify(disabled.Active && disabled.Drops.Total==0,"spark toggle");
        Console.WriteLine("Left burst and right lift/lunge/parry across all sizes: arc, attachment, wrap, re-trigger, decay, drag and hotspot PASS");
    }
    static void AssertRapid(int n,Point aim,byte[] body){
        var a=new SpearAction(n);
        for(int i=0;i<255;i++){
            a.Step(i*.005,aim,i%32==0,false,i%19==5,false);
            a.Frame(body,aim);
            Verify(a.Drops.Count<=6,"bounded burst pool");
        }
        a.Clear();
        Verify(!a.Active && a.Drops.Count==0 && a.KnotShift==PointF.Empty,"pause");
    }
    static void ClickSurface() {
        using(CursorSlot arrow=new CursorSlot(Win.Normal))
        using(Overlay overlay=new Overlay()){
            overlay.Listen(true);
            var f=typeof(Overlay).GetField("registered",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            Verify((bool)f.GetValue(overlay),"passive raw mouse subscription");
            foreach(int n in Settings.Sizes){
                arrow.Set(n);
                byte[] sprite=arrow.BeginStrike(n);
                Verify(sprite!=null && sprite.Length==4*n*n,"body cache");
                Point tip;
                Verify(Win.Measure(Win.Load(Win.Normal),out tip)==new Size(n,n) && tip==Point.Empty,"strike hotspot");
                Verify(CursorSlot.IsSpear(Win.Normal),"marker recovery at "+n);
                arrow.EndStrike();
                Verify(arrow.Owned && Win.Measure(Win.Load(Win.Normal),out tip)==new Size(n,n) && tip==Point.Empty,"idle hotspot");
            }
            arrow.Set(56);
            Point target=new Point(Screen.PrimaryScreen.Bounds.Right-102,Screen.PrimaryScreen.Bounds.Bottom-89);
            IntPtr beneath=Win.WindowFromPoint(target);
            byte[] body=arrow.BeginStrike(56);
            Tassel hair=new Tassel(56,-1);hair.Step(0,target.X,target.Y);
            int reach=(int)Math.Round(Spear.Span(56)*.216);hair.Step(.052,target.X,target.Y,-reach);
            overlay.Draw(hair,null,body,new Point(target.X-reach,target.Y-reach),56);
            Verify(overlay.Shown && Win.WindowFromPoint(target)==beneath && beneath!=overlay.Handle,"click-through at thrust apex");
            overlay.Hide();arrow.EndStrike();
            var combo=new SpearAction(56);
            var front=GetForegroundWindow();
            for(int k=0;k<=3;k++){
                body=arrow.BeginStrike(56);
                double t=k*.58;
                combo.Step(t,target,k==0,false,k>0,false);
                combo.Step(t+.106,target,false,false,false,false);
                hair.StepPose(t+.106,target.X,target.Y,combo.KnotShift.X,combo.KnotShift.Y);
                byte[] frame=combo.Frame(body,target);
                overlay.Draw(hair,null,frame,combo.At,combo.Canvas,combo.Drops);
                Point tip;
                Verify(Win.Measure(Win.Load(Win.Normal),out tip).Width==56 && tip==Point.Empty,"combo native aim");
                Verify(overlay.Shown && Win.WindowFromPoint(target)==beneath && front==GetForegroundWindow(),"combo pass-through");
                arrow.EndStrike();
            }
            overlay.Hide();
            arrow.BeginStrike(56);
        }
        Verify(!CursorSlot.IsSpear(Win.Normal),"exit mid swing");
        Console.WriteLine("Native contacts, passive input registration, apex hit-test, interrupted restore passed");
    }


    static void FanPivotFrames(){
        foreach(int n in Settings.Sizes){
            var f=new FanMotion(n);
            int mid=f.Canvas/2, pin=mid+(int)Math.Round(Tassel.FanPin(n));
            int pinPixel=4*(pin*f.Canvas+mid);
            byte[] folded=f.Frame;
            int width=0;
            for(int k=1;k<=32;k++){
                byte[] frame=FanLeaf.Draw(n,f.Canvas,k/32f);
                Verify(BitConverter.ToUInt32(folded,pinPixel)==BitConverter.ToUInt32(frame,pinPixel),"rivet drift at "+n);
                int lo=f.Canvas,hi=0;
                for(int p=3;p<frame.Length;p+=4){
                    if(frame[p]<120)continue;
                    int x=(p/4)%f.Canvas;lo=Math.Min(lo,x);hi=Math.Max(hi,x);
                }
                Verify(hi-lo>=width-1 && lo>0 && hi<f.Canvas-1,"rib motion and clipping");
                width=hi-lo;
                if(k==32){
                    int gap=4*((mid+(int)Math.Round(Tassel.FanPin(n)*.25))*f.Canvas+mid);
                    Verify(frame[gap+3]<140 && folded[gap+3]>205,"central ribs must separate");
                    int paper=4*((mid-(int)Math.Round(n*.14))*f.Canvas+mid);
                    Verify(frame[paper+3]>230 && frame[paper]>75,"uninterrupted fan paper");
                }
            }
            Verify(width>=n*.90,"fully open width");
            using(var hardware=Companion.Render(n,Win.Text,true)){
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                    if((Math.Abs(y-n/2)>2 || Math.Abs(x-n/2)>2) && hardware.GetPixel(x,y).A>0)
                        throw new Exception("folded fan leaked into native text layer");
            }
            f.Step(0,Point.Empty,true,true);f.Step(.082,Point.Empty,false,false);
            Verify(!f.Folded && f.Frame!=folded,"closed pose during click");
            f.Step(.211,Point.Empty,false,false);
            Verify(f.Frame==folded,"closed pose not restored");
        }
        Console.WriteLine("All 288 spread frames: fixed pin, clear middle gap, monotonic opening and only a native contact point");
    }
    static void FanAnimation(){
        foreach(int fps in new[]{60,120,180}){
            FanMotion f=new FanMotion(56);
            Point p=new Point(-124,78);
            f.Step(0,p,false,false);
            float rest=f.Cord.End.X-f.Cord.Root.X;
            PointF anchor=f.Cord.Root;
            float max=0,fling=0;
            for(int i=1;i<=fps*1.2;i++){
                double t=i/(double)fps;
                f.Step(t,p,i==1,i<fps/2);
                Verify(f.Cord.Root==anchor && !f.Cord.Trailing,"fan anchor moved");
                max=Math.Max(max,f.Open);
                fling=Math.Max(fling,Math.Abs(f.Cord.End.X-f.Cord.Root.X-rest));
                if(t>=FanMotion.Duration+1.0/fps)Verify(f.Open==0 && f.Folded,"fan not closed");
            }
            Verify(max>.98 && fling>4 && !f.Moving && f.Count==1,"held press");
            f.Clear();
            for(int i=0;i<=fps*2;i++){
                int x=Math.Min(0,i-fps)*1200/fps;
                f.Step(i/(double)fps,new Point(x,0),false,false);
                float dx=f.Cord.End.X-f.Cord.Root.X;
                if(i==fps)Verify(dx<-6,"moving pendant");
                if(i==fps+(int)(fps*.15))Verify(dx>rest+1,"inertial return");
                if(i==fps*2)Verify(Math.Abs(dx-rest)<.01 && !f.Moving,"rest");
            }
            f.Clear();
            for(int i=0;i<=fps;i++){
                int x=Math.Min(0,i-fps)*(-1200)/fps;
                f.Step(i/(double)fps,new Point(x,0),false,true);
            }
            Verify(f.Cord.End.X-f.Cord.Root.X>7 && f.Open==0,"reverse or drag-in");
            Console.WriteLine("Fan {0} Hz: peak {1:F2}, pendant deflection {2:F1} px, held click and recovery OK",fps,max,fling);
        }
        foreach(int n in Settings.Sizes){
            var fan=new FanMotion(n);
            Point hot=new Point(-10,19);
            fan.Step(0,hot,true,true);fan.Step(.082,hot,false,true);
            Verify(!fan.Folded && fan.Open==1 && fan.Frame.Length==4*fan.Canvas*fan.Canvas,"open leaves");
            Point origin=fan.Origin(hot);origin.Offset(fan.Canvas/2,fan.Canvas/2);
            Verify(origin==hot,"aim");
            var hang=fan.Cord.Root;
            Verify(hang.Y>hot.Y && hang.Y-fan.Cord.Length>hot.Y,"pendant too long");
            byte[] bytes=fan.Frame;
            for(int k=0;k<bytes.Length;k+=4){
                int a=bytes[k+3];
                if(bytes[k]>a || bytes[k+1]>a || bytes[k+2]>a)throw new Exception("leaf alpha");
            }
            fan.Step(.090,hot,true,true);
            Verify(fan.Open==1 && fan.Count==2,"repeat click");
            hot.Offset(3,0);fan.Step(.098,hot,false,true);
            Verify(fan.Open==0 && fan.Folded,"drag cancel");
            fan.Clear();
            Verify(!fan.Moving && fan.Cord.Bounds.IsEmpty,"role switch");
        }
    }
    static void CheckCompanions(){
        foreach(int n in Settings.Sizes) {
            Point aim=new Point(n/2,n/2);
            using(Bitmap image=Companion.Render(n,Win.Text,true)){
                Verify(image.GetPixel(aim.X,aim.Y).A>245,"insertion point");
                Verify(Companion.Fan(n).Width<n*.18,"fan too wide");
                Verify(Companion.Tip(n,Win.Text)==aim,"fan placement");
                using(Bitmap still=Companion.Render(n,Win.Text,false)){
                    int red=0;
                    for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                        Color color=still.GetPixel(x,y);
                        if(color.A>45 && color.R>100 && color.G<color.R*.4f && y>Companion.Fan(n).Bottom){
                            Verify(x>=aim.X-n/10 && x<=aim.X+n/6,"detached red pendant");
                            red++;
                        }
                        if(x<n/4 && color.A>10)throw new Exception("detached cord");
                    }
                    Verify(red>0,"no silk in static export "+n);
                }
            }
            var clock=new RimCache(n);
            foreach(int role in new[]{Win.Starting,Win.Wait}){
                using(Bitmap metal=Spear.Render(n,false,true))
                using(Bitmap disk=Companion.Render(n,role,true)){
                    Rectangle r=Companion.Shield(n,role);
                    Verify(r.Right<n && r.Top>0 && r.Width==r.Height && r.Left>n/3,"disk geometry");
                    Verify(disk.GetPixel(r.X+r.Width/2,r.Y+r.Height/2).A>245,"empty shield");
                    Verify(Companion.Tip(n,role)==Point.Empty,"shield hotspot");
                    for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                        Color c=metal.GetPixel(x,y);
                        if(c.A>35 && !c.Equals(disk.GetPixel(x,y)))throw new Exception("shield covers weapon "+n);
                    }
                }
                Verify(clock.At(role,0)==clock.At(role,4.0),"cycle");
                for(int p=0;p<Companion.Steps;p++){
                    byte[] pixels=Companion.Reflection(n,role,p);
                    int count=0;
                    for(int i=0;i<pixels.Length;i+=4){
                        int a=pixels[i+3];
                        if(pixels[i]>a || pixels[i+1]>a || pixels[i+2]>a)throw new Exception("rim premultiplication");
                        if(a>145)count++;
                    }
                    Verify(count>n/7,"dim glint");
                }
            }
        }
        Console.WriteLine("Folded fan, both shields, independent 48-step highlight cycles, unchanged spear and hotspots OK");
    }
    static void CheckNativeRoles(){
        foreach(int role in new[]{Win.Text,Win.Starting,Win.Wait}){
            long original=CursorSlot.Fingerprint(Win.Load(role));
            Verify(original!=0 && !CursorSlot.IsSpear(role),"read current role");
            using(CursorSlot slot=new CursorSlot(role)){
                foreach(int n in Settings.Sizes) {
                    slot.Set(n);
                    Point p;
                    Verify(Win.Measure(Win.Load(role),out p)==new Size(n,n) && p==Companion.Tip(n,role),"system role "+role+" "+n);
                    Verify(slot.Owned && CursorSlot.IsSpear(role),"matching system image "+role+" "+n);
                    Verify(slot.BeginStrike(n)==null,"unexpected strike outside arrow/link");
                }
                slot.Restore();
                Verify(CursorSlot.Fingerprint(Win.Load(role))==original,"restored pixels "+role);
                slot.Set(56);
                if(role==Win.Text){
                    long staticId=CursorSlot.Fingerprint(Win.Load(role));
                    FanMotion fan=new FanMotion(56);
                    Point aim=new Point(Screen.PrimaryScreen.Bounds.Right-97,Screen.PrimaryScreen.Bounds.Bottom-82);
                    fan.Step(0,aim,true,true);fan.Step(.084,aim,false,true);
                    using(Overlay layer=new Overlay()){
                        var under=Win.WindowFromPoint(aim);var before=GetForegroundWindow();
                        layer.Draw(fan.Cord,null,fan.Frame,fan.Origin(aim),fan.Canvas);
                        Verify(layer.Shown && before==GetForegroundWindow() && Win.WindowFromPoint(aim)==under && under!=layer.Handle,"fan overlay hit test");
                        Verify(staticId==CursorSlot.Fingerprint(Win.Load(role)),"system pointer changed on click");
                        aim.Offset(4,2);fan.Step(.092,aim,false,true);
                        layer.Draw(fan.Cord,null,fan.Frame,fan.Origin(aim),fan.Canvas);
                        Verify(fan.Folded && staticId==CursorSlot.Fingerprint(Win.Load(role)),"system pointer changed while selecting");
                    }
                }
            }
            Verify(CursorSlot.Fingerprint(Win.Load(role))==original,"disposed role "+role);
            Console.WriteLine("Role {0} all nine native sizes, hotspot, pause and exit restore OK",role);
        }
    }
    static int checks=0;
    static void Verify(bool ok,string what){if(!ok)throw new Exception(what);checks++;}
    [STAThread] static void Main(string[] args) {try{Test(args);}catch(Exception e){Console.WriteLine(e.GetType().Name+": "+e.Message);Environment.ExitCode=1;}} static void Test(string[] args) {
        Win.SetProcessDpiAwarenessContext(new IntPtr(-4));
        Application.EnableVisualStyles();
        Dynamics(); CheckBronze(); ClickMotion(); CheckSpearActions(); CheckCompanions(); FanAnimation(); FanPivotFrames(); if(args.Length>0 && args[0]=="math")return;ClickSurface(); if(args.Length>0 && args[0]=="surface")return;
        CheckNativeRoles(); CheckHandSlot();
        foreach(string path in Directory.GetFiles("指针","*.cur")) {
            foreach(int n in new int[]{24,32,40,48,56,64,72,80,96,128,192,256}) {
                IntPtr h=LoadImage(IntPtr.Zero,Path.GetFullPath(path),2,n,n,16);
                Verify(h!=IntPtr.Zero,"load .cur");
                Point tip;
                int expected=Path.GetFileName(path).StartsWith("合扇")?n/2:0;
                Verify(Win.Measure(h,out tip)==new Size(n,n) && Math.Abs(tip.X-expected)<=1 && tip.X==tip.Y,"file dimensions and hotspot "+path+" "+n+" "+tip);
                Win.DestroyCursor(h);
            }
            Console.WriteLine("CUR load / hotspot within 1 px for 12 sizes");
        }
        using(CursorSlot a=new CursorSlot(Win.Normal))
        using(CursorSlot h=new CursorSlot(Win.Hand)){
            foreach(int n in Settings.Sizes) {
                a.Set(n);h.Set(n);
                Verify(a.Owned && h.Owned,"ownership");
                Verify(CursorSlot.IsSpear(Win.Normal) && CursorSlot.IsSpear(Win.Hand),"recovery "+n);
                Point tip;
                Verify(Win.Measure(Win.Load(Win.Normal),out tip).Width==n && tip.X==Spear.Tip(n),"native size");
            }
        }
        Verify(!CursorSlot.IsSpear(Win.Normal) && !CursorSlot.IsSpear(Win.Hand),"restore");
        Console.WriteLine("All nine sizes apply, switch, match and restore");
        using(Overlay win=new Overlay()) {
            Rectangle screen=Screen.PrimaryScreen.Bounds;
            float x=screen.Right-135, y=screen.Bottom-87;
            Tassel ribbon=new Tassel(56,1);
            for(int i=0;i<20;i++)ribbon.Step(i*.008,x+i*4,y);
            IntPtr front=GetForegroundWindow();
            Point at=new Point((int)ribbon.Root.X,(int)ribbon.Root.Y+7);
            IntPtr under=Win.WindowFromPoint(at);
            win.Draw(ribbon);
            bool visible=win.Shown;
            IntPtr over=Win.WindowFromPoint(at);
            int style=GetWindowLong(win.Handle,-20);
            win.Hide();
            Verify(visible && !win.Shown,"update layer");
            Verify(front==GetForegroundWindow(),"activation");
            Verify(under==over && over!=win.Handle && over!=IntPtr.Zero,"pass through");
            Verify((style&0x80800a8)==0x80800a8,"window style");
            Console.WriteLine("LayeredWindow OK; visible -> hidden; hit test passed; no focus change");
        }
        var rng=new Random(875); Stopwatch time=Stopwatch.StartNew();
        int worst=0,frames=0;
        using(Bitmap buffer=new Bitmap(1040,1040,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) {
            System.Drawing.Imaging.BitmapData data=buffer.LockBits(new Rectangle(0,0,1040,1040),System.Drawing.Imaging.ImageLockMode.ReadWrite,buffer.PixelFormat);
            try {
                foreach(int n in Settings.Sizes)for(int l=0;l<3;l++) {
                    Tassel ribbon=new Tassel(n,l);
                    float x=-320,y=-112;
                    for(int i=0;i<230;i++) {
                        if(i<150) {x+=rng.Next(-30,26);y+=rng.Next(-13,12);}
                        bool visible=ribbon.Step(i*.008,x,y);
                        if(visible) {
                            int w=ribbon.Bounds.Width,h=ribbon.Bounds.Height;
                            Verify(w>0 && h>0 && w<1024 && h<1024,"bounds");
                            worst=Math.Max(worst,Math.Max(w,h));
                            ribbon.Render(data.Scan0,data.Stride);frames++;
                        }
                        if(i==229)Verify(!ribbon.Trailing,"tail cleared");
                    }
                    ribbon.Step(1.84f,2100,20); Verify(!ribbon.Trailing && !ribbon.Moving,"warp");
                    ribbon.Clear();
                }
            }finally {buffer.UnlockBits(data);}
        }
        Console.WriteLine("{0} frames / {1}ms; max dimension {2}; random turns, negative coordinates, fade-out, teleport OK",frames,time.ElapsedMilliseconds,worst);
        int gdi=GetGuiResources(Process.GetCurrentProcess().Handle,0);
        for(int i=0;i<30;i++) {
            using(Overlay w=new Overlay()){
                Tassel s=new Tassel(96,2);s.Step(.01,0,0);
                s.Step(.02,4000,0);
            }
        }
        GC.Collect();GC.WaitForPendingFinalizers();
        int delta=GetGuiResources(Process.GetCurrentProcess().Handle,0)-gdi;
        Verify(delta<5,"resource growth "+delta);
        Console.WriteLine("GDI delta {0}; PASS {1}",delta,checks);
    }
}
