using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace IceBar {
internal class LiveCheck : Form {
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr w,out Rectangle r);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
    [DllImport("dwmapi.dll")] static extern int DwmFlush();
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int hgt,uint flags);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetStyle(IntPtr h,int key);
    bool reverse;
    Rectangle taskbar;
    static readonly Color a=Color.FromArgb(16,85,178),b=Color.FromArgb(234,142,46);
    protected override void OnPaint(PaintEventArgs e){
        using(var blue=new SolidBrush(reverse?b:a))
        using(var gold=new SolidBrush(reverse?a:b))
            for(int x=0;x<Width;x+=128)
            for(int y=0;y<Height;y+=128)
                e.Graphics.FillRectangle(((x+y)/128)%2==0?blue:gold,x,y,128,128);
    }
    static void Delay(int ms){
        DateTime until=DateTime.UtcNow.AddMilliseconds(ms);
        do{Application.DoEvents();Thread.Sleep(20);}while(DateTime.UtcNow<until);
        DwmFlush();
    }
    Bitmap Measure(string id,bool flip){
        reverse=flip;Refresh();Delay(650);
        Bitmap bm=new Bitmap(taskbar.Width,taskbar.Height,PixelFormat.Format24bppRgb);
        using(var g=Graphics.FromImage(bm))g.CopyFromScreen(taskbar.Left,taskbar.Top,0,0,taskbar.Size);
        bm.Save(id+".png",ImageFormat.Png);
        int exact=0;
        for(int x=0;x<bm.Width;x++)for(int y=0;y<bm.Height;y++)
            if(bm.GetPixel(x,y).ToArgb()==(((((x+taskbar.Left-Left)/128+(y+taskbar.Top-Top)/128)%2)==0)^flip?a:b).ToArgb())exact++;
        Console.WriteLine("{0}: {1}/{2} exact background pixels",id,exact,bm.Width*bm.Height);
        return bm;
    }
    static int CheckPair(Bitmap first, Bitmap second){
        int fixedPixels=0,direct=0;
        for(int y=4;y<first.Height-4;y++)for(int x=4;x<first.Width-4;x++){
            int p=first.GetPixel(x,y).ToArgb(),q=second.GetPixel(x,y).ToArgb();
            if(p==q)fixedPixels++;
            if((p==a.ToArgb() && q==b.ToArgb()) || (p==b.ToArgb() && q==a.ToArgb()))direct++;
        }
        Console.WriteLine("Interior pixels unchanged {0}, both source colors exact {1}",fixedPixels,direct);
        if(fixedPixels<120){Console.Error.WriteLine("Insufficient stable foreground. Discard this capture.");return -1;}
        return direct;
    }
    // The test operator clicks a button above the taskbar. Hiding that
    // button leaves the pointer resting on Explorer. No synthesized input.
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint flag);
    bool Hover(){
        using(var prompt=new Form())
        using(var button=new Button()){
            prompt.Text="IceBar hover check";
            prompt.FormBorderStyle=FormBorderStyle.None;
            prompt.TopMost=true;
            prompt.StartPosition=FormStartPosition.Manual;
            bool vertical=taskbar.Height>taskbar.Width;
            prompt.Bounds=new Rectangle(taskbar.Left,taskbar.Top+(vertical?68:0),200,vertical?60:taskbar.Height);
            button.Text="Test";
            button.Bounds=new Rectangle(0,0,Math.Min(60,taskbar.Width),prompt.Height);
            prompt.Controls.Add(button);
            var label=new Label{Text="Click Test to check\r\ntaskbar hover",Bounds=new Rectangle(66,0,130,prompt.Height),
                TextAlign=ContentAlignment.MiddleLeft};
            prompt.Controls.Add(label);
            button.Click+=delegate{prompt.Hide();};
            prompt.Show();var clock=System.Diagnostics.Stopwatch.StartNew();
            while(prompt.Visible && clock.ElapsedMilliseconds<45000)Delay(50);
            if(prompt.Visible)return false;
            Delay(350);
            for(int i=0;i<3;i++){
                Point p=Cursor.Position;
                IntPtr root=GetAncestor(WindowFromPoint(p),2);
                Console.WriteLine("Over taskbar {0}, Explorer owner {1}",taskbar.Contains(p),Explorer.Owner(root)==Explorer.Shell());
                if(!taskbar.Contains(p)||Explorer.Owner(root)!=Explorer.Shell())return false;
                using(Measure("Hover"+i,i%2==1)){}
            }
            return true;
        }
    }
    [STAThread] static int Main(string[] args){
        SetProcessDpiAwarenessContext((IntPtr)(-4));
        int pid=Explorer.Shell();
        Console.WriteLine("Shell {0}, OS {1}",pid,Environment.OSVersion.Version);
        if(pid==0)return 2;
        bool hover=args.Length==1 && args[0]=="hover";
        bool observe=hover || (args.Length==1 && args[0]=="observe");
        if(!observe && System.Diagnostics.Process.GetProcessesByName("IceBar").Length>0){
            Console.Error.WriteLine("Exit IceBar before running the mode cycle.");return 6;
        }
        if(!observe && Explorer.Surfaces(pid,"Fill").Count==0){
            int hr=Explorer.Attach(pid);
            Console.WriteLine("Diagnostics 0x{0:X8}",hr);
            for(int n=0; n<60 && Explorer.Surfaces(pid,"Fill").Count==0;n++)Thread.Sleep(100);
        }
        Console.WriteLine("Fill {0}, line {1}",Explorer.Surfaces(pid,"Fill").Count,Explorer.Surfaces(pid,"Line").Count);
        if(!observe && Explorer.Surfaces(pid,"Fill").Count==0)return 3;
        Rectangle r;
        if(!GetWindowRect(Explorer.Primary,out r))return 4;
        using(var f=new LiveCheck()){
            f.FormBorderStyle=FormBorderStyle.None;
            f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;
            Rectangle region=Rectangle.FromLTRB(r.Left,r.Top,r.Width,r.Height);
            f.taskbar=region;
            Rectangle target=region;
            if(target.Height>target.Width)target.Inflate(64,0);
            else target.Inflate(0,64);
            f.Bounds=target;
            Console.WriteLine(f.taskbar);
            Console.WriteLine("Taskbar EXSTYLE {0:X8}",GetStyle(Explorer.Primary,-20));
            f.Show();
            SetWindowPos(f.Handle,Explorer.Primary,target.Left,target.Top,target.Width,target.Height,0x10);
            Delay(500);Console.WriteLine("Test window {0}",f.Bounds);
            if(hover)return f.Hover()?0:7;
            if(observe){
                using(var first=f.Measure("ObservedA",false))
                using(var second=f.Measure("ObservedB",true))
                    return CheckPair(first,second)<0?5:0;
            }
            try{
                foreach(Mode m in args.Length==0?new[]{Mode.Normal,Mode.Clear,Mode.Blur,Mode.Acrylic}:Array.ConvertAll(args,delegate(string key){return (Mode)Enum.Parse(typeof(Mode),key);})){
                    if(Explorer.Apply(pid,m)<1)throw new InvalidOperationException("Brush was not acknowledged.");
                    Console.WriteLine("{0} acknowledged",m);
                    Delay(400);
                    using(var first=f.Measure(m+"A",false))
                    using(var second=f.Measure(m+"B",true)){
                        int direct=CheckPair(first,second);
                        if(direct<0 || (m==Mode.Clear && direct<1000))return 5;
                    }
                }
            }finally{
                int restored=Explorer.Apply(pid,Mode.Normal);
                Console.WriteLine("Restored: {0}",restored);
                if(restored<1)throw new InvalidOperationException("Restore was not acknowledged.");
                using(f.Measure("Restore",false)){}
            }
        }
        return 0;
    }
}
}
