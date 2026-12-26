using System;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace HongYing {
internal sealed class Overlay : NativeWindow,IDisposable {
    IntPtr dc, dib, before, bits;
    int capacity;
    bool shown;
    public bool Shown {get{return shown;}}
    public Overlay() {
        CreateParams p=new CreateParams();
        p.Caption="红缨枪 · 绸带";
        p.Style=unchecked((int)0x80000000);  // WS_POPUP
        // WS_EX_LAYERED | TRANSPARENT | NOACTIVATE | TOOLWINDOW | TOPMOST
        p.ExStyle=0x00080000|0x20|0x08000000|0x80|0x8;
        CreateHandle(p);
        dc=Win.CreateCompatibleDC(IntPtr.Zero);
        Win.Check(dc!=IntPtr.Zero);
    }
    // Observe primary and secondary button presses, without capturing the mouse or
    // suppressing legacy messages to the application under the pointer.
    [StructLayout(LayoutKind.Sequential)]
    struct Device {public ushort page,usage;public uint flags;public IntPtr target;}
    [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(ref Device d,uint number,uint size);
    [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr data,uint cmd,IntPtr dest,ref uint length,uint headerSize);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    bool edge,rightEdge,registered;
    public void Listen(bool enabled) {
        if(registered==enabled)return;
        Device d=new Device();d.page=1;d.usage=2;d.flags=enabled?0x100u:1u;
        d.target=enabled?Handle:IntPtr.Zero;
        if(RegisterRawInputDevices(ref d,1,(uint)Marshal.SizeOf(typeof(Device))))registered=enabled;
        edge=rightEdge=false;
    }
    public static bool Down(){return (GetAsyncKeyState(1)&0x8000)!=0;}
    public static bool RightDown(){return (GetAsyncKeyState(2)&0x8000)!=0;}
    public bool TakeRight(){bool result=rightEdge;rightEdge=false;return result;}
    public bool TakeEdge(){bool result=edge;edge=false;return result;}
    unsafe void Observe(IntPtr input){
        uint bytes=64,head=IntPtr.Size==8?24u:16u;
        byte* data=stackalloc byte[64];
        uint count=GetRawInputData(input,0x10000003,(IntPtr)data,ref bytes,head);
        if(count>=head+6 && count<=64 && *(uint*)data==0){
            byte flags=data[head+4];
            edge|=(flags&1)!=0;
            rightEdge|=(flags&4)!=0;
        }
    }


    protected override void WndProc(ref Message m) {
        if(m.Msg==0xff && registered)Observe(m.LParam);
        if(m.Msg==0x84) {m.Result=new IntPtr(-1);return;}
        if(m.Msg==0x21) {m.Result=new IntPtr(3);return;}
        base.WndProc(ref m);
    }
    void DropBitmap() {
        if(dib==IntPtr.Zero)return;
        Win.SelectObject(dc,before);
        Win.DeleteObject(dib); dib=IntPtr.Zero;capacity=0;
    }
    public void Draw(Tassel trail,Point? sampled=null,byte[] body=null,Point at=default(Point),int n=0,Embers dots=null) {
        Rectangle r=trail.Bounds;
        if(body!=null)r=Rectangle.Union(r,new Rectangle(at,new Size(n,n)));
        bool marked=dots!=null && dots.Count>0;
        if(marked)r=Rectangle.Union(r,dots.Bounds);
        int need=Math.Max(r.Width,r.Height);
        if(need<=0 || need>1024) {Hide();return;}
        if(need>capacity) {
            DropBitmap();
            capacity=((need+127)/128)*128;
            dib=Win.Surface(capacity,capacity,out bits);
            before=Win.SelectObject(dc,dib);
            Win.Check(before!=IntPtr.Zero);
        }
        if(body==null && !marked)trail.Render(bits,capacity*4);
        else {
            ClearSurface(bits,capacity*4,r.Width,r.Height);
            int index=(trail.Bounds.Y-r.Y)*capacity*4+4*(trail.Bounds.X-r.X);
            trail.Render(IntPtr.Add(bits,index),capacity*4);
            if(marked)dots.Draw(bits,capacity*4,r);
            if(body!=null)Strike.Blit(bits,capacity*4,r,at,body,n);
        }
        Point pos=r.Location, src=Point.Empty;
        if(sampled.HasValue && !marked) {
            Win.Info recent=Win.Current();
            int dx=recent.pos.X-sampled.Value.X, dy=recent.pos.Y-sampled.Value.Y;
            if(recent.flags==1 && Math.Abs(dx)<120 && Math.Abs(dy)<120)pos.Offset(dx,dy);
        }
        Size size=r.Size;
        Win.Blend blend=new Win.Blend(); blend.alpha=255;blend.format=1;
        if(!Win.UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,dc,ref src,0,ref blend,2)) {
            Hide();return;
        }
        if(!shown) {
            // Never activate a window, even on the first stroke.
            shown=Win.SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x53);
        }
    }
    static unsafe void ClearSurface(IntPtr bits,int stride,int w,int h){
        for(int y=0;y<h;y++){
            uint* row=(uint*)((byte*)bits+stride*y);
            for(int x=0;x<w;x++)row[x]=0;
        }
    }
    public void Hide(){if(shown && Handle!=IntPtr.Zero)Win.ShowWindow(Handle,0); shown=false;}
    public void Dispose() {
        Listen(false);Hide();DropBitmap();
        if(dc!=IntPtr.Zero){Win.DeleteDC(dc);dc=IntPtr.Zero;}
        if(Handle!=IntPtr.Zero)DestroyHandle();
    }
}
internal sealed class Animator : IDisposable {
    readonly ManualResetEvent stop=new ManualResetEvent(false);
    readonly Thread thread;
    readonly Action<Exception> fail;
    readonly CursorSlot arrow,link;
    volatile int options;
    public void Configure(int size,int length,bool hand,bool enable,bool shield,bool text,bool sparks=true,bool combo=true) {
        options=enable?size|((length+1)<<10)|(hand?4096:0)|(shield?8192:0)|(text?16384:0)|(sparks?32768:0)|(combo?65536:0):0;
    }
    public Animator(CursorSlot arrowSlot,CursorSlot linkSlot,Action<Exception> error) {
        arrow=arrowSlot;link=linkSlot;fail=error;
        thread=new Thread(Run);thread.Name="红缨 · 突刺与飘带";thread.IsBackground=true;
        thread.SetApartmentState(ApartmentState.STA);thread.Start();
    }
    void Run() {
        bool precise=false;
        CursorSlot selected=null;
        try {
            using(Overlay window=new Overlay()) {
                Stopwatch time=Stopwatch.StartNew();
                Tassel trail=new Tassel(56,1);
                SpearAction strike=new SpearAction(56);
                ButtonPress click=new ButtonPress(),secondary=new ButtonPress();
                int active=-1,delay=0,n=56;
                bool repaint=true;
                IntPtr normal=IntPtr.Zero,hand=IntPtr.Zero;
                IntPtr wait=IntPtr.Zero,starting=IntPtr.Zero;
                RimCache cache=null;
                IntPtr ibeam=IntPtr.Zero;
                FanMotion fan=null;
                bool inText=false;
                byte[] previous=null;
                Point last=Point.Empty;
                double moved=-10;
                byte[] body=null;
                while(!stop.WaitOne(delay)) {
                    Application.DoEvents();
                    double now=time.Elapsed.TotalSeconds;
                    int opt=options;
                    bool down=opt!=0 && Overlay.Down();
                    bool right=(opt&65536)!=0 && Overlay.RightDown();
                    if(opt!=active){
                        if(selected!=null)selected.EndStrike();
                        selected=null;body=null;strike.Clear();click.Reset(down);secondary.Reset(right);
                        active=opt;n=active&1023;
                        window.Listen(active!=0);window.TakeEdge();window.TakeRight();
                        strike=new SpearAction(n==0?56:n,(active&32768)!=0);
                        normal=Win.Load(Win.Normal);hand=Win.Load(Win.Hand);
                        wait=Win.Load(Win.Wait);starting=Win.Load(Win.Starting);
                        cache=(active&8192)!=0?new RimCache(n):null;previous=null;
                        ibeam=Win.Load(Win.Text);inText=false;
                        fan=(active&16384)!=0?new FanMotion(n):null;
                        trail=new Tassel(n==0?56:n,((active>>10)&3)-1);repaint=true;
                    }
                    bool press=click.Sample(now,down,window.TakeEdge());
                    bool rightPress=secondary.Sample(now,right,window.TakeRight()) && (active&65536)!=0;
                    Win.Info info=active==0?new Win.Info():Win.Current();
                    CursorSlot current=info.cursor==normal?arrow:((active&4096)!=0 && info.cursor==hand?link:null);
                    int loading=cache==null?0:(info.cursor==wait?Win.Wait:info.cursor==starting?Win.Starting:0);
                    bool visible=active!=0 && info.flags==1 && info.cursor!=IntPtr.Zero;
                    bool text=visible && fan!=null && info.cursor==ibeam;
                    bool valid=visible && (current!=null || loading!=0);
                    if(inText && !text){fan.Clear();repaint=true;inText=false;}
                    if(text){
                        if(!inText){
                            if(selected!=null){selected.EndStrike();selected=null;body=null;}
                            strike.Clear();trail.Clear();previous=null;repaint=true;inText=true;
                        }
                        // The native hot spot is a small stud. Use exactly one fan
                        // silhouette while opening, closing, hovering and selecting.
                        bool changed=fan.Step(now,info.pos,press,down);
                        if(changed || repaint || !window.Shown){
                            window.Draw(fan.Cord,info.pos,fan.Frame,fan.Origin(info.pos),fan.Canvas);
                            repaint=false;
                        }
                    }else if(valid) {
                        if(last!=info.pos){last=info.pos;moved=now;}
                        bool was=strike.Active || strike.Drops.Count>0;
                        if(loading!=0)strike.Clear();
                        else strike.Step(now,last,press,down,rightPress,right);
                        if(selected!=null && (!strike.Active || selected!=current)) {
                            selected.EndStrike();selected=null;body=null;
                        }
                        if(strike.Active && selected==null && options==active){
                            body=current.BeginStrike(n);
                            if(body==null)strike.Clear();
                            else selected=current;
                        }
                        bool changed=trail.StepPose(now,last.X,last.Y,strike.KnotShift.X,strike.KnotShift.Y);
                        byte[] reflection=loading!=0?cache.At(loading,now):null;
                        if(changed || was || strike.Active || repaint || !window.Shown || reflection!=previous) {
                            previous=reflection;
                            if(loading!=0)window.Draw(trail,last,reflection,last,n);
                            else{
                                byte[] frame=strike.Frame(body,last);
                                window.Draw(trail,last,frame,strike.At,strike.Canvas,strike.Drops);
                            }
                            if(!window.Shown && selected!=null){
                                selected.EndStrike();selected=null;body=null;strike.Clear();
                            }
                            repaint=false;
                        }
                    } else {
                        if(selected!=null){selected.EndStrike();selected=null;body=null;}
                        strike.Clear();
                        if(!repaint)trail.Clear();
                        repaint=true;previous=null;window.Hide();
                    }
                    bool fast=text?fan.Moving:valid && (strike.Active || strike.Drops.Count>0 || trail.Moving || now-moved<.25);
                    if(fast!=precise) {
                        if(fast)precise=Win.timeBeginPeriod(1)==0;
                        else {Win.timeEndPeriod(1);precise=false;}
                    }
                    delay=fast?Math.Max(2,(strike.Active || (text && fan.Unfolding)?5:6)-(int)((time.Elapsed.TotalSeconds-now)*1000)):(active==0?70:(valid || text)?8:14);
                }
            }
        } catch(Exception e){fail(e);}
        finally {
            if(precise)Win.timeEndPeriod(1);
            try{if(selected!=null)selected.EndStrike();}catch(Exception e){fail(e);}
        }
    }
    public void Dispose(){stop.Set();if(thread.Join(1500))stop.Dispose();}
}
}
