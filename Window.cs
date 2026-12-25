using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
namespace IceBar {
internal sealed class MainWindow:Form {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int attr,ref int v,int length);
    readonly int created=RegisterWindowMessage("TaskbarCreated");
    readonly NotifyIcon tray=new NotifyIcon();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly List<RegisteredWaitHandle> listeners=new List<RegisteredWaitHandle>();
    readonly EventWaitHandle shapes=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\IceBar.BrushChanged.2");
    readonly System.Windows.Forms.Timer pending=new System.Windows.Forms.Timer();
    readonly Mode[] modes={Mode.Clear,Mode.Blur,Mode.Acrylic,Mode.Normal};
    readonly Tile[] choices=new Tile[4];
    readonly ToolStripMenuItem[] items=new ToolStripMenuItem[4];
    readonly float scale;
    readonly Label heading,status;
    readonly Tile gear,start,back;
    readonly Panel settings;
    bool quitting,stopped,connecting,started;
    int shell,attempts,attached;
    Mode requested,active;
    int lastShell;
    DateTime lastRestart;
    bool paused;

    internal MainWindow(){
        Text="IceBar 2.0 Beta";BackColor=Theme.Bg;ForeColor=Theme.Text;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.None;
        using(var g=Graphics.FromHwnd(IntPtr.Zero))
            scale=Math.Min(g.DpiX/96f,Math.Max(.8f,(Screen.PrimaryScreen.WorkingArea.Height-54)/484f));
        ClientSize=new Size(D(414),D(484));
        heading=LabelAt(this,"Appearance",24,17,310,36,24,true,Theme.Text);
        gear=ButtonAt(this,"Settings",null,"\uE713",351,16,39,38,delegate{Page(true);});
        status=LabelAt(this,"Connecting to Windows Explorer\u2026",25,59,370,30,13,false,Theme.Muted);
        status.AccessibleRole=AccessibleRole.StatusBar;
        string[] text={"Show what\u2019s behind the taskbar","Soften the live background","Add a graphite tint to the blur","Use the Windows default"};
        string[] marks={"\uE91B","blur","\uE81E","\uE737"};
        menu.ForeColor=Theme.Text;menu.BackColor=Theme.Card;
        menu.Renderer=new ToolStripProfessionalRenderer(new MenuColors());
        menu.Items.Add("Open IceBar",null,delegate{Open();});
        menu.Items.Add(new ToolStripSeparator());
        for(int i=0;i<modes.Length;i++){
            Mode mode=modes[i];
            EventHandler set=delegate{Choose(mode);};
            choices[i]=ButtonAt(this,mode.ToString(),text[i],marks[i],22,98+i*74,370,66,set);
            items[i]=(ToolStripMenuItem)menu.Items.Add(mode.ToString(),null,set);
        }
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Settings",null,delegate{Open();Page(true);});
        menu.Items.Add("Exit",null,delegate{Quit();});
        foreach(ToolStripItem item in menu.Items)if(!(item is ToolStripSeparator))item.Padding=new Padding(5,5,12,5);
        ButtonAt(this,"Hide in tray",null,null,22,416,242,44,delegate{Hide();});
        ButtonAt(this,"Exit",null,null,274,416,118,44,delegate{Quit();});
        settings=new Panel{Bounds=Box(0,90,414,310),Visible=false,BackColor=Theme.Bg};
        Controls.Add(settings);
        start=ButtonAt(settings,"Launch at Windows startup","Start in the tray when you sign in","\uE7E8",22,8,370,66,delegate{
            try{Options.Startup=!Options.Startup;start.Selected=Options.Startup;StartupText();}
            catch(Exception ex){Note(ex.Message,true);}
        });
        LabelAt(settings,"Notification area",25,100,360,28,16,true,Theme.Text);
        LabelAt(settings,"Closing this window keeps IceBar running.\r\nClick its tray icon to reopen it, or right-click\r\nfor appearance options and Exit.",25,132,365,76,14,false,Theme.Muted);
        LabelAt(settings,"Exit restores the Windows background.\r\nYour selection returns on the next launch.",25,224,360,56,14,false,Theme.Muted);
        back=ButtonAt(this,"Back",null,"\uE72B",351,16,39,38,delegate{Page(false);});
        back.Visible=false;
        KeyPreview=true;
        KeyDown+=delegate(object sender,KeyEventArgs e){
            if(e.KeyCode==Keys.Escape){if(settings.Visible)Page(false);else Hide();e.Handled=true;}
        };
        int dark=1;DwmSetWindowAttribute(Handle,20,ref dark,4);
        int round=2;DwmSetWindowAttribute(Handle,33,ref round,4);
        tray.Icon=Icon;tray.ContextMenuStrip=menu;tray.Text="IceBar";
        tray.MouseClick+=TrayClick;tray.Visible=true;
        pending.Tick+=delegate{pending.Stop();RefreshEffect();};
        Listen(shapes,delegate{if(requested!=Mode.Normal)Schedule(160,false);});
    }
    int D(int n){return (int)Math.Round(scale*n);}
    Rectangle Box(int x,int y,int w,int h){return new Rectangle(D(x),D(y),D(w),D(h));}
    Tile ButtonAt(Control parent,string text,string sub,string mark,int x,int y,int w,int h,EventHandler click){
        var tile=new Tile(text,sub,mark,scale,click){Bounds=Box(x,y,w,h)};
        parent.Controls.Add(tile);return tile;
    }
    Label LabelAt(Control parent,string text,int x,int y,int w,int h,int px,bool bold,Color color){
        var label=new Label{Text=text,Bounds=Box(x,y,w,h),Font=Theme.Face(D(px),bold),
            TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,ForeColor=color};
        parent.Controls.Add(label);return label;
    }
    void TrayClick(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left)Open();}
    void Page(bool show){
        settings.Visible=back.Visible=show;
        foreach(var tile in choices)tile.Visible=!show;
        gear.Visible=!show;
        heading.Text=show?"Settings":"Appearance";
        if(show){settings.BringToFront();start.Selected=Options.Startup;StartupText();start.Focus();}
        else {Note(Description(),false);gear.Focus();}
    }
    void StartupText(){Note("Launch at sign-in is "+(start.Selected?"on.":"off."),false);}
    void Note(string message,bool error){
        status.Text=message;status.ForeColor=error?Color.FromArgb(255,196,151):Theme.Muted;
    }
    string Description(){return active==Mode.Normal?"Windows controls the taskbar background.":active+" is active. Close to keep it in the tray.";}
    void ShowActive(Mode mode){
        active=mode;
        tray.Text="IceBar  \u00b7  "+mode;
        for(int i=0;i<modes.Length;i++)items[i].Checked=choices[i].Selected=modes[i]==mode;
        if(!settings.Visible)Note(Description(),false);
    }
    internal void Open(){
        if(stopped||quitting)return;
        if(!Screen.FromRectangle(Bounds).WorkingArea.IntersectsWith(Bounds))CenterToScreen();
        Show();WindowState=FormWindowState.Normal;BringToFront();Activate();
    }
    internal void Listen(WaitHandle signal,Action action){
        listeners.Add(ThreadPool.RegisterWaitForSingleObject(signal,delegate{
            Dispatch(action);
        },null,Timeout.Infinite,false));
    }
    void Dispatch(Action a){
        try{if(!stopped)BeginInvoke(new Action(delegate{if(!stopped)a();}));}catch(InvalidOperationException){}
    }
    internal void Begin(){
        started=true;requested=Options.Read();Schedule(100,true);
    }
    internal void Reset(){
        try{Options.Startup=false;}catch(Exception ex){Note(ex.Message,true);}
        Page(false);Choose(Mode.Normal);Open();
    }
    void Choose(Mode mode){
        if(settings.Visible)Page(false);
        paused=false;requested=mode;attempts=0;pending.Stop();
        RefreshEffect();
    }
    void Schedule(int milliseconds,bool restart){
        if(!started||stopped)return;
        if(restart)attempts=0;
        pending.Stop();pending.Interval=milliseconds;pending.Start();
    }
    void Retry(string detail){
        if(++attempts>10){
            if(shell!=0)Explorer.Apply(shell,Mode.Normal);
            ShowActive(Mode.Normal);Note(detail,true);tray.Text="IceBar  \u00b7  "+detail.Substring(0,Math.Min(detail.Length,42));
            return;
        }
        Note("Waiting for the Windows taskbar\u2026",false);
        Schedule(Math.Min(3000,220*attempts),false);
    }
    void RefreshEffect(){
        if(stopped||paused)return;
        try{
            shell=Explorer.Shell();
            if(shell==0){Retry("Explorer is unavailable. Select a mode to retry.");return;}
            if(lastShell!=0 && shell!=lastShell && requested!=Mode.Normal){
                var now=DateTime.UtcNow;
                if(now-lastRestart<TimeSpan.FromSeconds(60)){
                    paused=true;lastShell=shell;
                    ShowActive(Mode.Normal);
                    Note("Explorer restarted twice. Choose a mode to retry.",true);
                    return;
                }
                lastRestart=now;
            }
            lastShell=shell;
            if(requested!=Mode.Normal && Explorer.Surfaces(shell,"Fill").Count==0){
                if(connecting)return;
                if(attached==shell){Retry("No compatible XAML taskbar found.");return;}
                int pid=shell;
                connecting=true;
                Note("Connecting to Windows Explorer\u2026",false);
                ThreadPool.QueueUserWorkItem(delegate{
                    int hr=-1;string error=null;
                    try{hr=Explorer.Attach(pid);}
                    catch(Exception ex){error=ex.Message;}
                    Dispatch(delegate{
                        connecting=false;
                        if(hr>=0)attached=pid;
                        if(requested==Mode.Normal)return;
                        if(error!=null){ShowActive(Mode.Normal);Note(error,true);}
                        else if(hr<0)Retry("Connection failed (0x"+hr.ToString("X8")+").");
                        else Schedule(200,false);
                    });
                });
                return;
            }
            int count=Explorer.Apply(shell,requested);
            if(count<0){Retry("Could not confirm the change. Choose Normal.");return;}
            if(count==0 && requested!=Mode.Normal){Retry("No compatible Windows taskbar found.");return;}
            attempts=0;ShowActive(requested);
            try{if(Options.Read()!=requested)Options.Save(requested);}
            catch{Note("Applied, but Windows could not save this choice.",true);}
        }catch(Exception ex){Retry(ex.Message);}
    }
    protected override void WndProc(ref Message m){
        base.WndProc(ref m);
        if(!started||stopped)return;
        if(m.Msg==created || m.Msg==0x007E || m.Msg==0x031A || m.Msg==0x001A ||
           (m.Msg==0x218 && (m.WParam.ToInt64()==18 || m.WParam.ToInt64()==7))){
            Schedule(m.Msg==created?1400:650,true);
        }
    }
    internal void Quit(){if(quitting)return;quitting=true;Close();Stop();Application.ExitThread();}
    protected override void OnFormClosing(FormClosingEventArgs args){
        if(!quitting && !stopped && args.CloseReason==CloseReason.UserClosing){
            args.Cancel=true;Hide();
        }else Stop();
        base.OnFormClosing(args);
    }
    internal void Stop(){
        if(stopped)return;stopped=true;
        pending.Dispose();
        foreach(var listener in listeners)listener.Unregister(null);
        shapes.Dispose();
        try{if(shell!=0)Explorer.Apply(shell,Mode.Normal);}
        finally{tray.Visible=false;tray.Dispose();menu.Dispose();}
    }
}
}
