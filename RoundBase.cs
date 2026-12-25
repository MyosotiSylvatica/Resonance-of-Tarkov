using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.Json;
namespace Echo;
static partial class UI{
 static Bitmap b=new Bitmap(1440,810);
 static Graphics g=Graphics.FromImage(b);
 static int mx,my;
 public static bool Hover(int x,int y,int w,int h)=>false;
 public static bool Hit(int x,int y,int w,int h)=>mx>=x&&mx<x+w&&my>=y&&my<y+h;
 static SolidBrush Brush(int c,float a=1)=>new SolidBrush(Color.FromArgb((int)(a*255),c>>16,c>>8&255,c&255));
 public static void Fill(int x,int y,int w,int h,int c,float a=1){using var v=Brush(c,a);g.FillRectangle(v,x,y,w,h);}
 public static void Label(int x,int y,int w,int h,string title,int size,int c,int align=0){
 using var v=Brush(c);using var font=new Font("Microsoft YaHei",size,FontStyle.Regular,GraphicsUnit.Pixel);
 using var f=new StringFormat{Alignment=(StringAlignment)align,LineAlignment=StringAlignment.Center};
 g.DrawString(Language.Text(title),font,v,new RectangleF(x,y,w,h),f);
 }
 public static void Image(int i,int x,int y,int w,int h){using var im=System.Drawing.Image.FromFile("echo"+i+".png");g.DrawImage(im,new Rectangle(x,y,w,h));}
 public static bool Small(int x,int y,int w,string text,bool selected=false){
 Fill(x,y,w,36,selected?0x38645a:0x233237);Label(x,y,w,36,text,15,0xe7eadc,1);return Hit(x,y,w,36);}
 public static void RankIcon(int a,int b,int c,int d){
  string[] files=["6a9ea2bb05dd081b7c075474.png","6a9ea2c174a7863a0a081fb2.png","6a9ea2c738c444da160c0e07.png","6a9ea2d496d27802c90d9354.png","6a9ea2e6cdb700b4cb05a16c.png","6a9ea2ef209c6302a605cbc8.png","6a9ea2f6fed3028c7702cfc0.png"];
  using var im=System.Drawing.Image.FromFile("D:/Client.1.3.5.1.48982/SPT_Runtime/SPT_Data/images/league/rank/"+files[a]);
  float k=(float)d/Math.Max(im.Width,im.Height);
  g.DrawImage(im,b+(d-im.Width*k)/2,c+(d-im.Height*k)/2,im.Width*k,im.Height*k);
 }
 public static void PerkIcon(int i,int x,int y,int size){using var im=System.Drawing.Image.FromFile(PerkBook.Get(i,false).PathName);g.DrawImage(im,new Rectangle(x,y,size,size));}
}
static class Inspect{
 public static void Close(){}
 public static void Hero(int t,int id)=>UI.Image(id,504,244,432,336);
 public static void Icon(int t,int id,int x,int y,int w,int h)=>UI.Image(id,x,y,w,h);
}