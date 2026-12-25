using System.Linq;using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.Json;
namespace Echo;
static class UI{
 static Bitmap b=new Bitmap(1440,810);
 static Graphics g=Graphics.FromImage(b);
 public static void Band(int i,int x,int y,int w,int a,int b){
  using var br=new LinearGradientBrush(new Rectangle(x,y,w,30),Color.FromArgb(87,a>>16,a>>8&255,a&255),Color.FromArgb(23,b>>16,b>>8&255,b&255),0f);
  g.FillRectangle(br,x,y,w,30);
 }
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
 static void Main(){
 PerkBook.Load("D:/Client.1.3.5.1.48982/SPT_Runtime/SPT_Data");
 foreach(bool en in new[]{true,false})for(int i=0;i<34;i++){var item=PerkBook.Get(i,en);if(!System.IO.File.Exists(item.PathName)||string.IsNullOrEmpty(item.Name)||string.IsNullOrEmpty(item.Detail))throw new Exception("perk "+i);}
 g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
 var panel=new Dashboard();

 var json=JsonSerializer.SerializeToElement(new {deals=Market.Deals(0),Week=0,economy=new{medals=new[]{5,100,60,80,100,50,30,50},wage=18,risk=20,reserved=25,zones=new[]{new{Zh="海关",En="Customs",Pay=5,done=true},new{Zh="森林",En="Woods",Pay=8,done=false}},orders=new[]{"螺栓","电线","军用电缆","显卡","LEDX","伏特加"}.Select((n,i)=>new{i,Zh=n,En=n,Pay=new[]{10,10,25,30,50,10}[i],Need=new[]{10,8,3,1,1,5}[i],done=i==2?1:0,stock=new[]{5,0,2,0,1,2}[i],open=true})},operatorName="Echo",side="USEC",campaign=new{completed=1,players=12,threshold=new[]{1,1000,30,500,10,20,7,100,1,3,5,1,3,5},total=new[]{1032,321,51,693,237},targets=new[]{500,150,30,500,200},payout=new[]{20,0,50,0,100}},s=new {Contribution=new[]{85,16,3,15,7},Honors=new[]{16,85,3,15,6,7,4,12,0,0,0,3,3,3},Boost=3,Title=0,Raids=new int[24],Wins=16,Kills=106,Streak=2,Maps=new int[4],SecondsPlayed=19380,Missions=7,Rp=1100,Peak=2,Level=7,Xp=7340,Elite=false,Receipts=Array.Empty<string>(),Contracts=new[]{false,true,true,false,true,false},Week=0,Daily=new[]{8,2,2400},Weekly=new[]{60,9,22300,2,14,5,3},Revision=2,Perks=new[]{1,4},ResetCost=0},played=true,board=new[]{"Tundra","NightWatch","Harbor","Delta-04","North","Echo","LongOperatorName","LTSDBE"}.Select((Name,Title)=>new{Name,Title=Title==5?0:Title==0?5:Title,Rp=3100-Title*400,Level=38,Wins=16,Boss=3}),balance=120,day=4,goals=new[]{10,2,3000,100,12,30000,3,20,6,5},bonus=new[]{300,400,300,2000,2000,1500,2500,1500,1500,1500},coins=new[]{10,15,10,25},prices=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0,140),j=>Market.Part(j)?Market.PartPrice[j-132]:Market.Ammo(j)?Market.Get(j).Price:j>=16&&j<=21?new[]{65,120,100,85,120,150}[j-16]:10))});
 int sent=0,titles=0,hand=0;
 int purchases=0;
 int all25=0,claimed23=0; void Draw(int x=0,int y=0){mx=x;my=y;panel.Paint(json,"战局结算完成",false,(a,k,l,t)=>{if(a=="claimAll"){all25++;return;}if(a=="chapter"&&k==5&&l==1){claimed23++;return;}if(a=="medical"||a=="special"){if(t!=0||k!=new[]{148,153,Market.Deals(0)[0]}[purchases++])throw new Exception("wrong sku");return;}if(a=="deliver"&&k==0&&l==5){hand++;return;}if(a=="title"&&k==-1){titles++;return;}if(a!="perks")throw new Exception();sent++;},()=>{});}
 Draw();b.Save("../outputs/Reward-0251.png");Draw(1240,184);Draw(1200,598);if(all25!=0)throw new Exception("claim hitbox");Draw(1287,598);if(all25!=1)throw new Exception("claim all");Draw(430,40);Draw();b.Save("../outputs/Shop-025.png");Draw(690,178);Draw();b.Save("../outputs/Stim-020.png");Draw(345,255);Draw();Draw(1120,668);if(purchases!=0)throw new Exception("early");Draw(1120,668);Draw(811,178);Draw();b.Save("../outputs/Kit-020.png");Draw(700,666);Draw(1120,668);Draw(1120,668);Draw(930,178);Draw();b.Save("../outputs/Special-020.png");Draw(1120,668);Draw(1120,668);if(purchases!=3)throw new Exception("shop");Draw(566,178);Draw();b.Save("../outputs/Parts-014.png");Draw(66,181);Draw(199,255);Draw();Draw(348,255);Draw();Draw(454,185);Draw();b.Save("../outputs/Docs-zh-11.png");Draw(76,760);Draw();b.Save("../outputs/Docs-en-11.png");Draw(76,760);Draw(601,40);Draw();b.Save("../outputs/Rank-0191.png");Draw(695,40);Draw();b.Save("../outputs/Tasks-11.png");
 Draw(430,40);Draw(338,177);Draw(325,255);Draw();b.Save("../outputs/Storage-023.png");Draw(945,40);Draw();b.Save("../outputs/Campaign-023.png");Draw(1325,178);Draw();Draw(1150,706);if(claimed23!=1)throw new Exception("cycle claim");Draw(1070,40);Draw();b.Save("../outputs/Dossier-0252.png");Draw(1070,750);Draw(1020,258);Draw(1070,750);if(titles!=1)throw new Exception("title gate");Draw(1205,151);Draw();b.Save("../outputs/Prestige-026.png");Draw(1080,153);Draw(1010,677);Draw(76,760);Draw();b.Save("../outputs/Dossier-0252-en.png");Draw(76,760);Draw(820,40);Draw(92,387);Draw();b.Save("../outputs/Perks-121.png");Draw(76,760);Draw();b.Save("../outputs/Perks-en-121.png");Draw(76,760);Draw(92,387);if(panel.Picks.Length!=2)throw new Exception("pin");
 Draw(450,189);Draw();Draw(342,189);Draw(100,269);if(panel.Picks.Length!=2)throw new Exception("mutex");
 Draw(120,327);Draw(1100,666);if(sent!=0)throw new Exception("budget");
 Draw(1260,550);Draw(120,462);Draw(1100,666);if(sent!=0)throw new Exception("confirmation");
 Draw(1100,666);if(sent!=1)throw new Exception("submit");
 var payload=JsonSerializer.Deserialize<System.Collections.Generic.Dictionary<string,JsonElement>>(json.GetRawText());
 payload["s"]=JsonSerializer.Deserialize<JsonElement>(payload["s"].GetRawText().Replace("[1,4]","[0,36]"));
 payload["modifiers"]=JsonSerializer.Deserialize<JsonElement>(System.IO.File.ReadAllText("sample13.json"));
 json=JsonSerializer.SerializeToElement(payload);
 Draw();Draw(450,189);Draw(450,189);Draw(910,189);Draw(910,189);Draw(550,464);Draw();b.Save("../outputs/Perks-S2-013.png");
 Draw(1190,40);Draw();b.Save("../outputs/Orders-019.png");Draw(790,220);if(hand!=0)throw new Exception("confirm");Draw(790,220);if(hand!=1)throw new Exception("submit");
 var report=JsonSerializer.SerializeToElement(new {Map="bigmap",Result="SURVIVED",Event=2,Kills=7,Boss=1,Infected=0,RaidXp=4820,Baseline=482,Percent=20,Bonus=96,Survival=100,Tasks=300,EventXp=678,Earned=1656,Combat=22,Outcome=20,Delta=42,Rp=1020,EventCoins=0,Extra=0,Coins=50,Xp=18656});
 foreach(int n in new[]{-40,0,42,1656,12000}){
  int prior=0;
  for(int frame=0;frame<=180;frame++){
   int now=Report.Count(n,frame/60f);
   if(Math.Abs(now)<Math.Abs(prior)||Math.Abs(now)>Math.Abs(n))throw new Exception("animation");prior=now;
  }
  if(prior!=n)throw new Exception("final");
 }
 if(Report.Tier(499)!=0||Report.Tier(500)!=1||Report.Tier(4000)!=6)throw new Exception("tier");
 mx=my=0;Language.English=false;Report.Draw(report,.3f);b.Save("../outputs/Report-before-0161.png");Report.Draw(report);b.Save("../outputs/Report-0161.png");
 mx=1100;my=700;Language.English=true;if(!Report.Draw(report))throw new Exception("continue");b.Save("../outputs/Report-en-0161.png");
 mx=my=0;Language.English=false;
 var team=JsonSerializer.SerializeToElement(new {Map="woods",Result="SURVIVED",Event=1,Kills=2,Boss=0,Infected=12,RaidXp=3000,Baseline=300,Percent=10,Bonus=30,Survival=100,Tasks=0,EventXp=0,Earned=430,Combat=4,Outcome=20,Delta=24,Rp=850,EventCoins=0,Extra=0,Coins=0,Xp=12430,TeamStatus=1,Members=2,Returned=1,Progress=12,Target=30});
 Report.Draw(team);b.Save("../outputs/Team-017.png");
 var wageSample=JsonSerializer.Deserialize<System.Collections.Generic.Dictionary<string,JsonElement>>(team.GetRawText());
 foreach(var kv in new[]{("Coins",30),("EventCoins",15),("Salary",6),("RiskTc",1),("Bounty",8),("TeamStatus",2),("Progress",30)})wageSample[kv.Item1]=JsonSerializer.SerializeToElement(kv.Item2);
 Report.Draw(JsonSerializer.SerializeToElement(wageSample));b.Save("../outputs/Pay-019.png");
 Console.WriteLine("Tabs, mutually exclusive perks, budget and confirmation passed");
 }
}
static class Inspect{
 public static void Close(){}
 public static void Hero(int t,int id)=>UI.Image(id,504,244,432,336);
 public static void Icon(int t,int id,int x,int y,int w,int h)=>UI.Image(id,x,y,w,h);
}






