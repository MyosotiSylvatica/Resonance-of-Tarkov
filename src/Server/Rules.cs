using System;
using System.Linq;
using System.Collections.Generic;
namespace Echo;
public record Raid(string Id,int Xp,int Kills,int Boss,string Result,string Map,int Event=0,int Infected=0,int Seconds=0,int Pmc=0,int Scav=0);
public record RaidReport(string Map,string Result,int Event,int Kills,int Boss,int Infected,int RaidXp,int Baseline,int Percent,int Bonus,int Survival,int Tasks,int EventXp,int Earned,int Combat,int Outcome,int Delta,int Rp,int EventCoins,int Extra,int Coins,int Xp,int TeamXp=0,int Assist=0,bool Crate=false,int TeamStatus=0,int Members=1,int Returned=1,int Progress=0,int Target=0,int Salary=0,int RiskTc=0,int Bounty=0,int[] Loot=null);
public class State {
 public Dictionary<string,SkillLease> SkillBackup{get;set;}=new();
 public List<SquadResult> TeamLog{get;set;}=new();
 public string LatestGroup{get;set;}="";
 public int[] Delivered{get;set;}=new int[8];
 public Dictionary<int,int> Wages{get;set;}=new();
 public int TeamVersion{get;set;}
 public string TeamNotice{get;set;}="";
 public string PendingReport{get;set;}="";
 public RaidReport Report{get;set;}
 public int Revision{get;set;} public int Xp{get;set;}
 public int Rp{get;set;}
 public int HonorStars{get;set;}
 public int HonorClaimed{get;set;}
 public int BazaarRoll{get;set;}
 public HashSet<int> BazaarSold{get;set;}=new();
 public void UpdateHonor()=>HonorStars=Math.Max(HonorStars,Math.Max(0,Rp-3000)/2000);
 public bool ClaimStar(int star){
  if(star!=HonorClaimed+1||star>HonorStars)return false;
  HonorClaimed=star;return true;
 }
 public int[] Bazaar(string account,int[] prices){
  // Stable per account across server restarts. Each triple is item, discount, final TC.
  int seed=17;
  foreach(char c in account)seed=unchecked(seed*31+c);
  var rng=new Random(unchecked((seed*397+Day)*397+BazaarRoll));
  var pool=new List<int>{140,141,142,143,144,145,146,147,148,149,151,152,16,18,19,20};
  if(Peak>=2)pool.AddRange(new[]{153,154,155});
  if(Peak>=3)pool.AddRange(Enumerable.Range(132,8));
  if(Peak>=4)pool.AddRange(new[]{156,158,159});
  if(Peak>=5&&Level>=60)pool.Add(161);
  if(Peak>=6)pool.AddRange(new[]{17,21,157,160});
  int[] rows=new int[18];
  for(int i=0;i<18;i+=3){
   int k=rng.Next(pool.Count),id=pool[k];pool.RemoveAt(k);
   int off=rng.Next(2,9)*5;
   rows[i]=id;rows[i+1]=off;rows[i+2]=Math.Max(1,(Market.Price(id,prices)*(100-off)+50)/100);
  }
  return rows;
 }
 public bool TradeDaily(string account,int[] prices,int day,int roll,int id,out int cost){
  cost=0;
  if(Peak<1||day!=Day||roll!=BazaarRoll)return false;
  if(id==-1){
   if(roll==int.MaxValue)return false;
   cost=roll==0?0:15;BazaarRoll++;return true;
  }
  var rows=Bazaar(account,prices);
  for(int i=0;i<18;i+=3)if(rows[i]==id&&BazaarSold.Add(id)){cost=rows[i+2];return true;}
  return false;
 }
 public int Peak{get;set;}
 public int PmcKills{get;set;}
 public int Scavs{get;set;}
 public int Zombies{get;set;}
 public int SecondsPlayed{get;set;}
 public int Streak{get;set;}
 public int BestStreak{get;set;}
 public int Missions{get;set;}
 public int Title{get;set;}=-1;
 public int[] Contribution=>[Scavs,Wins,Boss,Zombies,Missions];
 public int Rebirth{get;set;}
 public int Boost=>Math.Clamp(Rebirth,0,5);
 public int WageCap=>50+Boost*5;
 public Dictionary<int,int> RebirthGifts{get;set;}=new();
 public int CampaignCrates=>Receipts.Count(x=>x.StartsWith("cycle-crate-"));
 public int OpDay{get;set;}=-1;
 public int OpFreeDay{get;set;}=-1;
 public bool OpRoom{get;set;}
 public string OpRaid{get;set;}="";
 public int HeavyWins{get;set;}
 public int HeavyKills{get;set;}
 public int HeavyClears{get;set;}
 public int HeavySolo{get;set;}
 public int[] Honors=>[Wins,Scavs,Boss,Zombies,BestStreak,Missions,Maps.Count,PmcKills,CampaignCrates,CampaignCrates,CampaignCrates,Rebirth,Rebirth,Rebirth,HeavyWins,HeavyKills,HeavyClears,HeavySolo];
 public static readonly int[] Threshold=[1,1000,30,500,10,20,7,100,1,3,5,1,3,5,1,300,10,1];
 public int Wins{get;set;}
 public int Kills{get;set;}
 public int Boss{get;set;}
 public bool Elite{get;set;}
 public HashSet<string> Maps{get;set;}=new();
 public HashSet<string> Receipts{get;set;}=new();
 public HashSet<string> Raids{get;set;}=new();
 public int[] Perks{get;set;}=[];
 public int Day{get;set;}=-1;
 public int Week{get;set;}=-1;
 public int Resets{get;set;}
 public int[] Daily{get;set;}=new int[3];
 public int[] Weekly{get;set;}=new int[7];
 public int Stars{get;set;}
 public int PrestigeToday{get;set;}
 public string Last{get;set;}="等待首局 PMC 结算";
 public int Level=>Math.Min(100,Xp/1000);
 public double? FenceBackup{get;set;}
 public int Specialization{get;set;}
 public bool ChooseSpecialization(int id,int previous,int quote,out int cost){
  cost=Specialization==0?0:30;
  if(Level<5||id is <1 or >3||previous!=Specialization||id==previous||cost!=quote)return false;
  Specialization=id;
  return true;
 }
 public int PerkMode{get;set;}=1;
 public int[] OtherPicks{get;set;}=[];
 public void Switch(int mode){
  if(mode==PerkMode)return;
  (OtherPicks,Perks)=(Perks,OtherPicks);
  PerkMode=mode;
 }
 public int Risk=>Perks.Sum(i=>Math.Max(0,PerkMode==2?S2.Cost[i]:Cost[i]));
 public string Summary{get;set;}="";
 public static int[] Cost=Season.Costs;
 public static int[] Goals=[10,2,3000,100,12,30000,3,20,6,5];
 public static int[] Bonuses=[300,400,300,2000,2000,1500,2500,1500,1500,1500];
 public static int[] Coins=[10,15,10,25,15,20,15,30,20,25,20,35,25,30,25,40,30,35,30,100];
 public bool[] Contracts=>[Level>=10,Wins>=10,Kills>=60,Boss>=2,Maps.Count>=4,Stars>=15];
 public int ResetCost=>Resets==0?0:Resets==1?30:Resets==2?60:100;
 public static bool Valid(int[] ids,int extra=0)=>ids!=null&&ids.All(i=>i>=0&&i<Cost.Length)&&ids.Distinct().Count()==ids.Length&&!ids.Any(i=>ids.Any(j=>Season.Conflict(i,j)))&&ids.Sum(i=>Cost[i])+extra>=0;
 public void Roll(int day){
  UpdateHonor();
  if(day!=Day){BazaarRoll=0;BazaarSold.Clear();Day=day;Daily=new int[3];PrestigeToday=0;}
  if(day/7!=Week){Week=day/7;Weekly=new int[7];Delivered=new int[8];Resets=0;}
 }
 public int Apply(Raid raid){
  if(!Raids.Add(raid.Id))return 0;
  bool win=raid.Result=="SURVIVED";
  int kills=raid.Kills,boss=raid.Boss,xp=raid.Xp;
  int percent=Math.Min(40,Risk*5)+Boost*3;
  int baseline=xp/10;
  int bonus=baseline*percent/100;
  int survival=win?100+(Daily[1]==0?300:0):0;
  int earned=baseline+bonus+survival;
  if(win){Wins++;Maps.Add(raid.Map);}
  PmcKills+=raid.Pmc;Scavs+=raid.Scav;Zombies+=raid.Infected;SecondsPlayed+=raid.Seconds;
  Streak=win?Streak+1:0;BestStreak=Math.Max(BestStreak,Streak);
  Kills+=kills;Boss+=boss;
  int[] stats=[kills,win?1:0,xp,kills,win?1:0,xp,boss,1,win&&kills>=3?1:0,win&&xp>=3000?1:0];
  for(int i=0;i<stats.Length;i++){
   int[] counters=i<3?Daily:Weekly;
   int j=i<3?i:i-3;
   if(counters[j]>=Goals[i])continue;
   counters[j]=Math.Min(Goals[i],counters[j]+stats[i]);
   if(counters[j]==Goals[i]){earned+=Bonuses[i];if(i<3)Stars++;}
  }
  int tasks=earned-baseline-bonus-survival;
  bool severe=raid.Event==10&&(win||raid.Result is "KILLED" or "DEAD");
  if(severe){if(win)HeavyWins++;HeavyKills+=Math.Max(0,raid.Infected);}
  int eventXp=raid.Event==2?baseline+bonus+survival:severe?(baseline+bonus+survival)/2:0;
  earned+=eventXp;
  int rank=Math.Min(6,Rp/500);
  int raw=(kills-boss)*2+boss*10;
  int combat=win?Math.Min(40,raw):raid.Result is "KILLED" or "DEAD"?Math.Min(20,raw/2):0;
  int outcome=win?20:raid.Result switch{"RUNNER"=>-5,"MISSINGINACTION"=>-30,"LEFT"=>-40,_=>-new[]{0,5,12,20,30,40,40}[rank]};
  int points=Math.Min(60,combat+outcome);
  int old=Rp;Rp=Math.Max(0,Rp+points);UpdateHonor();
  int eventCoins=0;
  int coins=eventCoins;
  while(Peak<Math.Min(6,Rp/500))coins+=new[]{30,50,80,120,200,200}[Peak++];
  int before=Math.Max(0,Xp-100000)/2000;
  Xp+=earned;
  int extra=Math.Min(50-PrestigeToday,10*(Math.Max(0,Xp-100000)/2000-before));
  PrestigeToday+=extra;
  PendingReport=Guid.NewGuid().ToString("N");
  Report=new(raid.Map,raid.Result,raid.Event,kills,boss,raid.Infected,xp,baseline,percent,bonus,survival,tasks,eventXp,earned,combat,outcome,Rp-old,Rp,eventCoins,extra,coins+extra,Xp);
  Summary=$"基础 {baseline}   减益与转生 +{percent}%（+{bonus}）   撤离 +{survival}   任务 +{tasks}   总计 +{earned} XP\n击杀 {kills}（首领 {boss}） +{combat} RP   战果 {outcome:+0;-0;0} RP   实际 {Rp-old:+0;-0;0} RP   单局上限 60";
  if(severe)Summary+=$"\n重度感染 +50%   +{eventXp} XP";
  if(raid.Event==2)Summary+=$"\n双倍经验 +{eventXp} XP";

  Last=$"{raid.Map} · {raid.Result} · +{earned} XP · {Rp-old:+0;-0;0} RP · +{coins+extra} TC";
  return coins+extra;
 }
}


public static class InfectionLoot {
 static readonly string[][] pool=[
  ["5448fee04bdc2dbc018b4567","57347d7224597744596b4e72","5755356824597772cb798962"],
  ["544fb3f34bdc2d03748b456a","544fb45d4bdc2dee738b4568","5734758f24597738025ee253"],
  ["57347ca924597744596b4e71","5c12613b86f7743bbe2c3f76","5ed51652f6c34d2cc26336a1"],
  ["59faff1d86f7746c51718c9c","5c0530ee86f774697952d952","665732e7ac60f009f270d1ef"],
  ["6a3567f687d90a0deb066c1b"]
 ];
 public static int Tier(bool heavy,int roll)=>heavy
  ?roll<30?3:roll<130?2:roll<530?1:roll<1530?0:-1
  :roll<10?3:roll<60?2:roll<260?1:roll<860?0:-1;
 public static List<string> Roll(int kind,int kills,Random rng,out int[] counts){
  var result=new List<string>();counts=new int[5];
  if(kind is not (1 or 10)||kills<=0)return result;
  bool heavy=kind==10;
  for(int i=1;i<=Math.Min(10000,kills);i++){
   int tier=Tier(heavy,rng.Next(10000));
   if(tier>=0)counts[tier]++;
   if(heavy&&rng.Next(10000)<5)counts[4]++;
   foreach(int step in steps)if(i%step==0){
    int floor=step==100?2:step==50?1:0;
    counts[Math.Max(floor,Tier(heavy,rng.Next(10000)))]++;
   }
  }
  for(int k=4;k>=0;k--){
   counts[k]=Math.Min(counts[k],15-result.Count);
   for(int i=0;i<counts[k];i++)result.Add(pool[k][rng.Next(pool[k].Length)]);
  }
  return result;
 }
 static readonly int[] steps=[20,50,100];
}



public sealed record SkillLease(double Original,double Applied,bool Frozen,double Floor=0);
public static class SkillPresets {
 static string[] fixedIds=Array.Empty<string>(), frozenIds=Array.Empty<string>();
 public static void Load(SPTarkov.Server.Core.Models.Eft.Seasons.SeasonalPerksResponse db){
  var effects=db.Personal.Single(p=>p.Id.ToString()==Season.Ids[31]).Effects;
  fixedIds=effects.Single(e=>e.EffectId=="skill_level_preset").SkillIds.ToArray();
  frozenIds=effects.Single(e=>e.EffectId=="skill_not_growing").SkillIds.ToArray();
 }
 public static bool Plan(State s,IEnumerable<SPTarkov.Server.Core.Models.Eft.Common.Tables.CommonSkill> skills,bool active,out Action commit){
  commit=null;
  bool strong=active&&s.Perks.Contains(30),equal=active&&s.Perks.Contains(31);
  bool s2=s.PerkMode==2;
  var targets=new Dictionary<string,double>();
  if(strong)targets["Strength"]=targets["Endurance"]=s2?2000:1500;
  if(active&&s.Perks.Contains(21))targets["Sniper"]=s2?5100:2500;
  if(active&&s2){
   if(s.Perks.Contains(36))targets["Crafting"]=4000;
   if(s.Perks.Contains(37))targets["Search"]=4000;
   if(s.Perks.Contains(38))targets["TroubleShooting"]=4000;
  }
  if(equal){
   if(fixedIds.Length==0||frozenIds.Length==0||targets.Keys.Any(k=>k!="Crafting"))return false;
   // Crafting is frozen but has no fixed level in Equalizer.
   bool craft=targets.ContainsKey("Crafting");
   foreach(var id in frozenIds)targets[id]=-1;
   foreach(var id in fixedIds)targets[id]=s.PerkMode==2?3000:2500;
   if(craft)targets["Crafting"]=4000;
  }
  if(active&&s.Perks.Contains(14))targets.TryAdd("Charisma",-1);
  if(targets.Count==0&&s.SkillBackup.Count==0)return true;
  if(skills==null)return false;
  var next=new Dictionary<string,SkillLease>();
  var writes=new List<Action>();
  var seen=new HashSet<string>();
  foreach(var skill in skills){
   var id=skill.Id.ToString();
   bool wanted=targets.TryGetValue(id,out double target);
   bool leased=s.SkillBackup.TryGetValue(id,out var saved);
   if(!wanted&&!leased)continue;
   if(!seen.Add(id)||!double.IsFinite(skill.Progress)||skill.Progress<0)return false;
   // Preserve earned XP above the temporary floor, never bank frozen gains.
   double real=!leased?skill.Progress:saved.Original+(saved.Frozen?0:Math.Max(0,skill.Progress-saved.Applied));
   double value=real;
   if(wanted){
    value=equal&&target>=0&&id!="Crafting"?target:Math.Max(real,target);
    bool frozen=equal||target<0;
    if(!frozen&&leased&&!saved.Frozen&&(saved.Floor==target||saved.Floor==0&&saved.Applied==target))
     value=Math.Max(value,Math.Max(saved.Applied,skill.Progress));
    next[id]=new(real,value,frozen,target);
   }
   if(value!=skill.Progress)writes.Add(()=>skill.Progress=value);
  }
  if(next.Count!=targets.Count||s.SkillBackup.Keys.Any(k=>!seen.Contains(k)))return false;
  if(writes.Count>0||next.Count!=s.SkillBackup.Count||next.Any(k=>s.SkillBackup.GetValueOrDefault(k.Key)!=k.Value))
   commit=()=>{foreach(var write in writes)write();s.SkillBackup=next;};
  return true;
 }
}
