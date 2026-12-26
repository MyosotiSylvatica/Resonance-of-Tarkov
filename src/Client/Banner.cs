using System;
using System.Text.Json;
namespace Echo;
static class Banner {
 const int X=461,Y=244,W=518,H=77;
 static readonly byte[][] Glyphs=[
  [14,17,19,21,25,17,14],[4,12,4,4,4,4,14],[14,17,1,2,4,8,31],
  [30,1,1,14,1,1,30],[2,6,10,18,31,2,2],[31,16,16,30,1,1,30],
  [14,16,16,30,17,17,14],[31,1,2,4,8,8,8],[14,17,17,14,17,17,14],[14,17,17,15,1,1,14]];
 static void Box(int x,int y,int w,int h,int color,float opacity=1){
  if(w>0&&h>0)UI.Fill(X+x,Y+y,w,h,color,opacity);
 }
 static void Text(int x,int y,int w,int h,string text,int size,int color,int align=0)
  =>UI.Label(X+x,Y+y,w,h,text,size,color,align);
 static void Digits(int x,int y,int number,int pitch,int color){
  foreach(char n in number.ToString()){
   var glyph=Glyphs[n-'0'];
   for(int r=0;r<7;r++)for(int c=0;c<5;c++)
    if((glyph[r]&(16>>c))!=0)Box(x+c*pitch,y+r*pitch,2,2,color);
   x+=6*pitch;
  }
 }
 static void Plate(int x,int width,int color,string title){
  Box(x,8,width,57,0x2c4444);
  Box(x+1,9,width-2,55,0x091416);
  Box(x+1,9,width-2,19,color,.065f);
  Box(x+9,8,18,1,color);
  Text(x,9,width,19,title,11,0xb9ccc6,1);
 }
 public static bool Draw(JsonElement root,bool loading){
  bool hover=UI.Hover(X,Y,W,H);
  int mint=hover?0xaeffe0:0x7de7bf,gold=0xf5c477;
  Box(0,0,W,H,hover?mint:0x46665e);
  Box(1,1,W-2,H-2,0x0e2024);
  for(int n=0;n<36;n++)Box(1+n*8,1,8,68,0x3da78a,(36-n)*(hover?.015f:.010f));
  // Industrial skyline behind the title.
  for(int i=0;i<30;i++){
   int h=5+(i*37+i*i*7)%23;
   Box(4+i*9,69-h,9,h,0x08161b,.37f);
   if(i%5==0)Box(6+i*9,53-h,2,16,0x08161b,.37f);
  }
  Box(10,9,45,55,0x081a1b,.72f);
  Box(10,9,1,55,mint,.6f);
  if(root.ValueKind==JsonValueKind.Object&&root.GetProperty("s").TryGetProperty("Rp",out var rp)&&rp.TryGetInt32(out int score)){
   int rank=Math.Clamp(score/500,0,6);
   UI.RankIcon(rank,X+13,Y+10,39);
   Text(5,48,55,15,(Language.English?Market.English:Market.Titles)[rank].Split(' ')[0],Language.English?9:11,mint,1);
  }else Text(11,9,44,55,"—",16,mint,1);
  Box(65,12,34,15,mint); Text(65,11,34,17,CycleUI.Code,11,0x10211e,1);
  Text(105,10,82,19,"RESONANCE",11,mint);
  UI.Label(X+64,Y+29,214,34,CycleUI.Title,Language.English?14:19,0xf2eedc,0,true);
  Text(189,10,89,19,"战斗通行证",11,0xbdd2c9,2);
  Plate(285,121,mint,"等级进度");
  Plate(412,97,gold,"赛季剩余");
  int level=0;
  if(root.ValueKind==JsonValueKind.Object){
   level=Math.Clamp(root.GetProperty("s").GetProperty("Level").GetInt32(),0,100);
   int divider=320+level.ToString().Length*9;
   Digits(divider-level.ToString().Length*18,36,level,3,mint);
   Text(divider+1,33,13,26,"/",16,0x708883,1);
   Digits(divider+15,40,100,2,0xacc2b9);
   int day=root.GetProperty("day").GetInt32();
   if(day<0||day>=60)Text(412,30,97,31,day<0?"未开始":"已结束",14,gold,1);
   else{
    int left=60-day;
    int x=left<10?438:429;
    Digits(x,36,left,3,gold);
    Text(x+left.ToString().Length*18+2,35,36,24,Language.English?(left==1?"day":"days"):"天",12,0xe4cfaf);
   }
  }else{
   Text(285,30,121,31,loading?"同步中":"点击刷新",13,mint,1);
   Text(412,30,97,31,"—",15,gold,1);
  }
  for(int i=0;i<25;i++){
   Box(10+i*20,69,18,3,0x304a47);
   Box(10+i*20,69,Math.Clamp(level*18/4-i*18,0,18),3,mint);
  }
  Box(0,0,14,2,mint);Box(0,0,2,12,mint);
  Box(W-14,0,14,2,mint);Box(W-2,0,2,12,mint);
  return UI.Hit(X,Y,W,H);
 }
}

