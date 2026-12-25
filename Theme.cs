using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace IceBar {
internal static class Theme {
    internal static readonly Color Bg=Color.FromArgb(23,26,32), Card=Color.FromArgb(34,38,46),
        Highlight=Color.FromArgb(39,59,75), Ice=Color.FromArgb(149,220,255),
        Muted=Color.FromArgb(173,185,201), Text=Color.FromArgb(242,246,252);
    internal static Font Face(float px,bool bold){
        return new Font("Segoe UI Variable Text",px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
    }
    internal static GraphicsPath Rounded(RectangleF r,float rad){
        var p=new GraphicsPath();
        float d=rad*2;
        p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
        p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);
        p.CloseFigure();return p;
    }
    internal static void Write(Graphics g,string text,Font font,Color color,Rectangle r){
        TextRenderer.DrawText(g,text,font,r,color,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|
            TextFormatFlags.SingleLine|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
    }
}
internal sealed class Tile:Button {
    readonly string subtitle,mark;
    readonly float scale;
    readonly Timer animation=new Timer();
    bool hot,chosen;
    int glow;
    internal bool Selected {get{return chosen;} set{chosen=value;AccessibleDescription=subtitle+(value?" (selected)":"");Invalidate();}}
    internal Tile(string text,string detail,string icon,float dpi,EventHandler click){
        scale=dpi;Text=AccessibleName=text;subtitle=detail;mark=icon;
        AccessibleDescription=detail;Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;
        TabStop=true;UseVisualStyleBackColor=false;
        SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
        Click+=click;
        animation.Interval=16;
        animation.Tick+=delegate{
            glow=Math.Min(30,Math.Max(0,glow+(hot?5:-5)));
            if(glow==30||glow==0)animation.Stop();
            Invalidate();
        };
    }
    protected override void Dispose(bool disposing){if(disposing)animation.Dispose();base.Dispose(disposing);}
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hot=true;animation.Start();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=false;animation.Start();}
    int D(float n){return (int)Math.Round(n*scale);}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Theme.Bg);g.SmoothingMode=SmoothingMode.AntiAlias;
        bool row=subtitle!=null;
        Color fg=chosen?Theme.Ice:Theme.Text;
        using(var outline=Theme.Rounded(new RectangleF(1,1,Width-3,Height-3),D(10)))
        using(var fill=new SolidBrush(chosen?Theme.Highlight:Theme.Card))
        using(var border=new Pen(Focused&&ShowFocusCues?Color.White:chosen?Theme.Ice:Color.FromArgb(51,57,66),Math.Max(1,scale)))
        using(var shine=new SolidBrush(Color.FromArgb(glow,Theme.Ice))){
            g.FillPath(fill,outline);g.FillPath(shine,outline);g.DrawPath(border,outline);
        }
        if(mark=="blur"){
            for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++){
                int d=x*x+y*y;
                if(d>5)continue;
                using(var dot=new SolidBrush(Color.FromArgb(255-d*30,chosen?Theme.Ice:Theme.Muted))){
                    float r=scale*(1.8f-d*.14f);
                    g.FillEllipse(dot,D(30+x*4)-r,Height/2+D(y*4)-r,r*2,r*2);
                }
            }
        }else if(mark!=null)using(var font=new Font("Segoe Fluent Icons",D(row?21:17),FontStyle.Regular,GraphicsUnit.Pixel))
            TextRenderer.DrawText(g,mark,font,row?new Rectangle(D(10),0,D(40),Height):ClientRectangle,
                chosen?Theme.Ice:Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
        using(var font=Theme.Face(D(row?15:14),true)){
            if(row){
                Theme.Write(g,Text,font,fg,new Rectangle(D(55),D(10),Width-D(100),D(21)));
                using(var small=Theme.Face(D(12.5f),false))
                    Theme.Write(g,subtitle,small,Theme.Muted,new Rectangle(D(55),D(32),Width-D(95),D(20)));
                int x=Width-D(26),y=Height/2,r=D(8);
                using(var p=new Pen(chosen?Theme.Ice:Color.FromArgb(117,130,145),chosen?D(2):Math.Max(1,scale)))
                    g.DrawEllipse(p,x-r,y-r,r*2,r*2);
                if(chosen)using(var b=new SolidBrush(Theme.Ice))g.FillEllipse(b,x-D(4),y-D(4),2*D(4),2*D(4));
            } else if(mark==null)TextRenderer.DrawText(g,Text,font,ClientRectangle,fg,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
    }
}
internal sealed class MenuColors:ProfessionalColorTable {
    public override Color ToolStripDropDownBackground {get{return Theme.Card;}}
    public override Color ImageMarginGradientBegin {get{return Theme.Card;}}
    public override Color ImageMarginGradientMiddle {get{return Theme.Card;}}
    public override Color ImageMarginGradientEnd {get{return Theme.Card;}}
    public override Color MenuBorder {get{return Color.FromArgb(69,77,90);}}
    public override Color MenuItemBorder {get{return Theme.Highlight;}}
    public override Color MenuItemSelected {get{return Theme.Highlight;}}
    public override Color SeparatorDark {get{return Color.FromArgb(68,74,85);}}
    public override Color SeparatorLight {get{return Theme.Card;}}
    public override Color CheckBackground {get{return Theme.Ice;}}
}
}
