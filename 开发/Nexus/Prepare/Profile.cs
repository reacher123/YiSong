using System.Drawing;
using System.Drawing.Drawing2D;
using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;

partial class Launcher {
    static string donor,project;
    static void Main(string[] args){
        try{Prepare(args);}
        catch(Exception e){Console.Error.WriteLine(e.Message);Environment.ExitCode=1;}
    }
    static void Prepare(string[] args){
        if(args.Length==2 && args[0]=="glyph"){
            using(var img=new Bitmap(304,306))
            using(var g=Graphics.FromImage(img))
            using(var path=new GraphicsPath())
            using(var m=new Matrix())
            using(var brush=new SolidBrush(Color.FromArgb(255,255,207,67))){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                var family=FontFamily.Families.OrderBy(x=>x.Name=="SimSun"||x.Name=="宋体"?0:1)
                    .FirstOrDefault(x=>new[]{"SimSun","宋体","Microsoft YaHei","Microsoft YaHei UI"}.Contains(x.Name))??FontFamily.GenericSerif;
                path.AddString("羿",family,1,300,PointF.Empty,StringFormat.GenericTypographic);
                var r=path.GetBounds();m.Translate(14,16);m.Scale(270/r.Width,270/r.Height);m.Translate(-r.X,-r.Y);path.Transform(m);
                foreach(int i in new[]{19,14,9,5,2})using(var pen=new Pen(Color.FromArgb(18,255,201,63),i)){
                    pen.LineJoin=LineJoin.Round;g.DrawPath(pen,path);
                }
                g.FillPath(brush,path);img.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);
            }
            return;
        }
        project=AppDomain.CurrentDomain.BaseDirectory;
        donor=args[0];
        bool owned;
        using(var gate=new Mutex(true,@"Local\NineWeave_Native",out owned)){
            if(!owned)throw new InvalidOperationException("Preparation is already running.");
            var cache=PrepCache(args[2],args[1]);
            File.WriteAllText(Path.Combine(project,"result.txt"),cache,Encoding.UTF8);
        }
    }
}
