using System;
using System.Linq;
using System.IO;
using System.Text.Json;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Seasons;
namespace Echo;
public class PerkRules {
 public int Season{get;set;}=1;
 public bool DisableInsurance{get;set;}
 public bool SkillBoost{get;set;}
 public static PerkRules Load(string dir){
  var path=Path.Combine(dir,"perk-rules.json");
  if(!File.Exists(path))File.WriteAllText(path,JsonSerializer.Serialize(new PerkRules()));
  var r=JsonSerializer.Deserialize<PerkRules>(File.ReadAllText(path));
  if(r?.Season is not (1 or 2))throw new InvalidDataException(path);
  return r;
 }
}
public static class S2 {
 public static readonly int[] Cost=[2,2,1,1,-6,-2,-2,-2,-4,1,5,-5,-6,8,6,2,2,8,-4,-1,-2,-2,-1,1,-8,-4,-1,1,-4,-2,-6,-8,3,6,-1,2,-2,-2,-1,2,2,2,2,2,3,3,4,3,-1,-2,-2,-2,-2,-4,-4,-4];
 public static bool Conflict(int a,int b){
  int x=Math.Min(a,b),y=Math.Max(a,b);
  return y<34&&Season.Conflict(x,y)||(x,y) is (32,34) or (31,37) or (31,38) or (13,36) or (13,37) or (4,47);
 }
 public static double SoloRate(int[] picks)=>picks.Contains(32)?-.30:picks.Contains(34)?.30:0;
 public static int Status(int i)=>i switch{20 or 24 or 32 or 34 or 35 or 42=>2,39 or 40 or 44 or 45 or 47 or 52=>4,18 or 28 or 33 or 38=>3,>=0 and <32 or 36 or 37=>1,_=>0};
 public static bool Valid(int[] ids,int extra=0)=>ids!=null&&ids.All(i=>Status(i)>0)&&ids.Distinct().Count()==ids.Length&&!ids.Any(i=>ids.Any(j=>Conflict(i,j)))&&ids.Sum(i=>Cost[i])+extra>=0;
 public static string Id(int i)=>Status(i) is 1 or 3?"7ec4020000000000000000"+i.ToString("D2"):null;
 public static string[] Native(int mode,int[] picks)=>picks.Select(i=>mode==2?Id(i):Season.Ids[i]).Where(x=>x!=null).ToArray();
 public static readonly string[] Zh="出血概率 +70%|骨折与摔伤 +50%|耗水 +25%|能耗 +20%|出血概率 −100%|骨折 −50% · 摔伤 −30%|耗水 −50%|能耗 −45%|冲刺速度 +15%|医疗消耗 +33%|四肢耐力 −20|耐力消耗 −25%|耐力 +25 · 能耗 −20%|停止技能经验增长|魅力冻结 · 交易涨价 50%|新伤口持续整局|随机 4 项过敏|跳蚤市场仅限 NPC|降低植被阻力和噪音|果汁镇痛 240 秒|每周领取 25000 卢布|栓动步枪预设 51 级|饮食消耗减半|冲刺 −2% · 医疗商九五折|领取一次 Kappa|技能经验 +20%|幸运|厄运|机械钥匙损耗倍率 0.5|鱼罐头回血 +1 持续 600 秒|力量和耐力预设 20 级|技能固定 30 级|外向·单排技能经验 −30%|沿用 S1 安全箱限制|内向·单排技能经验 +30%|禁止维修·关闭商人维修|快速制作·制作 40 级，经验翻倍|顺手牵羊·搜索 40 级，经验翻倍|故障排除·预设 40 级，仍需检查|幻听·每 45–100 秒随机听见装备声|口无遮拦·每 60–120 秒随机喊话|三指·换弹可能掉弹匣|失宠·Fence 声望暂设为 −7，取消恢复|白手起家·清空仓库（禁用）|手抖·瞄准超过 3 秒后颤抖、疼痛、视野收窄|独行·禁止 Scav 出击|期限·限时重置（禁用）|凝血障碍·出血转为重伤|开锁匠·工具开锁|强化安全箱·保留战局标记|裁判施工队·代币建设|好友撤离·使用 Scav 出口|重量级·负重上限 +30 kg，阈值 +5 kg，冲刺 −5%|冷血·降低体温|高级藏身处·预建设施|维和保险·欧元投保".Split('|');
 public static readonly string[] En="Bleed +70%|Fracture and fall +50%|Thirst +25%|Hunger +20%|Bleed −100%|Fracture −50%, fall −30%|Thirst −50%|Energy drain −45%|Sprint +15%|Med use +33%|Limb stamina −20|Stamina use −25%|Stamina +25, hunger −20%|No skill XP|No charisma XP, prices +50%|Persistent fresh wounds|4 random allergies|NPC flea only|Reduced bush noise and drag|Juice pain relief 240s|Claim 25k RUB weekly|Bolt-action preset 51|Half provision use|Sprint −2%, Therapist −5%|Claim Kappa once|Skill XP +20%|Lucky|Unlucky|Mechanical key wear ×0.5|Fish healing +1 for 600s|Strength and endurance 20|Fixed skills 30|Extrovert·Solo skill XP −30%|S1 container limits|Introvert·Solo skill XP +30%|No Repairs·Trader repairs blocked|Fast Crafting·Crafting 40, double XP|Kleptomaniac·Search 40, double XP|Tap, Rack, Roll·Troubleshooting 40, inspect required|Schizo·Gear sounds every 45–100s|Loose Tongue·Voice lines every 60–120s|Three-Fingered·Magazine drops|No Love From Fence·Rep set to −7 until removed|Zero to Hero·Empty stash (disabled)|Shaky Aim·After 3s ADS: tremor, pain, tunnel vision|No Scav Runs·PMC only|Deadline·Timed reset (disabled)|Coagulopathy·Heavy bleeds|Lockpicker·Multitool entry|Enhanced Container·Keep FIR|Ref's Builders·Token builds|Friend's Extract·Scav exits|Heavyweight·+30 kg max, +5 kg threshold, sprint −5%|Cold-Blooded·Lower temperature|Advanced Hideout·Prebuilt facilities|Peacekeeper's Insurance·Euro cover".Split('|');
 public static readonly object Rows=Cost.Select((cost,i)=>new{cost,zh=Zh[i],en=En[i],status=Status(i),conf=Enumerable.Range(0,Cost.Length).Where(j=>Conflict(i,j)).ToArray()}).ToArray();
 public static void Install(SeasonalPerksResponse db){
  var src=Season.Ids.Select(id=>db.Personal.Single(p=>p.Id.ToString()==id)).ToArray();
  var added=Enumerable.Range(0,Cost.Length).Where(i=>Id(i)!=null).Select(i=>{
   var p=src[i>=36?21:i];
   var e=p.Effects.Select(v=>v with{}).ToList();
   void Mult(double m,int k=0)=>e[k].Multiplicator=m;
   switch(i){
    case 0:Mult(1.7);break;case 1:Mult(1.5);Mult(1.5,1);break;
    case 2:Mult(1.25);break;case 4:Mult(0);break;case 5:Mult(.5);Mult(.7,1);break;
    case 6:Mult(.5);break;case 7:Mult(.55);break;case 8:Mult(1.15);break;case 9:Mult(1.33);break;
    case 10:e.RemoveAt(0);e[0].IntValue=-20;break;case 11:Mult(.75);break;case 12:e[0].IntValue=25;break;
    case 13:e.RemoveAt(1);Mult(0);e[0].SkillIds=src[25].Effects[0].SkillIds;break;
    case 14:Mult(1.5,1);break;case 16:e[0].RandomSlotCount=4;break;
    case 19:var a=e[0].SubEffects;e[0].SubEffects=a with{OnPainkillers=a.OnPainkillers with{DurationSeconds=240}};break;
    case 21:e.RemoveAt(1);e[0].IntValue=51;break;case 23:Mult(.98);break;case 25:Mult(1.2);break;
    case 28:Mult(.5);break;
    case 29:var b=e[0].SubEffects;e[0].SubEffects=b with{HealthRegeneration=b.HealthRegeneration with{Amount=1,DurationSeconds=600}};break;
    case 30:e[0].IntValue=20;break;case 31:e[1].IntValue=30;break;
    case 36:case 37:case 38:e[0].IntValue=40;if(i==38)e.RemoveAt(1);foreach(var v in e)v.SkillIds=[i==36?"Crafting":i==37?"Search":"TroubleShooting"];break;
   }
   return p with{Id=new MongoId(Id(i)),Points=Cost[i],Effects=e,MutuallyExclusiveSeasonalPerkIds=Enumerable.Range(0,Cost.Length).Where(j=>Id(j)!=null&&Conflict(i,j)).Select(j=>new MongoId(Id(j))).ToList()};
  }).ToList();
  db.Personal.AddRange(added);
 }
}
