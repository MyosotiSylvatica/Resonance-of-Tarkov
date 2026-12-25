using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.Json;
namespace Echo;
static class UI{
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
 static string[] files=["6a9ea2bb05dd081b7c075474.png","6a9ea2c174a7863a0a081fb2.png","6a9ea2c738c444da160c0e07.png","6a9ea2d496d27802c90d9354.png","6a9ea2e6cdb700b4cb05a16c.png","6a9ea2ef209c6302a605cbc8.png","6a9ea2f6fed3028c7702cfc0.png"];
 public static void RankIcon(int i,int x,int y,int size){
 using var im=ImageFrom(i);
 g.InterpolationMode=InterpolationMode.HighQualityBicubic;
 g.DrawImage(im,new Rectangle(x,y,size,size));
 }
 static Bitmap ImageFrom(int i)=>new Bitmap("D:/Client.1.3.5.1.48982/SPT_Runtime/SPT_Data/images/league/rank/"+files[i]);
 static void Main(){
 g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
 g.ScaleTransform(2,2);g.TranslateTransform(-461,-244);mx=720;my=265;
 foreach(var v in new[]{(0,0,false),(38,12,false),(100,59,true),(100,60,false),(0,-1,true)}){
 Language.English=v.Item3;
 var j=JsonSerializer.SerializeToElement(new {s=new {Level=v.Item1,Rp=v.Item1==38?1280:v.Item1*31},day=v.Item2});
 if(!Banner.Draw(j,false))throw new Exception();
 b.Clone(new Rectangle(0,0,1036,154),b.PixelFormat).Save("../outputs/Banner-rank-"+v.Item2+".png");
 }
 my=326;if(Banner.Draw(default,true))throw new Exception();Console.WriteLine("Banner hit test OK");}}