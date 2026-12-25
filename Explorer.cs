using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
namespace IceBar {
internal enum Mode { Normal, Clear, Blur, Acrylic }
internal static class Explorer {
    const string ClassName="IceBar.Brush.2.6";
    static readonly Guid client=new Guid("81543ac6-9031-4c7f-962e-a0b8c7c1cae1");
    static readonly IntPtr messages=new IntPtr(-3);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindow(string cls,string name);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h,uint msg,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr result);
    [DllImport("Windows.UI.Xaml.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int InitializeXamlDiagnosticsEx(string endpoint,int pid,string systemDll,string adapter,Guid id,string data);
    internal static IntPtr Primary {get{return FindWindow("Shell_TrayWnd",null);}}
    internal static int Owner(IntPtr h){int id;return GetWindowThreadProcessId(h,out id)!=0?id:0;}
    internal static int Shell(){
        int pid=Owner(Primary);
        if(pid==0 || pid!=Owner(GetShellWindow()))return 0;
        using(var process=Process.GetProcessById(pid)){
            string explorer=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");
            if(!String.Equals(process.MainModule.FileName,explorer,StringComparison.OrdinalIgnoreCase))return 0;
        }
        return pid;
    }
    internal static List<IntPtr> Surfaces(int pid,string title){
        var result=new List<IntPtr>();
        IntPtr h=IntPtr.Zero;
        while((h=FindWindowEx(messages,h,ClassName,title))!=IntPtr.Zero){
            if(pid==Owner(h))result.Add(h);
            if(result.Count>=64)break;
        }
        return result;
    }
    // Explorer can retain the mapped image until sign-out. Cache by digest so
    // the portable EXE can be moved or updated independently of a loaded DLL.
    static string Extract(){
        var assembly=typeof(Explorer).Assembly;
        using(var resource=assembly.GetManifestResourceStream("IceBar.Xaml.dll")){
            if(resource==null)throw new InvalidDataException("Missing native component.");
            string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "IceBar","Runtime",Build.AdapterHash);
            Directory.CreateDirectory(dir);
            string path=Path.Combine(dir,"IceBar.Xaml.dll");
            if(!File.Exists(path)){
                string temp=path+"."+Guid.NewGuid().ToString("N");
                try{
                    using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                        resource.CopyTo(output);
                    File.Move(temp,path);
                }finally{if(File.Exists(temp))File.Delete(temp);}
            }
            return path;
        }
    }
    internal static int Attach(int pid){
        if(pid<=0 || pid!=Shell())throw new InvalidOperationException("Waiting for Windows Explorer.");
        string path=Extract();
        using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
        using(var sha=SHA256.Create()){
            if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","")!=Build.AdapterHash)
                throw new InvalidDataException("IceBar runtime mismatch. See the recovery guide.");
            int hr=unchecked((int)0x80070490);
            for(int n=1;n<=12 && pid==Owner(Primary);n++){
                string endpoint="VisualDiagConnection"+n;
                var t=new Thread(new ThreadStart(delegate{
                    try{hr=InitializeXamlDiagnosticsEx(endpoint,pid,null,path,client,null);}
                    catch(Exception ex){hr=Marshal.GetHRForException(ex);}
                }));
                t.IsBackground=true;t.Start();t.Join();
                if(hr>=0 || hr==unchecked((int)0x80070005))break;
            }
            return hr;
        }
    }
    static bool Set(int pid,IntPtr h,Mode mode,int expected){
        if(Owner(h)!=pid)return false;
        IntPtr result;
        using(var self=Process.GetCurrentProcess()){
            return SendMessageTimeout(h,0x8000+721,(IntPtr)(int)mode,(IntPtr)self.Id,0x22,1200,out result)!=IntPtr.Zero
                && result==(IntPtr)expected;
        }
    }
    internal static int Apply(int pid,Mode mode){
        if(pid<=0 || pid!=Owner(Primary))return 0;
        var fills=Surfaces(pid,"Fill");
        var lines=Surfaces(pid,"Line");
        bool ok=true;
        foreach(var h in fills)ok&=Set(pid,h,mode,1);
        foreach(var h in lines)ok&=Set(pid,h,fills.Count==0?Mode.Normal:mode,2);
        if(!ok && mode!=Mode.Normal)Apply(pid,Mode.Normal);
        return ok?fills.Count:-1;
    }
}
}
