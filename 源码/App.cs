using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using Microsoft.Win32;
using System.Reflection;

[assembly: AssemblyTitle("红缨枪")]
[assembly: AssemblyDescription("红缨枪桌面指针与动态绸带")]
[assembly: AssemblyProduct("红缨枪")]
[assembly: AssemblyVersion("4.7.1.0")]

namespace HongYing {
internal sealed class CursorSlot : IDisposable {
    readonly int role;
    IntPtr saved;
    long applied;
    public CursorSlot(int id){role=id;}
    [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr dc,int x,int y,IntPtr icon,int w,int h,uint step,IntPtr brush,uint flags);
    [DllImport("gdi32.dll")] static extern bool GdiFlush();
    // The compositor may resample the icon on installation. Compare the visible
    // BGRA pixels and hotspot, independent of the storage format of the source DIB.
    internal static long Fingerprint(IntPtr cursor) {byte[] b;return Picture(cursor,out b);}
    static long Picture(IntPtr cursor,out byte[] pixels,uint mode=3) {
        pixels=null;
        Point tip; Size dim=Win.Measure(cursor,out tip);
        if(dim.Width<=0 || dim.Height<=0 || dim.Width>256 || dim.Height>256)return 0;
        IntPtr bits, dib=Win.Surface(dim.Width,dim.Height,out bits);
        IntPtr dc=Win.CreateCompatibleDC(IntPtr.Zero);
        IntPtr old=Win.SelectObject(dc,dib);
        try {
            byte[] bytes=new byte[dim.Width*dim.Height*4];
            Marshal.Copy(bytes,0,bits,bytes.Length);
            if(!DrawIconEx(dc,0,0,cursor,dim.Width,dim.Height,0,IntPtr.Zero,mode))return 0;
            GdiFlush();
            Marshal.Copy(bits,bytes,0,bytes.Length);pixels=bytes;
            unchecked {
                long hash=17+tip.X*4096+tip.Y;
                for(int i=0;i<bytes.Length;i++)hash=hash*31+bytes[i];
                return hash;
            }
        } finally {Win.SelectObject(dc,old);Win.DeleteDC(dc);Win.DeleteObject(dib);}
    }
    // The classic I-beam uses XOR on the text beneath it. CopyIcon can lose
    // pixels on a scaled desktop. Preserve both one-bit planes when possible.
    static IntPtr Snapshot(int role){
        IntPtr original=Win.Load(role),copy=Win.CopyIcon(original);
        Win.Check(copy!=IntPtr.Zero);
        if(role!=Win.Text || Fingerprint(copy)==Fingerprint(original))return copy;
        Point hot;Size s=Win.Measure(original,out hot);
        byte[] mask,image;
        if(Picture(original,out mask,1)==0 || Picture(original,out image,2)==0)return copy;
        int stride=2*((s.Width+15)/16),plane=stride*s.Height;
        byte[] bits=new byte[plane*2];
        for(int y=0;y<s.Height;y++)for(int x=0;x<s.Width;x++){
            int k=(y*s.Width+x)*4,offset=y*stride+x/8;
            if(image[k+3]!=0 || image[k]!=image[k+1] || image[k]!=image[k+2] ||
                (image[k]!=0 && image[k]!=255) || (mask[k]!=0 && mask[k]!=255))return copy;
            if(mask[k]!=0)bits[offset]|=(byte)(128>>(x%8));
            if(image[k]!=0)bits[plane+offset]|=(byte)(128>>(x%8));
        }
        Win.Icon icon=new Win.Icon();icon.x=hot.X;icon.y=hot.Y;
        icon.mask=Win.CreateBitmap(s.Width,2*s.Height,1,1,bits);
        if(icon.mask==IntPtr.Zero)return copy;
        try{
            IntPtr mono=Win.CreateIconIndirect(ref icon);
            if(mono!=IntPtr.Zero){
                byte[] planePixels;
                if(Fingerprint(mono)==Fingerprint(original) && Picture(mono,out planePixels,1)==Picture(original,out mask,1)){
                    Win.DestroyCursor(copy);return mono;
                }
                Win.DestroyCursor(mono);
            }
        } finally {Win.Free(ref icon);}
        return copy;
    }
    internal static bool IsBronzeHand(IntPtr current,int n){
        if(Assembly.GetExecutingAssembly().GetManifestResourceInfo("HongYing.Bronze.png")==null)return false;
        using(Bitmap bronze=Companion.Knuckle(n)){
            IntPtr sample=Spear.CreateFrame(bronze,Point.Empty);
            try {
                // SetSystemCursor may resample a colour cursor. Match both the premultiplied
                // pixels and the open silhouette, with a separate exact check on the hotspot.
                Point tip;
                if(Win.Measure(current,out tip)!=new Size(n,n)||tip!=Point.Empty)return false;
                byte[] actual,reference;
                if(Picture(current,out actual)==0||Picture(sample,out reference)==0||actual.Length!=reference.Length)return false;
                int error=0,mass=0,alphaError=0,alpha=0;
                for(int i=0;i<actual.Length;i++){
                    int d=Math.Abs((int)actual[i]-reference[i]);
                    error+=d;mass+=reference[i];
                    if((i&3)==3){alphaError+=d;alpha+=reference[i];}
                }
                return mass>0 && error<.18*mass && alphaError<.14*alpha;
            }finally{Win.DestroyCursor(sample);}
        }
    }
    public static bool IsSpear(int role) {
        Point tip;
        IntPtr current=Win.Load(role);
        Size dim=Win.Measure(current,out tip);
        int n=dim.Width;
        if(n!=dim.Height || Array.IndexOf(Settings.Sizes,n)<0 || tip!=Companion.Tip(n,role))return false;
        if(role==Win.Hand && IsBronzeHand(current,n))return true;
        IntPtr candidate;
        using(Bitmap image=Companion.Render(n,role,true))candidate=Spear.CreateFrame(image,tip);
        try {
            byte[] a,b;
            if(Picture(current,out a)==0 || Picture(candidate,out b)==0 || a.Length!=b.Length)return false;
            int diff=0,mass=0;
            for(int i=0;i<a.Length;i++){diff+=Math.Abs((int)a[i]-b[i]);mass+=b[i];}
            if(mass>0 && diff<.34*mass)return true;
            if(!Companion.Weapon(role))return false;
            using(Bitmap marker=Spear.Contact(n)){
                IntPtr markCursor=Spear.CreateFrame(marker);
                try {
                    byte[] p;
                    if(Picture(markCursor,out p)==0 || p.Length!=a.Length)return false;
                    int error=0,total=0,actual=0;
                    for(int k=0;k<a.Length;k++){error+=Math.Abs((int)a[k]-p[k]);actual+=a[k];total+=p[k];}
                    return total>0 && actual>total*.75 && actual<total*1.25 && error<total*.34;
                } finally {Win.DestroyCursor(markCursor);}
            }
        } finally {Win.DestroyCursor(candidate);}
    }
    public static void Recover() {
        // Only used when no instance exists but our temporary cursor has survived a forced exit.
        if(IsSpear(Win.Normal) || IsSpear(Win.Hand) || IsSpear(Win.Text) || IsSpear(Win.Wait) || IsSpear(Win.Starting))
            Win.Check(Win.SystemParametersInfo(0x57,0,IntPtr.Zero,0));
    }

    readonly object gate=new object();
    IntPtr body,mark;
    byte[] pixels;
    int extent;
    bool striking;
    public bool Owned {get{lock(gate)return saved==IntPtr.Zero || (applied!=0 && applied==Fingerprint(Win.Load(role)));}}
    void ReleaseFrames(){
        if(body!=IntPtr.Zero)Win.DestroyCursor(body);
        if(mark!=IntPtr.Zero)Win.DestroyCursor(mark);
        body=mark=IntPtr.Zero;pixels=null;extent=0;striking=false;
    }
    void Apply(IntPtr template) {
        IntPtr copy=Win.CopyIcon(template);
        Win.Check(copy!=IntPtr.Zero);
        if(!Win.SetSystemCursor(copy,role)){Win.DestroyCursor(copy);Win.Check(false);}
        applied=Fingerprint(Win.Load(role));
    }
    // Static link cursors have no secondary animation or tassel.
    public void SetLink(int size,Settings cfg) {
        if(role!=Win.Hand)throw new InvalidOperationException();
        if(cfg.BronzeHand)Set(size,bronze:true);
        else if(cfg.Link)Set(size);
        else Restore();
    }
    public void Set(int size, bool bronze=false) {
        lock(gate){
            if(saved!=IntPtr.Zero && !Owned)throw new InvalidOperationException("系统指针已被其他程序更改。");
            IntPtr primary=IntPtr.Zero,point=IntPtr.Zero;
            try{
                byte[] data;
                using(Bitmap b=bronze?Companion.Knuckle(size):Companion.Render(size,role,true)){
                    primary=Spear.CreateFrame(b,Companion.Tip(size,role));
                    data=!bronze&&Companion.Weapon(role)?Spear.Pixels(b,System.Drawing.Imaging.PixelFormat.Format32bppPArgb):null;
                }
                if(!bronze&&Companion.Weapon(role))using(Bitmap m=Spear.Contact(size))point=Spear.CreateFrame(m);
                if(saved==IntPtr.Zero){saved=Snapshot(role);}
                Apply(primary);
                ReleaseFrames();extent=size;body=primary;mark=point;pixels=data;
                primary=point=IntPtr.Zero;
            } finally {
                if(primary!=IntPtr.Zero)Win.DestroyCursor(primary);
                if(point!=IntPtr.Zero)Win.DestroyCursor(point);
            }
        }
    }
    // Exactly two native changes per burst: to the stationary contact point,
    // and back to the full body. All intermediate frames are drawn off-screen.
    public byte[] BeginStrike(int n) {
        lock(gate) {
            if(mark==IntPtr.Zero || saved==IntPtr.Zero || extent!=n || !Owned)return null;
            if(!striking){Apply(mark);striking=true;}
            return pixels;
        }
    }
    public void EndStrike() {
        lock(gate) {
            if(!striking)return;
            if(saved!=IntPtr.Zero && Owned)Apply(body);
            striking=false;
        }
    }
    public void Restore() {
        lock(gate) {
            ReleaseFrames();
            if(saved==IntPtr.Zero)return;
            if(!Owned){Win.DestroyCursor(saved);saved=IntPtr.Zero;applied=0;return;}
            if(!Win.SetSystemCursor(saved,role)) {
                Win.DestroyCursor(saved);
                Win.SystemParametersInfo(0x57,0,IntPtr.Zero,0);
            }
            saved=IntPtr.Zero;applied=0;
        }
    }
    public void Dispose(){Restore();}
}


internal sealed class Settings {
    public static readonly int[] Sizes={40,48,56,64,72,80,96,112,128};
    public int Size=56, Length=1;
    // The legacy Link flag applies only to the gold spear.
    public bool BronzeHand=true;
    public bool GoldLink {get{return Link && !BronzeHand;}}
    public bool Link=true, Shield=true, Fan=true, Sparks=true, Combo=true;
    static string FileName {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"设置.ini");}}
    public void Load() {
        try {
            if(!File.Exists(FileName))return;
            foreach(string line in File.ReadAllLines(FileName)) {
                string[] kv=line.Split('=');int val;
                if(kv.Length!=2 || !int.TryParse(kv[1],out val))continue;
                if(kv[0]=="Size" && Array.IndexOf(Sizes,val)>=0)Size=val;
                if(kv[0]=="Length" && val>=-1 && val<=2)Length=val;
                if(kv[0]=="Link")Link=val>0;
                if(kv[0]=="BronzeHand")BronzeHand=val>0;
                if(kv[0]=="Shield")Shield=val>0;
                if(kv[0]=="Fan")Fan=val>0;
                if(kv[0]=="Sparks")Sparks=val>0;
                if(kv[0]=="Combo")Combo=val>0;
            }
        } catch(IOException){}catch(UnauthorizedAccessException){}
    }
    public void Save() {
        try{File.WriteAllLines(FileName,new string[]{"Size="+Size,"Length="+Length,"Link="+(Link?1:0),"BronzeHand="+(BronzeHand?1:0),"Shield="+(Shield?1:0),"Fan="+(Fan?1:0),"Sparks="+(Sparks?1:0),"Combo="+(Combo?1:0)});}
        catch(IOException){}catch(UnauthorizedAccessException){}
    }
}
internal sealed class Tray : ApplicationContext {
    readonly CursorSlot arrow=new CursorSlot(Win.Normal),hand=new CursorSlot(Win.Hand);
    readonly CursorSlot text=new CursorSlot(Win.Text),waiting=new CursorSlot(Win.Wait),starting=new CursorSlot(Win.Starting);
    readonly ToolStripMenuItem fan=new ToolStripMenuItem("文本选择时使用合扇"),shield=new ToolStripMenuItem("加载时显示圆盾");
    readonly ToolStripMenuItem sparks=new ToolStripMenuItem("突刺时留下朱红光点"),combo=new ToolStripMenuItem("右键连招（挑、刺、拨）");
    readonly Settings cfg=new Settings();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly ToolStripMenuItem pause=new ToolStripMenuItem(),links=new ToolStripMenuItem("链接选择（小手）");
    readonly ToolStripMenuItem size=new ToolStripMenuItem("指针大小"),length=new ToolStripMenuItem("飘带长度");
    readonly NotifyIcon tray=new NotifyIcon();
    readonly System.Windows.Forms.Timer poll=new System.Windows.Forms.Timer();
    readonly EventWaitHandle quit,show;
    readonly Icon logo;
    readonly Animator animator;
    volatile Exception fault;
    bool running,closed;
    int ticks;
    public Tray(EventWaitHandle quitEvent,EventWaitHandle showEvent) {
        quit=quitEvent;show=showEvent;
        cfg.Load();
        logo=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        tray.Icon=logo;
        menu.Font=new Font("Microsoft YaHei UI",9.5f);
        menu.ShowImageMargin=false;menu.ShowCheckMargin=true;
        pause.Click+=delegate{SetRunning(!running);};
        menu.Items.Add(pause);menu.Items.Add(new ToolStripSeparator());
        foreach(int n in Settings.Sizes) {
            int value=n;
            ToolStripMenuItem item=new ToolStripMenuItem(Spear.Span(n)+" 像素"+(n==56?"   默认":""));
            item.Click+=delegate{if(cfg.Size!=value){cfg.Size=value;Change(true);}};
            size.DropDownItems.Add(item);
        }
        string[] labels={"关闭飘带","短","适中","长"};
        for(int j=0;j<labels.Length;j++) {
            int value=j-1;
            ToolStripMenuItem item=new ToolStripMenuItem(labels[j]);
            item.Click+=delegate{cfg.Length=value;Change(false);};
            length.DropDownItems.Add(item);
        }
        string[] styles={"青铜指虎","金刃红缨枪","系统小手"};
        for(int i=0;i<styles.Length;i++){
            int choice=i;
            ToolStripMenuItem style=new ToolStripMenuItem(styles[i]);
            style.Click+=delegate{cfg.BronzeHand=choice==0;cfg.Link=choice==1;Change(true);};
            links.DropDownItems.Add(style);
        }
        fan.Click+=delegate{cfg.Fan=!cfg.Fan;Change(true);};
        shield.Click+=delegate{cfg.Shield=!cfg.Shield;Change(true);};
        menu.Items.Add(size);menu.Items.Add(length);menu.Items.Add(links);
        menu.Items.Add(shield);menu.Items.Add(fan);
        sparks.Click+=delegate{cfg.Sparks=!cfg.Sparks;Change(false);};
        combo.Click+=delegate{cfg.Combo=!cfg.Combo;Change(false);};
        menu.Items.Add(new ToolStripSeparator());menu.Items.Add(sparks);menu.Items.Add(combo);
        menu.Items.Add(new ToolStripSeparator());menu.Items.Add("退出并还原",null,delegate{ExitThread();});
        tray.ContextMenuStrip=menu;
        tray.MouseClick+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left)Open();};
        tray.Visible=true;
        animator=new Animator(arrow,hand,delegate(Exception e){fault=e;});
        SystemEvents.SessionEnding+=Ending;
        poll.Interval=250;poll.Tick+=Tick;poll.Start();
        SetRunning(true);
    }
    void RestoreAll(){arrow.Restore();hand.Restore();waiting.Restore();starting.Restore();text.Restore();}
    void Ending(object s,SessionEndingEventArgs e){
        if(!closed){animator.Configure(cfg.Size,cfg.Length,cfg.GoldLink,false,false,false);RestoreAll();}
    }
    void Tick(object s,EventArgs e) {
        if(quit.WaitOne(0)){ExitThread();return;}
        if(fault!=null){Exception ex=fault;ExitThread();Program.Error(ex);return;}
        if(show.WaitOne(0))Open();
        if(++ticks>=12) {
            ticks=0;
            if(running && (!arrow.Owned || !hand.Owned || !waiting.Owned || !starting.Owned || !text.Owned))SetRunning(false);
        }
    }
    void Open(){if(!menu.Visible)menu.Show(Cursor.Position);}
    void Change(bool apply) {
        if(running && apply)SetRunning(true);
        else Update();
        cfg.Save();
    }
    void SetRunning(bool on) {
        animator.Configure(cfg.Size,cfg.Length,cfg.GoldLink,false,false,false);
        try {
            if(on) {
                arrow.Set(cfg.Size);
                hand.SetLink(cfg.Size,cfg);
                if(cfg.Shield){waiting.Set(cfg.Size);starting.Set(cfg.Size);}
                else {waiting.Restore();starting.Restore();}
                if(cfg.Fan)text.Set(cfg.Size);else text.Restore();
            } else RestoreAll();
            running=on;
        } catch(Exception e) {
            running=false;RestoreAll();Program.Error(e);
        }
        Update();
    }
    void Update() {
        pause.Text=running?"暂停并还原":"启用红缨枪";
        tray.Text=running?"红缨枪  ·  "+Spear.Span(cfg.Size)+" 像素":"红缨枪  ·  已暂停";
        sparks.Checked=cfg.Sparks;combo.Checked=cfg.Combo;
        int selected=cfg.BronzeHand?0:cfg.Link?1:2;
        for(int i=0;i<links.DropDownItems.Count;i++)
            ((ToolStripMenuItem)links.DropDownItems[i]).Checked=i==selected;
        fan.Checked=cfg.Fan;shield.Checked=cfg.Shield;
        for(int i=0;i<size.DropDownItems.Count;i++)
            ((ToolStripMenuItem)size.DropDownItems[i]).Checked=Settings.Sizes[i]==cfg.Size;
        for(int i=0;i<length.DropDownItems.Count;i++)
            ((ToolStripMenuItem)length.DropDownItems[i]).Checked=(i-1)==cfg.Length;
        animator.Configure(cfg.Size,cfg.Length,cfg.GoldLink,running,cfg.Shield,cfg.Fan,cfg.Sparks,cfg.Combo);
    }
    public void Cleanup() {
        if(closed)return;closed=true;
        SystemEvents.SessionEnding-=Ending;
        poll.Stop();animator.Dispose();RestoreAll();
        tray.Visible=false;tray.Dispose();menu.Dispose();logo.Dispose();poll.Dispose();
    }
    protected override void ExitThreadCore(){Cleanup();base.ExitThreadCore();}
    protected override void Dispose(bool disposing){if(disposing)Cleanup();base.Dispose(disposing);}
}
internal static class Program {
    const string Key=@"Local\HongYing.Cursor.C00FF7DD.1";
    internal static void Error(Exception e){MessageBox.Show(e.Message,"红缨枪",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    [STAThread] public static void Main(string[] args) {
        Win.SetProcessDpiAwarenessContext(new IntPtr(-4));
        bool created;
        using(Mutex single=new Mutex(true,Key,out created))
        using(EventWaitHandle quit=new EventWaitHandle(false,EventResetMode.AutoReset,Key+".Exit"))
        using(EventWaitHandle show=new EventWaitHandle(false,EventResetMode.AutoReset,Key+".Show")){
            bool stop=args.Length>0 && args[0]=="--stop";
            if(!created){if(stop)quit.Set();else show.Set();return;}
            try {CursorSlot.Recover();}catch(Exception ex){Error(ex);return;}
            if(stop)return;
            Tray app=null;
            try {
                Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                app=new Tray(quit,show);
                Application.Run(app);
            } catch(Exception e){if(app!=null)app.Cleanup();Error(e);}
            finally{if(app!=null)app.Dispose();single.ReleaseMutex();}
        }
    }
}
}
