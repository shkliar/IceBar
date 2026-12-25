// Integration test for the compiled app. Run on an interactive desktop with IceBar closed.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
class TrayCheck {
    [StructLayout(LayoutKind.Sequential)]struct Identity {
        public int Size;
        public IntPtr Handle;
        public int Id;
        public Guid Guid;
    }
    [DllImport("shell32.dll")]static extern int Shell_NotifyIconGetRect(ref Identity id,out Rectangle bounds);
    static void Pump(int ms){
        var timer=Stopwatch.StartNew();
        do{Application.DoEvents();Thread.Sleep(15);}while(timer.ElapsedMilliseconds<ms);
    }
    static void Require(bool test,string name){
        if(!test)throw new Exception("Failed: "+name);
        Console.WriteLine("PASS "+name);
    }
    static object Field(object o,string name){return o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);}
    static void Invoke(object o,string name,params object[] args){
        o.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,args);
    }
    [STAThread] static int Main(string[] args){
        if(args.Length!=1||Process.GetProcessesByName("IceBar").Length>0)return 2;
        Application.EnableVisualStyles();
        var assembly=Assembly.LoadFrom(args[0]);
        var type=assembly.GetType("IceBar.MainWindow",true);
        using(var f=(Form)Activator.CreateInstance(type,true)){
            string previous=null;
            try{
                Invoke(f,"Open");Invoke(f,"Begin");Pump(2600);
                var tray=(NotifyIcon)Field(f,"tray");
                var menu=tray.ContextMenuStrip;
                var id=new Identity{Size=Marshal.SizeOf(typeof(Identity)),
                    Handle=((NativeWindow)Field(tray,"window")).Handle,Id=(int)Field(tray,"id")};
                Rectangle bounds;
                int hr=Shell_NotifyIconGetRect(ref id,out bounds);
                Console.WriteLine("Shell_NotifyIconGetRect returned 0x{0:X8}",hr);
                Require(tray.Visible && hr>=0,"Shell registration");
                previous=Field(f,"active").ToString();
                f.Close();Pump(150);
                Require(!f.Visible && !f.IsDisposed && previous==Field(f,"active").ToString(),"X hides and retains mode");
                Invoke(tray,"OnMouseClick",new MouseEventArgs(MouseButtons.Left,1,0,0,0));Pump(100);
                Require(f.Visible,"left-click callback restores");
                f.Hide();menu.Show(new Point(f.Left+20,f.Top+20));Pump(200);
                Require(menu.Visible,"show native tray icon's context menu");
                menu.Close();
                foreach(string label in new[]{"Open IceBar","Clear","Blur","Acrylic","Normal","Settings",previous}){
                    ToolStripItem match=null;
                    foreach(ToolStripItem item in menu.Items)if(item.Text==label)match=item;
                    Require(match!=null,"menu contains "+label);
                    match.PerformClick();Pump(280);
                    if(label=="Open IceBar")Require(f.Visible,"Open");
                    else if(label=="Settings")Require(((Panel)Field(f,"settings")).Visible,"Settings");
                    else Require(Field(f,"active").ToString()==label,"mode "+label);
                }
                menu.Items[menu.Items.Count-1].PerformClick();
                Require(f.IsDisposed && Shell_NotifyIconGetRect(ref id,out bounds)<0,"Exit unregisters tray icon");
                return 0;
            }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
            finally{if(!f.IsDisposed)Invoke(f,"Stop");}
        }
    }
}
