using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Threading;
using System.Text.Json;
using Echo;
class Test{
 static void Check(bool value,string name){if(!value)throw new Exception(name);Console.WriteLine(name);}
 static void Main(){
 var root=System.Environment.GetEnvironmentVariable("ROT_RUNTIME") + @"";
 AssemblyLoadContext.Default.Resolving+=(ctx,n)=>{var file=Path.Combine(root,n.Name+".dll");return File.Exists(file)?ctx.LoadFromAssemblyPath(file):null;};
 Run();
 }
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static void Run(){
  Check(RoleEffects.Movement(1,false,false,false,false)==.92f&&RoleEffects.Movement(1,true,false,false,false)==.92f,"Breacher penalty");
  Check(RoleEffects.Movement(2,false,true,true,true)==1.08f&&RoleEffects.Movement(2,true,true,true,false)==1f,"Assault runner cap");
  Check(RoleEffects.Movement(2,true,true,false,false)==1.08f&&RoleEffects.Movement(3,true,false,false,false)==1f,"S1 sprint and scout");
  Check(RoleEffects.Movement(0,true,false,true,true)==.95f&&RoleEffects.Movement(1,true,false,true,true)==.92f*.95f,"Heavyweight sprint");
  Check(RoleEffects.WeightDelta(1,false,false)==0&&RoleEffects.WeightDelta(1,false,true)==20,"Breacher thresholds");
  Check(RoleEffects.WeightDelta(1,true,false)==5&&RoleEffects.WeightDelta(1,true,true)==35,"Heavyweight stack");
  foreach(int r in new[]{0,2,3})Check(RoleEffects.WeightDelta(r,false,true)==0&&RoleEffects.WeightDelta(r,true,false)==5&&RoleEffects.WeightDelta(r,true,true)==30,"Other roles");
  Check(RoleEffects.Limit(26,float.NaN,RoleEffects.WeightDelta(1,false,false))==26&&RoleEffects.Limit(78,float.NaN,RoleEffects.WeightDelta(1,false,true))==98&&RoleEffects.Limit(98,98,20)==98&&RoleEffects.Limit(78,98,20)==98,"Weight reapply");
  Check(RoleEffects.Limit(80,80,20)==80&&RoleEffects.Limit(65,80,20)==85,"Weight refresh");
  Check(Math.Abs(RoleEffects.Drill(.2f)-.38f)<.00001f,"Drills stacking");
 Language.Toggle();
 Check(Language.Text("通行证")=="Pass","English navigation");
 Language.Toggle();
 Check(Language.Text("通行证")=="Пропуск"&&Language.Text("任务")=="Задания"&&Language.Local("Claim all")=="Забрать всё","Russian navigation");
 PerkBook.Load(Path.Combine(Environment.GetEnvironmentVariable("ROT_RUNTIME"),"SPT_Data"));
 Check(PerkBook.Get(30,true).Detail.Contains("15")&&PerkBook.Get(31,true).Detail.Contains("25")&&PerkBook.Web(false,true).Length>10,"Russian perk presets");
 Check(Enumerable.Range(0,34).All(i=>PerkBook.Get(i,true).Name is "Juice Time" or "Kappa Protocol"||PerkBook.Get(i,true).Name.Any(c=>c>='А'&&c<='я')),"Russian native names");
 Language.Toggle();
 Check(!Language.Russian&&!Language.English&&Language.Text("通行证")=="通行证","Chinese restored");
 var fox=new State{Xp=4999};
 Check(!fox.ChooseSpecialization(1,0,0,out _),"Fox level gate");
 fox.Xp=5000;
 Check(!fox.ChooseSpecialization(4,0,0,out _)&&fox.ChooseSpecialization(1,0,0,out var firstFee)&&firstFee==0,"Fox first free");
 Check(!fox.ChooseSpecialization(1,1,30,out _)&&!fox.ChooseSpecialization(2,1,0,out _)&&!fox.ChooseSpecialization(2,0,30,out _)&&fox.Specialization==1,"Fox duplicate and stale quotes");
 Check(fox.ChooseSpecialization(2,1,30,out var paidFee)&&paidFee==30,"Fox paid switch");
 fox=JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(fox));
 fox.Roll(8);fox.Rebirth++;
 Check(fox.Specialization==2&&!fox.ChooseSpecialization(2,1,30,out _)&&fox.ChooseSpecialization(3,2,30,out _),"Fox persistence and replay");

 var market29=new State();market29.Roll(21);
 var fees29=Enumerable.Repeat(80,168).ToArray();
 Check(!market29.TradeDaily("p",fees29,21,0,-1,out _),"market locked");
 market29.Peak=6;market29.Xp=100000;
 for(int day29=21;day29<121;day29++){
  market29.Roll(day29);
  int[] pool29=market29.Bazaar("p",fees29);
  if(pool29.Where((v,i)=>i%3==0).Distinct().Count()!=6||pool29.Where((v,i)=>i%3==1).Any(v=>v<10||v>40)||pool29.Where((v,i)=>i%3==2).Any(v=>v<=0))throw new Exception("invalid market");
 }
 var rows29=market29.Bazaar("p",fees29);
 Check(!market29.TradeDaily("p",fees29,119,0,rows29[0],out _)&&!market29.TradeDaily("p",fees29,120,0,999,out _),"invalid market request");
 Check(market29.TradeDaily("p",fees29,120,0,rows29[0],out int price29)&&price29==rows29[2],"market price");
 market29=JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(market29));
 Check(rows29.SequenceEqual(market29.Bazaar("p",fees29))&&!market29.TradeDaily("p",fees29,120,0,rows29[0],out _),"persisted stock");
 Check(market29.TradeDaily("p",fees29,120,0,-1,out int free29)&&free29==0&&!market29.TradeDaily("p",fees29,120,0,-1,out _)&&market29.TradeDaily("p",fees29,120,1,-1,out int paid29)&&paid29==15,"market refresh");
 market29.Rp=7000;market29.Roll(121);market29.Rp=2800;market29.Roll(121);
 Check(market29.BazaarSold.Count==0&&market29.BazaarRoll==0&&market29.HonorStars==2&&!market29.ClaimStar(2)&&market29.ClaimStar(1)&&!market29.ClaimStar(1)&&market29.ClaimStar(2)&&!market29.ClaimStar(3),"daily reset and honor dedup");
 var a=new State();var b=new State();
 a.Roll(0);b.Roll(0);
 Raid raid=new("x",6000,3,0,"SURVIVED","bigmap");
 a.Apply(raid);int first=a.Xp;
 a.Apply(raid);Check(first==1300&&a.Xp==first&&b.Xp==0,"independent + dedup");
 b.Apply(raid);Check(b.Xp==first,"second account same raid");
 a.Roll(1);Check(a.Daily[0]==0&&a.Weekly[0]==3,"daily");
 a.Roll(7);Check(a.Weekly[0]==0,"weekly");
 Check(!State.Valid([0,4])&&!State.Valid([5])&&State.Valid([1,4]),"perks");
 a.Rp=490;Check(a.Apply(raid with{Id="z"})==30,"rank");a.Rp=490;Check(a.Apply(raid with{Id="w"})==0,"rank dedup");
 Check(JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(a)).Raids.Count==3,"persistence");
 Check(State.Coins.Sum()==555,"coins");
 var p=new State{Perks=[1,4]};p.Roll(0);
 p.Apply(raid);Check(p.Xp==1372&&p.Rp==26,"debuff retained after spending");
 p.Perks=[0,1,9,10];p.Apply(raid with{Id="mass",Kills=70,Boss=5});
 Check(p.Rp==86&&p.Summary.Contains("45%"),"both caps");
 p.Apply(raid with{Id="lost",Result="KILLED",Kills=4,Boss=1});
 Check(p.Rp==94&&p.Summary.Contains("+270"),"death credit");
 Check(!State.Valid([10,11])&&!State.Valid([10,12])&&State.Valid([0,1,12]),"new conflicts");
 var e=new Engine(null,null,null,null,null,null,null,null,null,null);
 e.OnLoadAsync(default).Wait();
 var life=typeof(Engine).GetCustomAttribute<SPTarkov.DI.Annotations.Injectable>().InjectionType;
 Check(life==SPTarkov.DI.Annotations.InjectionType.Singleton,"Engine singleton");
 var user=new SPTarkov.Server.Core.Models.Common.MongoId();
 foreach(string action in new[]{"lobby","event"}){
  var reply=JsonSerializer.Deserialize<JsonElement>(Echo.Engine.RouteRequest(user,new Input{Action=action}).GetAwaiter().GetResult());
  Check(reply.GetProperty("kind").GetInt32()==-1&&(action=="lobby"||reply.GetProperty("reason").GetString()=="no-raid-ticket"),"Route "+action+" returned JSON");
 }
 var parser=new SPTarkov.Server.Core.Utils.JsonUtil([new SPTarkov.Server.Core.Utils.Json.SptJsonConverterRegistrator()]);
 var db=parser.DeserializeFromFile<SPTarkov.Server.Core.Models.Eft.Seasons.SeasonalPerksResponse>(System.Environment.GetEnvironmentVariable("ROT_RUNTIME") + @"\SPT_Data\database\season\perks.json");
 int original=db.Personal.Count;
 SkillPresets.Load(db);
 {
 var state=new State{Perks=[30]};
 var all=Enum.GetValues<SPTarkov.Server.Core.Models.Enums.SkillTypes>().Distinct().Select(id=>new SPTarkov.Server.Core.Models.Eft.Common.Tables.CommonSkill{Id=id,Progress=123.25}).ToList();
 var str=all.Single(v=>v.Id.ToString()=="Strength");
 var end=all.Single(v=>v.Id.ToString()=="Endurance");
 var craft=all.Single(v=>v.Id.ToString()=="Crafting");
 end.Progress=3100;
 void Apply(bool live=true){
  if(!SkillPresets.Plan(state,all,live,out var change))throw new Exception("preset planning");
  change?.Invoke();
 }
 Apply();
 Check(str.Progress==1500&&end.Progress==3100&&craft.Progress==123.25,"preset floor");
 state=JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(state));
 Check(SkillPresets.Plan(state,all,true,out var repeat)&&repeat==null,"preset reload");
 str.Progress+=17.5;state.Perks=[31];Apply();
 Check(str.Progress==2500&&end.Progress==2500&&craft.Progress==123.25&&state.SkillBackup.Count==35,"preset freeze");
 craft.Progress+=100;str.Progress+=100;Apply();
 Check(craft.Progress==123.25&&str.Progress==2500,"freeze rollback");
 state.Perks=[];Apply();
 Check(str.Progress==140.75&&end.Progress==3100&&state.SkillBackup.Count==0,"preset restore");
 state.PerkMode=2;state.Perks=[31];Apply();Check(str.Progress==3000,"preset S2 fixed");
 state.Perks=[30];Apply();Check(str.Progress==2000,"preset S2 floor");
 Apply(false);Check(str.Progress==140.75&&end.Progress==3100,"preset expiry");
 var sniper=all.Single(v=>v.Id.ToString()=="Sniper");
 var charisma=all.Single(v=>v.Id.ToString()=="Charisma");
 state.PerkMode=1;state.Perks=[21,30,14];Apply();
 Check(sniper.Progress==2500&&str.Progress==1500&&state.SkillBackup["Charisma"].Frozen,"S1 shooter combined");
 sniper.Progress+=16;charisma.Progress+=100;Apply();
 Check(sniper.Progress==2516&&charisma.Progress==123.25,"gain and freeze");
 state.PerkMode=2;state.Perks=[21,36,37,38];Apply();
 Check(sniper.Progress==5100&&craft.Progress==4000&&all.Count(v=>v.Progress==4000)==3,"S2 shooter and specialists");
 craft.Progress+=10;Apply();Apply(false);
 Check(sniper.Progress==139.25&&craft.Progress==133.25&&state.SkillBackup.Count==0,"specialists restore");
 state.Perks=[31,36];Apply();Check(craft.Progress==4000&&state.SkillBackup["Crafting"].Frozen,"combined frozen craft");
 state.Perks=[];Apply();
 state.PerkMode=2;state.Perks=[13];Apply();
 double before31=str.Progress;str.Progress+=10;Apply();Check(str.Progress==before31,"no XP");
 state.Perks=[];Apply();Check(state.SkillBackup.Count==0,"no XP restored");
 sniper.Progress=3900;state.PerkMode=1;state.Perks=[21];Apply();Check(sniper.Progress==3900,"preserve higher sniper");
 state.Perks=[];Apply();
 state.Perks=[30,31];Check(!SkillPresets.Plan(state,all,true,out _),"preset conflict");
 state.Perks=[30];Check(!SkillPresets.Plan(state,new[]{str},true,out _)&&str.Progress==140.75,"preset partial data");
 }
 S2.Install(db);
 var keys312=db.Personal.Single(v=>v.Id.ToString()==S2.Id(28)).Effects.First();
 Check(keys312.Multiplicator==.25&&keys312.KeyTypes.SequenceEqual(new[]{"mechanical","electronic"}),"key types");
 Check(Calendar31.Craft(3600,[14])==2340&&Calendar31.Craft(3600,[15])==900&&Calendar31.Craft(10,[15])==5&&Calendar31.Craft(0,[15])==0&&Calendar31.Craft(3600,[16])==3600,"craft duration");
 Check(new State{Scavs=10,Global=[21]}.Contribution[0]==13,"campaign bonus");
 var random31=new Random(1234);int[] last31=[];
 for(int epoch31=0;epoch31<10000;epoch31++){
  var draw=Calendar31.Draw(random31,last31);
  if(draw.Length!=3||draw.Intersect(last31).Any()||draw.Select(i=>Calendar31.Pool[i].group).Distinct().Count()!=3||Calendar31.Pool[draw[0]].tier==0||draw.Skip(1).Any(i=>Calendar31.Pool[i].tier==2))throw new Exception("invalid rotation");
  if(Calendar31.Draw(random31,last31,false).Contains(23))throw new Exception("infection disabled");
  last31=draw;
 }
 Check(Calendar31.Day(59)==59&&Calendar31.Day(60)==0&&Calendar31.Index(239)==3&&Calendar31.Index(240)==4,"season calendar 10000 draws");
 var beforeCycle=new State{Xp=45000,Rp=2020,Wins=1,Title=0,Raids=["old"],Receipts=["c0-1","picked","medal-0"]};
 var afterCycle=beforeCycle.Advance(1,[9,6,3]);
 Check(afterCycle.History.Single().Xp==45000&&afterCycle.Title==0&&afterCycle.Honors[0]==1&&afterCycle.Xp==0&&afterCycle.Rp==0&&!afterCycle.Receipts.Contains("c0-1")&&afterCycle.Receipts.Contains("medal-0"),"season carry");
 afterCycle.Roll(0);afterCycle.Apply(new Raid("first",1000,0,0,"SURVIVED","bigmap"));
 Check(afterCycle.Report.EventCoins==30&&afterCycle.Rp==24,"global season events");
 afterCycle.Apply(new Raid("second",1000,0,0,"SURVIVED","bigmap"));
 Check(afterCycle.Report.EventCoins==0&&afterCycle.Advance(1,[9,6,3]).History.Count==1,"once per day");
 var live31=Enumerable.Range(0,S2.Cost.Length).Where(i=>S2.Status(i)>0).ToArray();
 Check(live31.Length==48&&S2.Zh.Length==57&&S2.En.Length==57,"merged catalog");
 foreach(int i in live31){
  Check(S2.Valid([i],20)&&!S2.Valid([i,i],40),"valid "+i);
  if(S2.Id(i)!=null)Check(db.Personal.Single(v=>v.Id.ToString()==S2.Id(i)).Effects.Any(v=>v.EffectId!="stub"),"native "+i);
  Check(live31.Where(j=>j!=i).All(j=>S2.Valid([i,j],40)==!S2.Conflict(i,j)&&S2.Conflict(i,j)==S2.Conflict(j,i)),"pairs "+i);
 }
 var old31=new State{Perks=[32,0,26],Receipts=["picked","kappa"],Resets=2};
 old31.MergePerks();Check(old31.Perks.SequenceEqual(new[]{56,0,26})&&old31.ResetCost==0&&old31.Receipts.Contains("kappa"),"old S1");
 var other31=new State{PerkMode=2,Perks=[32,36,31]};other31.MergePerks();
 Check(other31.Perks.Contains(32)&&S2.Valid(other31.Perks)&&other31.ArchivedPerks.Length==3,"old S2");
 old31.Receipts.Add("kappa-lock");Check(old31.Budget([])==-6&&old31.Budget([24])==0,"lock");
 Check(Season.RiskXp(10)==40&&Season.RiskXp(12)==45&&Season.RiskXp(15)==50&&Season.RiskXp(30)==55,"risk curve");
 Check(db.Personal.Count==original+34&&S2.Valid([35,36])&&!S2.Valid([43])&&!S2.Valid([0,4])&&S2.Valid([32])&&!S2.Valid([32,34])&&S2.SoloRate([32])==-.3&&S2.SoloRate([34])==.3&&!S2.Valid([100]),"S2 native clones, validation");
 var temp=new State{Perks=[32]};temp.Switch(2);temp.Perks=[35,36];Check(temp.Risk==2,"S2 risk");temp.Switch(1);Check(temp.Perks.Single()==32,"S1 roundtrip");
 EventTests.Run();Mock.Run();Check(new Api(null).CanHandle("/echo/v17/pass",false),"Harmony and route");
 }
}


