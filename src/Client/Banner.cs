using System;
using System.Text.Json;
namespace Echo;
static class Banner {
 const int X=426,Y=244,W=588,H=77;
 static void Box(int x,int y,int w,int h,int color,float opacity=1){
  if(w>0&&h>0)UI.Fill(X+x,Y+y,w,h,color,opacity);
 }
 static void Text(int x,int y,int w,int h,string text,int size,int color,int align=0)
  =>UI.Label(X+x,Y+y,w,h,text,size,color,align,true);
 static string Local(string zh,string en,string ru)=>Language.Russian?ru:Language.English?en:zh;
 public static bool Draw(JsonElement root,bool loading){
  bool hover=UI.Hover(X,Y,W,H);
  int accent=UI.Accent,white=0xf5f6ef,dim=0xc2cbcd;
  UI.Image(110+UI.SeasonSlot,X,Y,W,H);
  Box(0,0,W,H,0x080e12,hover?.56f:.72f);
  Box(0,0,3,H,accent);
  Box(76,9,1,54,0xf2f4ed,.24f);
  Box(342,0,246,H,0x0a1014,.84f);
  Box(462,10,1,50,0xffffff,.19f);
  Box(89,10,37,19,accent);
  Text(89,10,37,19,CycleUI.Code,12,0x0a100b,1);
  Text(135,8,194,23,"RESONANCE    /    "+Local("通行证","PASS","ПРОПУСК"),12,white);
  Text(89,29,244,37,CycleUI.Title,20,white);
  Text(344,6,116,24,Local("等级进度","Level","Уровень"),13,dim,1);
  Text(465,6,119,24,Local("赛季剩余","Time left","Осталось"),13,dim,1);
  int level=0;
  if(root.ValueKind==JsonValueKind.Object&&root.TryGetProperty("s",out var state)){
   int rank=Math.Clamp(state.GetProperty("Rp").GetInt32()/500,0,6);
   UI.RankIcon(rank,X+18,Y+1,43);
   Text(6,41,67,23,Dashboard.ranks[rank].Split(' ')[0],12,white,1);
   level=Math.Clamp(state.GetProperty("Level").GetInt32(),0,100);
   int span=level.ToString().Length*18;
   int start=402-(span+42)/2;
   UI.PixelDigits(X+start,Y+35,level,accent);
   Text(start+span,29,44,34,"/ 100",15,dim,1);
   int day=root.GetProperty("day").GetInt32(),left=60-day;
   string unit=Local("天",left==1?"day":"days",left%10==1&&left!=11?"день":left%10 is 2 or 3 or 4&&left/10!=1?"дня":"дней");
   if(day<0||day>=60)Text(464,26,121,39,day<0?"未开始":"已结束",17,white,1);
   else{
    int digits=left<10?18:36,unitWidth=Language.English?47:22;
    int x=525-(digits+unitWidth)/2;
    UI.PixelDigits(X+x,Y+35,left,accent);
    Text(x+digits,29,unitWidth,34,unit,15,dim,1);
   }
  }else Text(344,27,240,36,loading?"同步中":"点击刷新",15,accent,1);
  Box(12,68,W-24,3,0xffffff,.18f);
  Box(12,68,(W-24)*level/100,3,accent);
  Box(W-16,0,16,2,accent);Box(W-2,0,2,14,accent);
  return UI.Hit(X,Y,W,H);
 }
}

