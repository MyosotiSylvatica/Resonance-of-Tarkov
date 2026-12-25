using System;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace Echo;
static partial class UI{
 const int mint=0x82dfc0,white=0xeeeede,dim=0xa1b4b4,gold=0xf1c17b;
 static Color C(int c)=>Color.FromArgb(c>>16,c>>8&255,c&255);
 static void Box(int x,int y,int w,int h,int r,int a,int z,int edge=0){
 using var path=new GraphicsPath();int d=r*2;
 path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);path.CloseFigure();
 using var br=new LinearGradientBrush(new Rectangle(x,y,w,h),C(a),C(z),80f);g.FillPath(br,path);
 if(edge!=0){using var pen=new Pen(C(edge));g.DrawPath(pen,path);}
 }
 static void Map(int x,int y,int w,int h){
 var old=g.Save();g.SetClip(new Rectangle(x,y,w,h));using var p=new Pen(Color.FromArgb(21,138,207,177),1);
 for(int j=0;j<90;j++){
 var pts=new PointF[151];for(int i=0;i<151;i++){double t=i*.042;double r=20+j*13+Math.Sin(t*5+j*.08)*24+Math.Cos(t*3)*j*2;
 pts[i]=new PointF(x+w*.76f+(float)(Math.Cos(t)*r*1.5),y+h*.36f+(float)(Math.Sin(t)*r));}
 g.DrawLines(p,pts);}
 g.Restore(old);
 }
 static void Badge(int i,int x,int y,int color){
 var old=g.Save();g.TranslateTransform(x,y);
 using var p=new Pen(C(color),2){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round};
 void Line(params int[] v){for(int j=2;j<v.Length;j+=2)g.DrawLine(p,v[j-2],v[j-1],v[j],v[j+1]);}
 void Ring(int r)=>g.DrawEllipse(p,-r,-r,2*r,2*r);
 g.ScaleTransform(.68f,.68f);
 switch(i){
 case 0:Line(-4,-17,15,-17,15,17,-4,17);Line(-18,0,6,0);Line(-1,-7,6,0,-1,7);break;
 case 1:Line(-17,-10,0,-17,17,-10,17,9,0,17,-17,9,-17,-10,0,-3,17,-10);Line(0,-3,0,17);Line(-9,-13,9,-7,9,0);break;
 case 2:Ring(15);Ring(5);for(int a=0;a<4;a++){Line(0,10,0,20);g.RotateTransform(90);}break;
 case 3:Ring(4);for(int a=0;a<3;a++){g.DrawArc(p,-10,-20,20,17,-52,284);g.RotateTransform(120);}break;
 case 4:Line(-19,0,-10,0,-5,-12,2,12,7,0,19,0);g.DrawArc(p,-16,-16,32,32,30,120);g.DrawArc(p,-16,-16,32,32,210,120);break;
 case 5:Ring(6);g.DrawArc(p,-11,8,22,18,180,180);for(int k=0;k<2;k++){g.DrawEllipse(p,10,-9,8,8);Line(13,4,19,7,19,12);g.ScaleTransform(-1,1);}break;
 case 6:Ring(18);Line(10,-12,4,4,-10,12,-4,-4,10,-12);Line(-4,-4,4,4);break;
 case 7:for(int k=-9;k<10;k+=9)Line(-15,k-4,0,k+4,15,k-4);break;}
 g.Restore(old);
 }
 static void Main(){
 g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

 var rng=new Random(81);
 for(int y=0;y<810;y++)for(int x=0;x<1440;x++){
 double d=Math.Pow((x-690)/560.0,2)+Math.Pow((y+90)/480.0,2);
 double k=Math.Exp(-d)+.54*Math.Exp(-Math.Pow((x-650)/280.0,2)-Math.Pow((y-405)/260.0,2));
 int n=rng.Next(5)+(x%24==0&&y%24==0?14:0)+(y%3==0?1:0);
 b.SetPixel(x,y,Color.FromArgb(4+n+(int)(k*30),8+n+(int)(k*62),11+n+(int)(k*78)));
 }
 void T(int x,int y,int w,string text,int size=16,int color=0xd5d2be,int a=0){
 using var brush=Brush(color);using var font=new Font(size>=19?"SimSun":"Microsoft YaHei",size,GraphicsUnit.Pixel);
 using var f=new StringFormat{Alignment=(StringAlignment)a,LineAlignment=StringAlignment.Center};g.DrawString(text,font,brush,new RectangleF(x,y,w,36),f);}
 void Strip(int x,int y,int w){
 for(int v=0;v<36;v++)for(int u=0;u<w;u++){
 int c=239-v-rng.Next(23);if(rng.Next(100)>Math.Min(97,Math.Min(u+1,w-u)*15))continue;
 b.SetPixel(x+u,y+v,Color.FromArgb(c,c+3,c-15));}}
 void Frame(int x,int w,string name){
 Fill(x,131,w,581,0x070a0b,.45f);using var p=new Pen(C(0x283437));g.DrawRectangle(p,x,131,w,581);
 Fill(x,132,w,48,0xbfcabd,.07f);T(x+17,138,w-20,name,21,0xbdbba9);}

 for(int y=185;y<710;y+=18)for(int x=385;x<884;x+=18)Fill(x,y,1,1,0x7cb9c4,.24f);
 b.Save("echo12.png");
 g.Clear(Color.Transparent);Strip(0,0,130);using(var crop=b.Clone(new Rectangle(0,0,130,36),b.PixelFormat))crop.Save("echo13.png");
 for(int i=0;i<8;i++){g.Clear(Color.Transparent);Badge(i,32,32,0xb4c0ba);using var icon=b.Clone(new Rectangle(0,0,64,64),b.PixelFormat);icon.Save("echo"+(14+i)+".png");}
 }
}