using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
class Art{
 static Bitmap b;
 static Graphics g;
 static Random rng=new(71);
 static Color C(int v)=>Color.FromArgb(255,v>>16,v>>8&255,v&255);
 static void R(int x,int y,int w,int h,int c){using var a=new SolidBrush(C(c));g.FillRectangle(a,x,y,w,h);}
 static void P(int c,params int[] pts){using var a=new SolidBrush(C(c));g.FillPolygon(a,Enumerable.Range(0,pts.Length/2).Select(i=>new Point(pts[i*2],pts[i*2+1])).ToArray());}
 static void L(int x,int y,int u,int v,int c){using var pen=new Pen(C(c));g.DrawLine(pen,x,y,u,v);}
 static void Box(int x,int y,int w,int h,int c,int hi,int lo){
 R(x,y,w,h,lo);R(x+1,y+1,w-3,h-4,c);R(x+1,y+1,w-3,1,hi);R(x+1,y+1,1,h-4,hi);}
 static void Init(int w=144,int h=112){b=new Bitmap(w,h);g=Graphics.FromImage(b);}
 static void Save(int id){
 g.Dispose();
 for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++){
 var p=b.GetPixel(x,y);if(p.A==0)continue;
 int n=rng.Next(-6,7);int F(int a)=>Math.Clamp(a+n,0,255);
 b.SetPixel(x,y,Color.FromArgb(p.A,F(p.R),F(p.G),F(p.B)));}
 b.Save("echo"+id+".png",ImageFormat.Png);b.Dispose();}
 static void Main(){
 Init(480,270);
 for(int y=0;y<270;y++)for(int x=0;x<480;x++){
 double f=Math.Exp(-Math.Pow((x-249)/120d,2)-Math.Pow((y-114)/82d,2));
 b.SetPixel(x,y,Color.FromArgb(8+(int)(37*f),16+(int)(80*f),21+(int)(76*f)));}
 for(int x=0;x<480;x+=8){int h=rng.Next(6,35);R(x,172-h,9,h,0x152629);if(x%3==0)R(x+2,176-h,2,1,0x936a40);}
 for(int x=154;x<355;x+=178){R(x,68,6,102,0x16282c);R(x,68,1,102,0x53706a);R(x-4,68,65,3,0x1a3032);R(x,59,1,9,0x23383d);L(x,73,x+34,125,0x17292d);L(x+56,71,x+56,92,0x273c3e);R(x,58,1,1,0xf4a357);}
 for(int x=0;x<480;x+=17){R(x,172,1,20,0x0d1c20);L(x,173,x+17,187,0x132328);L(x,187,x+17,173,0x132328);}
 R(0,172,480,1,0x273c40);R(0,190,480,80,0x0d161a);
 for(int i=0;i<320;i++)R(rng.Next(480),rng.Next(192,265),rng.Next(1,17),1,0x162427);
 Save(0);
 Init();g.TranslateTransform(71,55);g.RotateTransform(-10);g.TranslateTransform(-71,-55);
 int dark=0x202623,olive=0x5a6046,light=0xa4a681;
 Box(34,8,73,93,0x353c31,light,dark);Box(44,5,12,11,olive,light,dark);Box(85,5,12,11,olive,light,dark);
 Box(26,15,91,84,olive,light,0x151e1a);Box(24,20,88,75,0x727558,0xbfc09c,0x30392e);
 for(int y=24;y<88;y+=4)L(28,y,107,y,0x676b50);
 for(int x=28;x<108;x+=3){R(x,21,2,1,0xe0d9b3);R(x,89,2,1,light);}
 for(int x=35;x<=95;x+=60){Box(x,16,10,80,0x454b38,0x808469,dark);for(int y=22;y<90;y+=4)R(x+1,y,7,1,olive);Box(x-1,64,12,15,0x222a21,light,0x101712);R(x+2,67,6,6,olive);}
 Box(48,29,43,39,0x252e25,0x9fa27f,dark);Box(51,31,37,35,0x893733,0xcc6149,0x502623);
 R(64,35,10,26,0xece4c7);R(56,43,26,10,0xfaf1d2);
 Box(49,73,40,10,0x303c30,light,dark);
 for(int i=0;i<17;i++)R(52+i*2,75,1,rng.Next(2,6),0xc5c3a3);
 L(112,28,125,52,0xc8b593);L(114,28,127,51,0x353b29);Box(121,49,7,14,olive,light,dark);Save(1);
 Init();g.TranslateTransform(72,56);g.RotateTransform(-17);g.TranslateTransform(-72,-56);
 for(int y=48;y>=21;y-=4){Box(18,y,108,50,0x82927c,0xd3cf9d,0x313e33);}
 Box(22,25,100,42,0x566f60,0xc4c992,0x314c40);
 for(int x=26;x<120;x+=3)L(x,29,x,60,0x729281);
 for(int x=28;x<=94;x+=66)Box(x,35,20,20,0x9eab82,0xd5d7a7,0x4f6850);
 Box(59,20,24,78,0xc39952,0xffdf93,0x7a5230);R(60,64,20,4,0xf3cf77);R(64,24,1,38,0xf7e4ac);Save(2);
 Init();
 for(int i=0;i<4;i++){int t=46-i*4;int[] cols=[0x774623,0xffde8d,0xa56626,0xe2a849];P(cols[i],72-t,55,72,55-t,72+t,55,72,55+t);}
 P(0x422b1d,48,37,97,37,91,47,76,47,68,77,57,77,65,47,48,47);R(77,66,14,9,0xffea98);Save(3);
 for(int j=0;j<5;j++){
 Init();int a=new[]{0x576958,0x6a6049,0x505e6e,0x584c67,0x7b5035}[j];
 int edge=0xa4ad99;
 P(0x252e2c,10,39,32,17,136,17,136,75,116,95,10,95);
 P(a,10,39,32,17,136,17,115,39);P(0x35403b,115,39,136,17,136,75,115,94);
 for(int x=19;x<112;x+=12)L(x,36,x+16,20,edge);
 Box(9,38,108,57,a,edge,0x172324);
 Box(9,38,108,15,a,edge,0x111a19);Box(15,57,96,29,0x242f2d,0x1b2624,edge);
 for(int x=19;x<110;x+=9)Box(x,59,7,26,a,edge,0x18221e);
 for(int x=22;x<=88;x+=66){Box(x,44,15,24,0x242924,edge,0x101615);Box(x+2,47,11,14,0x788178,0xe0d5ba,0x151b1b);}
 Box(46,57,33,14,0x131e1e,0x9b9b80,0x0d1412);R(51,60,22,4,edge);
 R(121,42,9,10,0xe9b85c);R(122,47,7,1,dark);
 if(j>0){Box(54,38,16,17,0xc18a36,0xffdb76,0x724f23);R(60,43,3,7,dark);}
 Save(4+j);}
 for(int j=0;j<3;j++){
 Init();g.TranslateTransform(72,56);g.RotateTransform(22);g.TranslateTransform(-72,-56);
 for(int x=44;x<102;x+=20){
 int top=j==2?36:6;
 P(0xac613a,x+4,top+31,x+4,top+13,x+8,top,x+12,top+13,x+12,top+31);
 R(x+6,top+10,2,19,0xefad74);R(x+5,top+8,6,6,j==0?0x536c50:j==1?0x222832:0x9b4331);
 Box(x+2,top+26,12,11,0xcca362,0xffde91,0x916232);
 Box(x,top+34,16,59-top,0xb9893e,0xffdf87,0x6f4823);
 R(x+3,top+35,3,54-top,0xf2cb79);R(x+11,top+36,2,53-top,0x865525);
 Box(x,94,16,5,0xc6994c,0xfce1a1,0x664120);}
 Save(9+j);}
 }
}
