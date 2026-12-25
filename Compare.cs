using System;
using System.Drawing;
class Compare {
    static int Main(){
        using(var na=new Bitmap("NormalA.png"))
        using(var nb=new Bitmap("NormalB.png"))
        using(var ca=new Bitmap("ClearA.png"))
        using(var cb=new Bitmap("ClearB.png"))
        using(var restore=new Bitmap("Restore.png"))
        using(var blur=new Bitmap("BlurA.png"))
        using(var acrylic=new Bitmap("AcrylicA.png")){
            int unchanged=0,stable=0,opaque=0,restored=0,stableAll=0,exact=0,near=0,examined=0;
            for(int y=4;y<ca.Height-4;y++)for(int x=4;x<ca.Width-4;x++){
                int n=na.GetPixel(x,y).ToArgb(),m=nb.GetPixel(x,y).ToArgb();
                Color c=ca.GetPixel(x,y),d=cb.GetPixel(x,y);
                int p=c.ToArgb(),q=d.ToArgb();
                examined++;
                if(n==restore.GetPixel(x,y).ToArgb())restored++;
                if(p==q){
                    stable++;
                    if(n==m)opaque++;
                    if(n==m && n==p){
                        unchanged++;
                        if(blur.GetPixel(x,y).ToArgb()==p && acrylic.GetPixel(x,y).ToArgb()==p)stableAll++;
                    }
                }
                Color warm=c.R>d.R?c:d,cool=c.R>d.R?d:c;
                int diff=Math.Max(Miss(warm,234,142,46),Miss(cool,16,85,178));
                if(diff==0)exact++;
                if(diff<=8)near++;
            }
            Console.WriteLine("Interior {0} pixels, background exact for both colors {1}, within 8 levels {2}",examined,exact,near);
            Console.WriteLine("Identical between Clear captures {0}, stable in each pair {1}, identical across all four {2}, also identical in frosted modes {3}",stable,opaque,unchanged,stableAll);
            Console.WriteLine("Restored vs Normal exact matches {0}/{1}",restored,examined);
            return exact>1000 && unchanged>250 && restored>examined/2?0:1;
        }
    }
    static int Miss(Color c,int r,int g,int b){return Math.Max(Math.Abs(c.R-r),Math.Max(Math.Abs(c.G-g),Math.Abs(c.B-b)));}
}
