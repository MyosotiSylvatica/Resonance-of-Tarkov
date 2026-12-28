using System;
using System.Linq;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Utils;
using Echo;
static class EventTests{
 sealed class NoRoll:Random{public override int Next(int maxValue)=>maxValue-1;}
 sealed class AllRoll:Random{public override int Next(int maxValue)=>0;}
 sealed class Sequence(params int[] rolls):Random{
  int index;
  public override int Next(int maxValue){
   int n=rolls[index++];
   return n>=0&&n<maxValue?n:throw new Exception("Roll range");
  }
 }
 public static void Run(){
  if(Fortune.Draw(1,"SURVIVED",new Sequence(14,3))!=(5,-1)||
     Fortune.Draw(1,"DEAD",new Sequence(15,2,1))!=(0,Market.Boxes[3])||
     Fortune.Draw(1,"KILLED",new Sequence(14,2,0))!=(5,Market.Boxes[0])||
     Fortune.Draw(1,"SURVIVED",new Sequence(15,3))!=(0,-1))throw new Exception("Independent luck rolls");
  if(Fortune.Modifier([26])!=1||Fortune.Modifier([27])!=-1||Fortune.Modifier([])!=0||
     Fortune.Draw(1,"SURVIVED",new AllRoll())!=(5,Market.Boxes[0])||
     Fortune.Draw(1,"KILLED",new AllRoll()).coins!=5||
     Fortune.Draw(1,"RUNNER",new AllRoll())!=(0,-1)||Fortune.Draw(-1,"SURVIVED",new AllRoll())!=(0,-1)||
     Fortune.Draw(1,"DEAD",new NoRoll())!=(0,-1))throw new Exception("Fortune eligibility");
  foreach(int sign in new[]{-1,0,1})foreach(bool heavyTest in new[]{false,true}){
   int endRoll=(heavyTest?1530:860)*(100+sign*15);
   if(InfectionLoot.AdjustedTier(heavyTest,endRoll-1,sign)!=0||InfectionLoot.AdjustedTier(heavyTest,endRoll,sign)!=-1||
      InfectionLoot.Roll(10,100,new NoRoll(),out _,sign).Count!=8||
      InfectionLoot.Roll(10,100,new AllRoll(),out var black,sign).Count!=15||black[4]!=15)throw new Exception("Fortune thresholds");
  }
  Console.WriteLine("Fortune thresholds, eligibility, guarantees and cap passed");
  if(!HordePolicy.InRing(80)||!HordePolicy.InRing(45)||!HordePolicy.InRing(150)||HordePolicy.InRing(151)||HordePolicy.InRing(44)||HordePolicy.Pursue(false,111*111)||!HordePolicy.Pursue(true,400*400)||HordePolicy.Pursue(true,1)||
   HordePolicy.ZoneScore(55,60,80,6,true)>=HordePolicy.ZoneScore(105,110,115,0,false))throw new Exception("UAV zones");
  foreach(bool heavy287 in new[]{true,false}){
   int[] freq=new int[4];
   for(int roll=0;roll<10000;roll++){int t=InfectionLoot.Tier(heavy287,roll);if(t>=0)freq[t]++;}
   if(!freq.SequenceEqual(heavy287?new[]{1000,400,100,30}:new[]{600,200,50,10}))throw new Exception("loot rates");
  }
  if(InfectionLoot.Roll(1,100,new NoRoll(),out var floors).Count!=8||!floors.SequenceEqual(new[]{5,2,1,0,0})||
   InfectionLoot.Roll(10,100,new AllRoll(),out var rare).Count!=15||rare[4]!=15||
   InfectionLoot.Roll(1,100,new AllRoll(),out var basic).Count!=15||basic[4]!=0||
   InfectionLoot.Roll(0,100,new AllRoll(),out _).Count!=0||InfectionLoot.Roll(10,0,new AllRoll(),out _).Count!=0)throw new Exception("loot guarantees");
  Console.WriteLine("Infected loot probabilities, guarantees, cap, exclusions and UAV zone tests passed");
  if(HordePolicy.ZoneScore(24,55,60,0,false)!=float.MaxValue||HordePolicy.ZoneScore(50,180,220,0,false)!=float.MaxValue||
     HordePolicy.ZoneScore(55,55,70,5,true)<=HordePolicy.ZoneScore(45,75,95,0,false))throw new Exception("zone scoring");
  foreach(int humans282 in new[]{1,2})for(int initial=0;initial<=18;initial++)for(int budget282=0;budget282<=10;budget282++){
   int pending282=budget282,n282=initial;
   for(int k=0;k<5;k++){
    int add=HordePolicy.Slice(pending282,n282,humans282);
    if(add<0||add>3)throw new Exception("slice");
    pending282-=add;n282+=add;
   }
   if(n282-initial!=Math.Min(budget282,Math.Max(0,(humans282==1?14:18)-initial)))throw new Exception("capacity");
  }
  Console.WriteLine("Zone safety, spread and 418 wave budgets passed");
  var r28=new Random(1);
  foreach(int h in new[]{1,2,6})for(int n=0;n<12;n++){
   bool party=h>1;int cap=party?18:14;
   if(HordePolicy.Amount(h,0,false,false,n,true)!=(party?10:6)||HordePolicy.Amount(h,0,true,true,n,true)!=(party?5:3))throw new Exception("first and completed wave");
   int batch=HordePolicy.Amount(h,0,true,false,n,true);
   if(batch<(party?6:4)||batch>(party?9:6))throw new Exception("wave size");
   for(int alive=0;alive<=20;alive++)if(HordePolicy.Amount(h,alive,true,false,n,true)>Math.Max(0,cap-alive))throw new Exception("cap");
   int interval28=HordePolicy.Delay(true,party,false,r28);
   if(interval28<(party?15:18)||interval28>(party?25:29)||HordePolicy.Delay(true,party,true,r28) is <35 or >50||HordePolicy.Delay(false,party,true,r28) is <90 or >120)throw new Exception("interval");
  }
  var sync=new SyncWindow();sync.Begin(0);
  if(sync.StartRequest(0,false)||!sync.StartRequest(1,false)||sync.StartRequest(5,true)||sync.StartRequest(15,true)||sync.Sent!=1||!sync.Expired(25))throw new Exception("slow sync");
  sync.Begin(0);for(int k=0;k<25;k++)sync.StartRequest(k,false);
  if(sync.Sent!=5)throw new Exception("retry count");
  sync.Stop();if(sync.StartRequest(30,false))throw new Exception("late request");
  Console.WriteLine("Slow network, retry cap and timeout passed");
  var parser=new JsonUtil([new SPTarkov.Server.Core.Utils.Json.SptJsonConverterRegistrator()]);
  var data=System.Environment.GetEnvironmentVariable("ROT_RUNTIME") + @"/SPT_Data/";
  var config=parser.DeserializeFromFile<SeasonalEventConfig>(data+"configs/seasonalevents.json");
  var loc=parser.DeserializeFromFile<LocationBase>(data+"database/locations/bigmap/base.json");
  foreach(var role281 in new[]{"infectedassault","infectedscreamer","infectedpmc","infectedcivil","infectedlaborant","infectedtagilla","assault","pmcusec"}){
   var bot281=parser.DeserializeFromFile<SPTarkov.Server.Core.Models.Eft.Common.Tables.BotType>(data+"database/bots/types/"+role281+".json");
   var original281=bot281.BotHealth.BodyParts.ToArray();
   bool change281=role281.StartsWith("infected")&&role281!="infectedtagilla";
   int count281=InfectedVitals.Apply(role281,bot281);
   if(count281!=(change281?original281.Length:0))throw new Exception("role "+role281);
   InfectedVitals.Apply(role281,bot281);
   foreach(var (old281,new281) in original281.Zip(bot281.BotHealth.BodyParts)){
    if(!change281&&old281!=new281||old281.LeftArm!=new281.LeftArm||old281.RightArm!=new281.RightArm||old281.LeftLeg!=new281.LeftLeg||old281.RightLeg!=new281.RightLeg||old281.Stomach!=new281.Stomach)throw new Exception("unrelated health changed");
    if(change281&&(new281.Head.Max!=Math.Min(old281.Head.Max,45)||new281.Chest.Max!=Math.Min(old281.Chest.Max,120)||new281.Head.Min!=Math.Min(old281.Head.Min,45)||new281.Chest.Min!=Math.Min(old281.Chest.Min,120)))throw new Exception("limits "+role281);
   }
   Console.WriteLine("health presets "+role281+" "+count281);
  }
  var odds=new EventOdds();
  if(Enumerable.Range(0,100).Count(r=>odds.Pick(r,true)==1)!=15||Enumerable.Range(0,100).Count(r=>odds.Pick(r,true)==2)!=20||Enumerable.Range(0,100).Count(r=>odds.Pick(r,false)==1)!=0)throw new Exception("odds");
  if(Enumerable.Range(0,100).Any(x=>odds.Pick(x,true)==10||odds.Pick(x,true,false) is 1 or 10))throw new Exception("default infection map and booking");
  for(int cap=1;cap<=18;cap++)for(int alive=0;alive<=20;alive++)if(HordePolicy.Amount(2,alive,true,false,3,true,cap)>Math.Max(0,cap-alive)||HordePolicy.Slice(9,alive,2,cap)>Math.Max(0,cap-alive))throw new Exception("custom infection limit");
  odds.RandomHeavy=true;
  if(Enumerable.Range(0,100).Count(x=>odds.Pick(x,true)==10)!=5||Enumerable.Range(0,100).Any(x=>odds.Pick(x,true,false)==10||odds.Pick(x,false)==10))throw new Exception("heavy odds");
  foreach(bool normalOn in new[]{false,true})foreach(bool heavyOn in new[]{false,true}){
   var flags=new EventOdds{RandomHeavy=true,EnableInfectedZone=normalOn,EnableHeavyInfectedZone=heavyOn};
   for(int n=0;n<100;n++){
    int baseline=odds.Pick(n,true);
    if(flags.Pick(n,true)!=(baseline==1&&!normalOn||baseline==10&&!heavyOn?0:baseline))throw new Exception("infection toggle odds");
   }
   if(new RaidEvents(flags,config).AllowSelection!=heavyOn)throw new Exception("manual toggle");
  }
  var legacyFile=System.IO.Path.GetTempFileName();
  try{
   System.IO.File.WriteAllText(legacyFile,"{\"InfectionPercent\":32,\"EnableInfectedZone\":false,\"Custom\":9}");
   var migrated=EventOdds.Load(legacyFile);
   if(migrated.EnableInfectedZone||!migrated.EnableHeavyInfectedZone||migrated.InfectionPercent!=32||!System.IO.File.ReadAllText(legacyFile).Contains("Custom")||!System.IO.File.ReadAllText(legacyFile).Contains("EnableHeavyInfectedZone"))throw new Exception("settings migration");
  }finally{System.IO.File.Delete(legacyFile);}
  var offEvents=new RaidEvents(new EventOdds{EnableInfectedZone=false,EnableHeavyInfectedZone=false,DoubleXpPercent=0,InfectionPercent=100},config);
  string lead=new string('e',24),mate=new string('f',24);
  foreach(var who in new[]{mate,lead}){
   offEvents.Sync(who,lead,"ABC123",true);
   var reply=new StartLocalRaidResponseData{ServerId=who,LocationLoot=loc};
   offEvents.Start(who,who,new(){Location="bigmap",PlayerSide="Pmc"},reply,true,_=>throw new Exception("disabled reservation consumed"));
   if(!ReferenceEquals(reply.LocationLoot,loc)||offEvents.Lookup(who,who)!=0)throw new Exception("disabled raid");
  }
  foreach(var who in new[]{lead,mate})if(offEvents.Sync(who,lead,"ABC123",false)!=0)throw new Exception("disabled Fika infection");
  Console.WriteLine("Infection switches, legacy migration, manual selection and Fika guest-first passed");
  var heavyOdds=new EventOdds{DoubleXpPercent=0,InfectionPercent=0,CoopPercent=0,RandomHeavy=true,HeavyInfectionPercent=100};
  heavyOdds.Validate();
  var severe=new RaidEvents(heavyOdds,config);
  int outdoor=0;
  foreach(var map24 in config.EventBossSpawns["halloweenzombies"].Keys){
   var original24=parser.DeserializeFromFile<LocationBase>(data+"database/locations/"+map24+"/base.json");
   var response24=new StartLocalRaidResponseData{ServerId=map24,LocationLoot=original24};
   int wavesBefore=original24.Waves?.Count??0,bossBefore=original24.BossLocationSpawn.Count;
   severe.Start("test24","test24",new(){Location=map24,PlayerSide="Pmc"},response24,true);
   if(map24.StartsWith("factory")){
    if(severe.Lookup("test24",map24)!=0)throw new Exception("heavy indoor");continue;
   }
   var edited=response24.LocationLoot;
   if(severe.Lookup("test24",map24)!=10||edited.Waves.Count!=0||edited.MinMaxBots.Count!=0||edited.NewSpawn||edited.OldSpawn||
    edited.BossLocationSpawn.Count<1||edited.BossLocationSpawn.Any(x=>!x.BossName.StartsWith("infected")||!x.BossEscortType.StartsWith("infected"))||
    (original24.Waves?.Count??0)!=wavesBefore||original24.BossLocationSpawn.Count!=bossBefore||original24.Events.Halloween2024.InfectionPercentage>0)throw new Exception("heavy isolation "+map24);
   outdoor++;
  }
  var early24=new SquadResult("heavy",2,10,"SURVIVED",0,0,13,900,false,0,1);
  var dead24=early24 with{Outcome="KILLED",Infected=55};
  var survivor24=new State();var lost24=new State();
  if(Coop.Evaluate(survivor24,early24,[early24],2).Tc!=28)throw new Exception("heavy partial");
  var loaded24=System.Text.Json.JsonSerializer.Deserialize<SquadResult>(System.Text.Json.JsonSerializer.Serialize(early24));
  SquadResult[] team24=[loaded24,dead24];
  if(Coop.Evaluate(survivor24,loaded24,team24,3).Tc!=47||Coop.Evaluate(lost24,dead24,team24,3).Tc!=30||
    Coop.Evaluate(survivor24,loaded24,team24,4).Tc!=0||survivor24.Missions!=1)throw new Exception("heavy cap");
  if(survivor24.Xp!=1500||lost24.Xp!=1500||survivor24.HeavyClears!=1||lost24.HeavyClears!=0||survivor24.HeavySolo!=0)throw new Exception("squad stages");
  foreach(var n27 in new[]{0,4,5,9,10,19,20,29,30,90}){
   var solo27=new SquadResult("solo",1,10,"SURVIVED",0,0,n27,600,false,0,1);
   var st27=new State();
   var a27=Coop.Evaluate(st27,solo27,[solo27],3);
   if(a27.Tc!=Math.Min(60,2*n27)+15||a27.Xp!=(n27<5?0:n27<10?500:1500)||a27.Box!=(n27>=20?112:-1)||a27.SecondBox!=(n27>=30?120:-1)||st27.HeavySolo!=(n27>=30?1:0))throw new Exception("solo "+n27);
   var dupe27=Coop.Evaluate(st27,solo27,[solo27],4);
   if(dupe27.Tc+dupe27.Xp!=0||dupe27.Box!=-1||dupe27.SecondBox!=-1)throw new Exception("duplicate");
  }
  var pass27=new State();pass27.Roll(0);
  var raid27=new Raid("h27",6000,0,0,"SURVIVED","bigmap",10,300);
  pass27.Apply(raid27);pass27.Apply(raid27);
  if(pass27.Report.EventXp!=500||pass27.Honors[14]!=1||pass27.Honors[15]!=300)throw new Exception("heavy XP and titles");
  var left24=new SquadResult("quit",1,10,"LEFT",0,0,120,900,false,0,2);
  if(Coop.Evaluate(new State(),left24,[left24],3).Tc!=0)throw new Exception("heavy quit");
  Console.WriteLine("Heavy infection maps="+outdoor+"; isolation, partial, reload, death, cap, quit passed");
  odds.InfectionPercent=100;odds.DoubleXpPercent=0;
  var events=new RaidEvents(odds,config);
  int checkedMaps=0;
  foreach(var map in config.EventBossSpawns["halloweenzombies"].Keys){
   var path=data+"database/locations/"+map+"/base.json";
   if(!System.IO.File.Exists(path))continue;
   var origin=parser.DeserializeFromFile<LocationBase>(path);
   var resp=new StartLocalRaidResponseData{ServerId=map,LocationLoot=origin};
   events.Start("maptest","maptest",new(){Location=map,PlayerSide="Pmc"},resp,true);
   if(map.StartsWith("factory")||map=="laboratory"){
    if(events.Lookup("maptest",map)!=0||!ReferenceEquals(resp.LocationLoot,origin))throw new Exception("excluded map");
    continue;
   }
   if(resp.LocationLoot.Waves.Any(w=>w.WildSpawnType.ToString().ToLowerInvariant() is not ("pmcusec" or "pmcbear"))||resp.LocationLoot.MinMaxBots.Count!=0||resp.LocationLoot.Events.Halloween2024.MinSpawnDistToPlayer!=45)throw new Exception("ordinary spawn filtering");
   var added=resp.LocationLoot.BossLocationSpawn.Skip(origin.BossLocationSpawn.Count).ToArray();
   if(added.Length==0||added[0].BossName!="infectedAssault"||added[0].BossChance!=100||added[0].BossEscortType!="infectedAssault"||added[0].BossEscortAmount!="2"||added[0].ForceSpawn==true)throw new Exception("missing initial infected "+map);
   if(added.Length>2||added.Any(x=>x.IgnoreMaxBots==true))throw new Exception("spawn limits");
   if(events.Lookup("maptest",map)!=1||resp.LocationLoot.Events.Halloween2024.InfectionPercentage!=22||origin.Events.Halloween2024.InfectionPercentage>0||object.ReferenceEquals(origin,resp.LocationLoot))throw new Exception("map isolation "+map);
   checkedMaps++;
  }
  Console.WriteLine("Ordinary location response isolation: "+checkedMaps);
  var request=new StartLocalRaidRequestData{Location="bigmap",PlayerSide="Pmc"};
  string host="1234567890abcdef12345678";
  StartLocalRaidResponseData Start(string user,string id){
   var response=new StartLocalRaidResponseData{ServerId=id,LocationLoot=loc with{}};
   events.Start(user,user,request,response,true);return response;
  }
  events.Sync(host,host,"ABCDEF",true);
  var one=Start(host,"A");
  odds.InfectionPercent=0;odds.DoubleXpPercent=100;
  events.Sync("guest",host,"ABCDEF",true);
  var two=Start("guest","B");
  if(events.Sync("guest",host,"ABCDEF",false)!=1||events.Lookup("guest","B")!=1||events.Lookup("guest","x")!=0)throw new Exception("room");
  if(two.LocationLoot.Events.Halloween2024.InfectionPercentage!=22||one.LocationLoot.BossLocationSpawn.Count<=loc.BossLocationSpawn.Count||loc.Events.Halloween2024.InfectionPercentage>0)throw new Exception("location isolation");
  {
   var raw=loc.BossLocationSpawn.First();
   var baseline318=loc with{BossLocationSpawn=[
    raw with{BossName="bossBully",BossChance=75},raw with{BossName="bossPartisan",BossChance=25},
    raw with{BossName="bossZryachiy",BossChance=55},raw with{BossName="infectedCivil",BossChance=80}]};
   var sim318=new RaidEvents(new EventOdds{DoubleXpPercent=0,InfectionPercent=100},config);
   var copy=new StartLocalRaidResponseData{ServerId="test318",LocationLoot=baseline318};
   sim318.Start("test318","test318",request,copy,true);
   var result318=copy.LocationLoot;
   if(!result318.BossLocationSpawn.Take(4).Select(x=>x.BossChance).SequenceEqual(new double?[]{59,0,55,80})||
      baseline318.BossLocationSpawn[0].BossChance!=75||baseline318.BossLocationSpawn[1].BossChance!=25)
    throw new Exception("Halloween scaling or exclusions");
   var relations=result318.BotLocationModifier.AdditionalHostilitySettings;
   if(relations.Single(x=>x.BotRole=="infectedScreamer").AlwaysEnemies.Contains("assault")||
      !loc.BotLocationModifier.AdditionalHostilitySettings.Single(x=>x.BotRole=="infectedScreamer").AlwaysEnemies.Contains("assault")||
      !relations.Any(x=>x.BotRole=="pmcBEAR"))throw new Exception("Halloween hostility isolation");
   sim318.Start("test318","test318",request,copy,true);
   if(!ReferenceEquals(result318,copy.LocationLoot)||result318.BossLocationSpawn[0].BossChance!=59)
    throw new Exception("Halloween repeat scaling");
   if(!one.LocationLoot.BossLocationSpawn.Select(x=>x.BossChance).SequenceEqual(two.LocationLoot.BossLocationSpawn.Select(x=>x.BossChance)))
    throw new Exception("Fika host and guest wave mismatch");
   Console.WriteLine("Halloween scaling, exclusions, hostility isolation, repeat start and Fika parity passed");
  }
  events.Sync(host,host,"ABCDEF",false);
  if(events.Solo(host,"A")||events.Solo("guest","B"))throw new Exception("group marked solo");
  var token22=events.Token(host);
  if(events.InfectionProgress(host,token22,7)!=(7,30)||events.InfectionProgress("guest",token22,5)!=(12,30)
   ||events.InfectionProgress(host,token22,7)!=(12,30)||events.InfectionProgress(host,token22,3)!=(12,30)
   ||events.InfectionProgress(host,"other",9)!=(0,0))throw new Exception("infection progress");
  if(HordePolicy.Amount(1,3,false,false,0)!=2||HordePolicy.Amount(2,3,false,false,0)!=5||
     HordePolicy.Amount(1,10,true,false,3)!=0||HordePolicy.Amount(2,15,true,false,3)!=1||
     HordePolicy.Amount(1,0,true,true,2)!=2||HordePolicy.Amount(0,0,true,false,2)!=0)throw new Exception("wave limits");
  for(int humans=1;humans<=4;humans++)for(int alive=0;alive<=16;alive++)for(int n=0;n<12;n++){
   int cap=humans==1?10:16;
   int size=HordePolicy.Amount(humans,alive,true,false,n);
   if(size<0||size>Math.Max(0,cap-alive)||size>(humans==1?5:8))throw new Exception("dynamic wave");
  }
  Console.WriteLine("Horde budget, duplicate, team and token checks passed");
  Start("solo","SO");if(events.Solo("solo","SO"))throw new Exception("unbound");
  events.Sync("solo","","",false);if(!events.Solo("solo","SO")||events.Solo("solo","bad"))throw new Exception("solo");
  Start("guest2","C");if(events.Sync("guest2",host,"ABCDEF",false)!=1)throw new Exception("late sync");
  Start(host,"D");if(events.Lookup(host,"D")!=2)throw new Exception("new raid");
  events.Sync("early",host,"ZZZZZZ",true);
  Start("early","F");
  odds.DoubleXpPercent=0;odds.InfectionPercent=100;
  var hostMap=Start(host,"G");
  if(hostMap.LocationLoot.Events.Halloween2024.InfectionPercentage!=22||events.Sync(host,host,"ZZZZZZ",false)!=1||events.Sync("early",host,"ZZZZZZ",false)!=1||events.Lookup("early","F")!=1)throw new Exception("guest before host");
  odds.HeavyInfectionPercent=0;odds.CoopPercent=0;odds.InfectionPercent=0;Start(host,"H");if(events.Lookup(host,"H")!=0)throw new Exception("normal");
  events.Sync("first",host,"A1B2C3",true);events.Sync(host,host,"A1B2C3",true);
  odds.InfectionPercent=100;var first=Start("first","I");
  odds.InfectionPercent=0;odds.DoubleXpPercent=100;
  var later=Start(host,"J");
  if(events.Sync("first",host,"A1B2C3",false)!=1||events.Sync(host,host,"A1B2C3",false)!=1||later.LocationLoot.Events.Halloween2024.InfectionPercentage!=22||events.Solo(host,"J"))throw new Exception("guest-first room roll");
  request.PlayerSide="Savage";Start(host,"E");if(events.Lookup(host,"E")!=0)throw new Exception("scav");
  var medical=new RaidEvents(new EventOdds{InfectionPercent=0,DoubleXpPercent=0,CoopPercent=100},config);
  request.PlayerSide="Pmc";
  for(int i=0;i<300;i++){
   medical.Start(host,host,request,new(){ServerId="med",LocationLoot=loc},true);
   if(medical.Lookup(host,"med")==6)break;
   medical.Start(host,host,request,new(){ServerId="other",LocationLoot=loc},true);
  }
  medical.Sync(host,"","",false);
  if(medical.Aid(host,"wrong","solo")||medical.Aid(host,medical.Token(host),"stranger")||!medical.Aid(host,medical.Token(host),"solo"))throw new Exception("medical binding");
  var s=new State();
  var raid=new Raid("a",6000,3,0,"SURVIVED","bigmap",2);
  s.Apply(raid);if(s.Xp!=2300||s.Rp!=26)throw new Exception("double "+s.Xp);
  if(s.Report.Earned!=2300||s.Report.Delta!=26||s.Report.EventXp!=1000)throw new Exception("report totals");
  var zombie=raid with{Id="b",Event=1,Infected=200,Kills=0};
  if(s.Apply(zombie)!=0||s.Apply(zombie)!=0||s.Kills!=3)throw new Exception("infected");
  if(s.Report.EventCoins!=0||s.Report.Coins!=0)throw new Exception("report coins");
  if(s.Apply(zombie with{Id="c",Result="KILLED"})!=0||s.Report.EventCoins!=0||s.Report.Coins!=0)throw new Exception("death report");
  SquadResult Row(int k,string outcome="SURVIVED",int size=2)=>new("group",size,k,outcome,4,1,10,900,true,58,1);
  foreach(int k in new[]{1,3,4,5,6,7,8}){
   var a=Row(k);var b=Row(k) with{Infected=20,Kills=6};var st=new State();
   var reward=Coop.Evaluate(st,a,[a,b],100);
   if(!reward.Complete||reward.Rp!=2||!a.Paid||k==7&&reward.Xp!=500||k==8&&reward.Box<0)throw new Exception("team "+k);
   var duplicate=Coop.Evaluate(st,a,[a,b],101);
   if(duplicate.Tc!=0||duplicate.Rp!=0||duplicate.Box!=-1||duplicate.Xp!=0)throw new Exception("duplicate");
   var solo=Row(k,size:1);
   Coop.Evaluate(new State(),solo,[solo],100);
   if(!solo.Paid)throw new Exception("solo "+k);
  }
  var wait=Row(5);
  if(Coop.Evaluate(new State(),wait,[wait],10).Complete||!Coop.Evaluate(new State(),wait,[wait],15000).Complete||wait.Paid)throw new Exception("disconnect");
  var dead=Row(7,"DEAD");if(Coop.Evaluate(new State(),dead,[dead,Row(7)],10).Xp!=250)throw new Exception("half");
  var alone=Row(1);if(Coop.Evaluate(new State(),alone,[alone,Row(1) with{Group="other",Infected=99}],10).Tc!=0)throw new Exception("isolation");
  Console.WriteLine("All cooperative goals, solo, half XP, cap, timeout and room isolation passed");
  Console.WriteLine("Raid events: odds, map isolation, Fika room matching, XP, TC and duplicate tests passed");
 }
}





