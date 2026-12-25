using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Runtime.InteropServices;
[assembly:AssemblyProduct("IceBar")]
[assembly:AssemblyTitle("IceBar 2.0 Beta")]
[assembly:AssemblyInformationalVersion("2.0.0-beta.1")]
[assembly:AssemblyCopyright("Copyright (c) 2026 IceBar contributors")]
[assembly:AssemblyVersion("2.0.0.0")]
[assembly:AssemblyFileVersion("2.0.0.0")]

namespace IceBar {
internal static class Options {
    const string pref=@"Software\IceBar";
    const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
    static string Command {get{return "\""+Application.ExecutablePath+"\" --startup";}}
    internal static Mode Read(){
        try{
            using(var key=Registry.CurrentUser.OpenSubKey(pref)){
                if(key==null)return Mode.Clear;
                Mode mode;
                if(Enum.TryParse(Convert.ToString(key.GetValue("Appearance")),out mode) && Enum.IsDefined(typeof(Mode),mode))
                    return mode;
            }
        }catch{}
        return Mode.Normal;
    }
    internal static void Save(Mode mode){
        using(var key=Registry.CurrentUser.CreateSubKey(pref))key.SetValue("Appearance",mode.ToString());
    }
    internal static bool Startup {
        get{
            try{
                using(var key=Registry.CurrentUser.OpenSubKey(run))
                    return key!=null && String.Equals(key.GetValue("IceBar") as string,Command,StringComparison.OrdinalIgnoreCase);
            }catch{return false;}
        }
        set{
            if(value && Command.Length>260)throw new IOException("Move IceBar to a shorter path to use startup.");
            using(var key=Registry.CurrentUser.CreateSubKey(run)){
                if(value)key.SetValue("IceBar",Command);
                else if(String.Equals(key.GetValue("IceBar") as string,Command,StringComparison.OrdinalIgnoreCase))
                    key.DeleteValue("IceBar",false);
            }
        }
    }
}
internal static class Program {
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
    [STAThread] static int Main(string[] args){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool first;
        string cmd=args.Length==1?args[0]:"";
        using(var reopen=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\IceBar.Open.2"))
        using(var reset=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\IceBar.Reset.2"))
        using(var exit=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\IceBar.Exit.2"))
        using(var mutex=new Mutex(false,@"Local\IceBar.Application.2",out first)){
            if(!first){
                if(cmd=="--reset")reset.Set();
                else if(cmd=="--exit")exit.Set();
                else {
                    using(var self=Process.GetCurrentProcess())
                    foreach(var p in Process.GetProcessesByName(self.ProcessName))using(p){
                        try{if(p.Id!=self.Id && p.SessionId==self.SessionId)AllowSetForegroundWindow(p.Id);}catch{}
                    }
                    reopen.Set();
                }
                return 0;
            }
            if(cmd=="--exit")return 0;
            if(cmd=="--reset"){
                Options.Save(Mode.Normal);
                Options.Startup=false;
                return Explorer.Apply(Explorer.Shell(),Mode.Normal)<0?1:0;
            }
            using(var window=new MainWindow()){
                Application.ThreadException+=delegate{window.Quit();};
                window.Listen(reopen,window.Open);
                window.Listen(reset,window.Reset);
                window.Listen(exit,window.Quit);
                try{
                    if(cmd!="--startup")window.Open();
                    window.Begin();
                    Application.Run();
                }finally{window.Stop();}
            }
        }
        return 0;
    }
}
}
