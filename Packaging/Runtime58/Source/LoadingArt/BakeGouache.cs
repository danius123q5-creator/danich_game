// Offline only. Build with the .NET Framework C# compiler and System.Drawing.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

internal sealed class BakeGouache
{
    const int W=960, H=540;
    readonly byte[] source, canvas;
    readonly byte[] paper;
    readonly Random random;

    static int Limit(int x,int max) { return Math.Min(max,Math.Max(0,x)); }
    static int Pixel(int x,int y) { return 3*(Limit(y,H-1)*W+Limit(x,W-1)); }
    static byte Byte(double x) { return (byte)Limit((int)Math.Round(x),255); }

    static byte[] ReadPixels(string name,int width,int height)
    {
        using(var file=new Bitmap(name))
        using(var scaled=new Bitmap(width,height,PixelFormat.Format24bppRgb))
        {
            using(var g=Graphics.FromImage(scaled)) {
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.DrawImage(file,new Rectangle(0,0,width,height));
            }
            var bits=scaled.LockBits(new Rectangle(0,0,width,height),ImageLockMode.ReadOnly,scaled.PixelFormat);
            var result=new byte[width*height*3];
            Marshal.Copy(bits.Scan0,result,0,result.Length);scaled.UnlockBits(bits);return result;
        }
    }

    BakeGouache(string shot,byte[] medium,int seed)
    {
        source=ReadPixels(shot,W,H);paper=medium;random=new Random(seed);
        // Warm light and cooler mixtures in the shadows of the original photograph.
        for(int i=0;i<source.Length;i+=3) {
            double y=(source[i]*.11+source[i+1]*.59+source[i+2]*.30)/255.0;
            double v=255*(.035+.94*Math.Pow(y,.94)),warm=(y-.42)*24;
            for(int c=0;c<3;c++)
                source[i+c]=Byte(v+1.07*(source[i+c]-255*y)+(c-1)*warm);
        }
        canvas=(byte[])source.Clone();
    }
    int Luma(int x,int y) {
        int i=Pixel(x,y);return (source[i]+5*source[i+1]+2*source[i+2])/8;
    }
    void Stroke(int x,int y,int radius,bool detail)
    {
        int at=Pixel(x,y),stride=Math.Max(1,radius/3);
        double xx=0,yy=0,xy=0;
        for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++) {
            int sx=x+i*stride,sy=y+j*stride;
            int gx=Luma(sx+stride,sy)-Luma(sx-stride,sy);
            int gy=Luma(sx,sy+stride)-Luma(sx,sy-stride);
            xx+=gx*gx;yy+=gy*gy;xy+=gx*gy;
        }
        if(detail && xx+yy<550 && random.NextDouble()>.14)return;
        double angle=xx+yy>300 ? .5*Math.Atan2(2*xy,xx-yy)+Math.PI/2 :
            -.4+.47*Math.Sin(x*.013+y*.009)+.3*Math.Cos(y*.022);
        angle+=(random.NextDouble()-.5)*.52;
        double cs=Math.Cos(angle),sn=Math.Sin(angle);
        double len=radius*(1+.65*random.NextDouble()),wid=radius*(.29+.18*random.NextDouble());
        double phase=random.NextDouble()*6.28, pigment=(random.NextDouble()-.5)*(detail?13:30);
        double tint=(random.NextDouble()-.5)*(detail?5:12);
        int bx=(int)Math.Ceiling(Math.Abs(cs)*len+Math.Abs(sn)*wid*1.3);
        int by=(int)Math.Ceiling(Math.Abs(sn)*len+Math.Abs(cs)*wid*1.3);
        for(int py=Math.Max(0,y-by);py<=Math.Min(H-1,y+by);py++)
        for(int px=Math.Max(0,x-bx);px<=Math.Min(W-1,x+bx);px++) {
            double a=((px-x)*cs+(py-y)*sn)/len;
            double t=(-(px-x)*sn+(py-y)*cs)/wid;
            double edge=1-a*a-t*t*(1+.15*Math.Sin(6*a+phase));
            if(edge<=0)continue;
            int p=(py*W+px)*3;
            int difference=Math.Max(Math.Abs(source[p]-source[at]),Math.Max(Math.Abs(source[p+1]-source[at+1]),Math.Abs(source[p+2]-source[at+2])));
            // Stop the bristles at silhouette and material boundaries, preserving pipes, wires and faces.
            double binding=Math.Max(0,1-difference/(detail?65.0:82.0));
            if(detail && Math.Abs(px-x)+Math.Abs(py-y)<=2)binding=Math.Max(binding,.16);
            double coverage=Math.Min(1,edge*4)*binding;
            if(coverage<=0)continue;
            double grain=paper[3*((py%512)*512+px%512)]-128;
            double bristle=Math.Sin(t*wid*2.7+phase+.22*Math.Sin(a*5));
            double opacity=coverage*(.74+.12*bristle);
            for(int c=0;c<3;c++) {
                double paint=source[at+c]+pigment+(c-1)*tint+2.8*bristle+.075*grain;
                canvas[p+c]=Byte(canvas[p+c]+opacity*(paint-canvas[p+c]));
            }
        }
    }
    Bitmap Paint()
    {
        foreach(int r in new[]{18,10,5,2}) {
            int step=Math.Max(2,(int)(r*.66));
            for(int y=0;y<H;y+=step)for(int x=0;x<W;x+=step)
                Stroke(Limit(x+random.Next(step)-step/2,W-1),Limit(y+random.Next(step)-step/2,H-1),r,r<=5);
        }
        for(int y=0;y<H;y++)for(int x=0;x<W;x++) {
            int p=Pixel(x,y);
            double tooth=(paper[3*((y%512)*512+x%512)]-128)*.19;
            for(int c=0;c<3;c++)canvas[p+c]=Byte(canvas[p+c]+tooth);
        }
        var image=new Bitmap(W,H,PixelFormat.Format24bppRgb);
        var bits=image.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,image.PixelFormat);
        Marshal.Copy(canvas,0,bits.Scan0,canvas.Length);image.UnlockBits(bits);return image;
    }
    // Pack the three slanted cutouts into one RGBA texture. Runtime moves three quads.
    static void CutPanels(string atlasFile,string target,int theme)
    {
        int[] widths={488,1032,480},starts={-40,280,1160};
        double[,] focus={{.5,.65,.73},{.52,.42,.52},{.55,.52,.46},{.53,.52,.53},
                         {.55,.53,.51},{.55,.50,.49},{.5,.5,.5},{.49,.52,.65}};
        const int height=720,atlasWidth=2000;
        var src=ReadPixels(atlasFile,W,H*3);var rgba=new byte[height*atlasWidth*4];
        int packed=0;
        for(int i=0;i<3;i++) {
            double step=Math.Min((double)W/widths[i],(double)H/height);
            double cropX=Math.Max(0,Math.Min(W-widths[i]*step,W*focus[theme,i]-widths[i]*step/2));
            for(int y=0;y<height;y++)for(int x=0;x<widths[i];x++) {
                double f=1-(double)y/(height-1),screenX=starts[i]+x;
                double left=i==0?-100:i==1?300+128*f:1170+125*f;
                double right=i==0?300+128*f:i==1?1170+125*f:1700;
                double edge=Math.Min(screenX-left,right-screenX);
                int p=4*(y*atlasWidth+packed+x);
                // Feather just one pixel. A narrow edge of dark pigment separates the plates.
                double alpha=Math.Max(0,Math.Min(1,edge+1));
                double shade=(i==1?1:.92)*(edge<4?.42:1);
                int s=3*((H*i+Limit((int)((H-height*step)/2+y*step),H-1))*W+Limit((int)(cropX+x*step),W-1));
                for(int c=0;c<3;c++)rgba[p+c]=Byte(src[s+c]*shade);
                rgba[p+3]=Byte(255*alpha);
            }
            packed+=widths[i];
        }
        using(var cut=new Bitmap(atlasWidth,height,PixelFormat.Format32bppArgb)) {
            var bits=cut.LockBits(new Rectangle(0,0,atlasWidth,height),ImageLockMode.WriteOnly,cut.PixelFormat);
            Marshal.Copy(rgba,0,bits.Scan0,rgba.Length);cut.UnlockBits(bits);cut.Save(target,ImageFormat.Png);
        }
    }
    static void Main(string[] args)
    {
        if(args.Length==5 && args[0]=="--frame") {
            var mediumFrame=ReadPixels(args[1],512,512);
            using(var painting=new BakeGouache(args[2],mediumFrame,int.Parse(args[4])).Paint())
                painting.Save(args[3],ImageFormat.Png);
            return;
        }
        string src=args[0],output=args[1];Directory.CreateDirectory(output);
        byte[] medium=ReadPixels(Path.Combine(src,"GouachePaper.png"),512,512);
        var themes=new[]{"oil","power","defense","line","vehicle","zombies","coop","sandbox"};
        var jpeg=ImageCodecInfo.GetImageEncoders().Single(c=>c.MimeType=="image/jpeg");
        using(var settings=new EncoderParameters(1)) {
            settings.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,91L);
            for(int index=0;index<themes.Length;index++) {
                string theme=themes[index];
                var views=theme=="coop" ? new[]{"host-tank","shared-base","peer-build"} : new[]{"0","1","2"};
                using(var atlas=new Bitmap(W,H*3,PixelFormat.Format24bppRgb)) {
                    using(var g=Graphics.FromImage(atlas))for(int i=0;i<3;i++) {
                        string shot=Path.Combine(src,"Originals",theme,views[i]+".jpg");
                        using(var image=new BakeGouache(shot,medium,1031+index*3+i).Paint())
                            g.DrawImageUnscaled(image,0,H*i);
                    }
                    string intermediate=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".jpg");
                    try {
                        atlas.Save(intermediate,jpeg,settings);
                        CutPanels(intermediate,Path.Combine(output,theme+".png"),index);
                    } finally { if(File.Exists(intermediate))File.Delete(intermediate); }
                }
            }
        }
    }
}
