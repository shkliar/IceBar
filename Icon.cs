using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
class IconMaker {
    static byte[] Frame(int n){
        using(var bmp=new Bitmap(n,n))
        using(var g=Graphics.FromImage(bmp))
        using(var stream=new MemoryStream()){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.ScaleTransform(n/64f,n/64f);
            using(var edge=new Pen(Color.FromArgb(64,159,234),6f))
            using(var face=new LinearGradientBrush(new Point(12,6),new Point(49,45),
                Color.FromArgb(227,253,255),Color.FromArgb(91,188,255))){
                edge.StartCap=edge.EndCap=LineCap.Round;
                g.DrawLine(edge,9,54,55,54);
                g.FillPolygon(face,new Point[]{new Point(4,44),new Point(28,7),new Point(36,19),new Point(20,44)});
                g.FillPolygon(face,new Point[]{new Point(26,44),new Point(43,19),new Point(60,44)});
                using(var shade=new SolidBrush(Color.FromArgb(75,144,239)))
                    g.FillPolygon(shade,new Point[]{new Point(43,19),new Point(60,44),new Point(43,39)});
            }
            bmp.Save(stream,System.Drawing.Imaging.ImageFormat.Png);
            return stream.ToArray();
        }
    }
    static void Main(string[] args){
        using(var hash=System.Security.Cryptography.SHA256.Create()){
            string hex=BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(args[1]))).Replace("-","");
            File.WriteAllText(args[2],"namespace IceBar { internal class Build { internal const string AdapterHash=\""+hex+"\"; } }");
        }
        int[] sizes={16,20,24,32,40,48,64,128,256};
        using(var f=new BinaryWriter(File.Create(args[0]))){
            f.Write((ushort)0);f.Write((ushort)1);f.Write((ushort)sizes.Length);
            byte[][] frames=Array.ConvertAll(sizes,Frame);
            int offset=6+16*sizes.Length;
            for(int i=0;i<sizes.Length;i++){
                f.Write((byte)sizes[i]);f.Write((byte)sizes[i]);f.Write((ushort)0);
                f.Write((ushort)1);f.Write((ushort)32);f.Write(frames[i].Length);f.Write(offset);
                offset+=frames[i].Length;
            }
            foreach(var frame in frames)f.Write(frame);
        }
    }
}
