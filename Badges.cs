using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
class Badges {
 static void Main(){
 using var sheet=new Bitmap(1400,112);using var sg=Graphics.FromImage(sheet);sg.Clear(Color.FromArgb(12,23,29));
 int[] colors={0x64ebcc,0xf7b55f,0xff6658,0xbce963,0xcc97ff,0x6ac3ff,0x68def5,0xf693b1,0x62e6cc,0xffbf55,0xff4653,0xff9340,0x97b5ff,0xffdf62};
 for(int i=0;i<14;i++){
 using var b=new Bitmap(256,256);using var g=Graphics.FromImage(b);g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(2.56f,2.56f);
 Color C(int rgb)=>Color.FromArgb(rgb|unchecked((int)0xff000000));
 var a=C(colors[i]);var d=C(0x0b1419);var w=C(0xf8f5da);
 PointF[] P(params int[] p)=>Enumerable.Range(0,p.Length/2).Select(j=>new PointF(p[j*2],p[j*2+1])).ToArray();
 void F(Color c,params int[] p){using var br=new SolidBrush(c);g.FillPolygon(br,P(p));}
 void L(Color c,int n,params int[] p){using var pen=new Pen(c,n);g.DrawLines(pen,P(p));}
 void O(Color c,int n,int x,int y,int r){using var pen=new Pen(c,n);g.DrawEllipse(pen,x-r,y-r,r*2,r*2);}
 PointF[] frame=i switch{1 or 4 or 7=>P(12,11,88,11,88,62,50,96,12,62),2 or 6 or 8=>P(50,2,97,49,50,97,3,49),_=>P(50,3,91,23,91,71,50,96,9,71,9,23)};
 using var rim=new LinearGradientBrush(new Point(20,5),new Point(80,95),w,a);
 rim.InterpolationColors=new ColorBlend{Colors=new[]{w,a,C(0x45525b),a,w},Positions=new[]{0f,.26f,.49f,.76f,1f}};
 using var metal=new LinearGradientBrush(new Point(20,8),new Point(79,84),C(0x46535b),d);
 g.FillPolygon(metal,frame);using var edge=new Pen(rim,5);g.DrawPolygon(edge,frame);
 g.TranslateTransform(50,50);g.ScaleTransform(.81f,.81f);g.TranslateTransform(-50,-50);g.DrawPolygon(new Pen(Color.FromArgb(150,a),2),frame);g.ResetTransform();g.ScaleTransform(2.56f,2.56f);
 switch(i){
 case 0:L(w,6,47,28,68,28,68,67,47,67);F(a,21,45,42,45,42,34,59,49,42,64,42,53,21,53);break;
 case 1:F(w,24,31,40,26,50,33,60,26,76,31,70,52,57,58,50,72,43,58,30,52);F(d,29,36,46,41,45,49,34,46);F(d,71,36,54,41,55,49,66,46);F(a,44,51,56,51,50,64);break;
 case 2:O(a,4,50,49,22);L(w,4,50,19,50,33);L(w,4,50,65,50,79);L(w,4,20,49,34,49);L(w,4,66,49,80,49);F(w,39,39,61,39,61,53,56,55,56,61,44,61,44,55,39,53);L(d,5,42,48,48,49);L(d,5,52,49,58,48);break;
 case 3:for(int j=0;j<3;j++){g.TranslateTransform(50,50);g.RotateTransform(120);g.TranslateTransform(-50,-50);g.DrawArc(new Pen(a,7),36,19,28,28,-50,280);}O(w,5,50,50,6);break;
 case 4:L(w,5,29,40,29,28,71,28,71,40);L(w,5,32,57,50,71,68,57);L(a,6,20,49,36,49,44,37,52,58,60,46,79,46);break;
 case 5:foreach(int x in new[]{32,68,50}){int y=x==50?35:45;O(x==50?w:a,7,x,y,6);L(x==50?w:a,7,x-9,y+22,x-9,y+16,x,y+12,x+9,y+16,x+9,y+22);}break;
 case 6:O(w,3,50,49,23);F(a,68,25,56,55,32,74,44,43);F(w,44,43,56,55,32,74);break;
 case 7:for(int y=0;y<3;y++)L(y==0?w:a,7,28,42+y*13,50,30+y*13,72,42+y*13);break;
 case 8:L(w,6,36,36,28,36,28,61,39,61);L(w,6,64,36,72,36,72,61,61,61);F(a,56,18,35,53,49,53,42,79,65,43,52,43);break;
 case 11:F(a,50,76,30,60,24,39,42,52,36,25,50,39,58,18,65,46,77,37,69,61);F(w,50,70,40,57,51,45,60,58);break;
 case 12:g.DrawArc(new Pen(a,7),26,24,48,48,24,260);F(w,53,15,72,29,50,38);L(w,6,36,43,50,52,64,43);L(w,6,36,54,50,63,64,54);break;
 case 13:F(a,23,32,39,44,50,23,61,44,77,32,69,60,31,60);L(w,5,32,67,68,67);F(d,44,49,50,40,56,49,50,57);break;
 case 9:case 10:for(int k=0;k<3;k++){int y=40+k*10;L(a,5,18+k*3,y,35,y+6);L(a,5,82-k*3,y,65,y+6);}F(i==9?w:a,50,23,57,40,75,40,61,52,66,69,50,59,34,69,39,52,25,40,43,40);if(i==10){F(w,50,35,54,45,63,45,55,51,58,59,50,54,42,59,45,51,37,45,46,45);L(w,4,35,70,50,79,65,70);}break;
 }
 b.Save("echo"+(22+i)+".png",System.Drawing.Imaging.ImageFormat.Png);sg.DrawImage(b,100*i+6,12,88,88);
 }
 sheet.Save("../outputs/TitleBadges.png",System.Drawing.Imaging.ImageFormat.Png);
 }}
