using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Reflection;
[assembly: AssemblyTitle("退出并还原")]
class Stop {
    static void Main(){
        EventWaitHandle e;
        if(EventWaitHandle.TryOpenExisting(@"Local\HongYing.Cursor.C00FF7DD.1.Exit",out e)) {
            using(e)e.Set();
        } else {
            string exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"红缨枪.exe");
            if(!File.Exists(exe))return;
            ProcessStartInfo info=new ProcessStartInfo(exe,"--stop");
            info.UseShellExecute=false;info.CreateNoWindow=true;info.WindowStyle=ProcessWindowStyle.Hidden;
            using(Process p=Process.Start(info))p.WaitForExit(2500);
        }
    }
}
