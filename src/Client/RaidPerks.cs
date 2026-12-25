using System;
using System.Linq;
using System.Text.Json;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.HealthSystem;
using EFT.UI;
using EFT.UI.Matchmaker;
using HarmonyLib;
using UnityEngine;
namespace Echo;
internal static class RaidPerks {
 static volatile int[] selected=Array.Empty<int>();
 static Player local;
 static int role;
 static bool initialized;
 static float sprintFactor=1f;
 internal static bool Recon=>role==3&&local&&local.IsYourPlayer&&local.HealthController?.IsAlive==true;
 internal static void EndRaid(){initialized=false;role=0;sprintFactor=1f;Clear();}
 internal static void BeginRaid(JsonElement state){
  if(initialized)return;
  Sync(state);
  if(!state.TryGetProperty("Specialization",out var raw))return;
  role=raw.GetInt32();initialized=true;
  bool sprint=state.GetProperty("Perks").EnumerateArray().Any(v=>v.GetInt32()==8);
  float perk=sprint?(state.GetProperty("PerkMode").GetInt32()==2?1.15f:1.05f):1f;
  sprintFactor=role==1?.92f:role==2?Math.Min(1.08f,1.15f/perk):1f;
 }
 static void Incoming(ActiveHealthController __instance,ref float __1,EFT.Ballistics.DamageInfo __2){
  if(role!=1||!local||__instance.Player!=local||__1<=0||__2==null)return;
  if(__2.DamageType is EDamageType.Bullet or EDamageType.Blunt or EDamageType.Melee or EDamageType.Explosion or EDamageType.GrenadeFragment or EDamageType.Landmine or EDamageType.Sniper or EDamageType.Impact or EDamageType.Btr or EDamageType.Artillery or EDamageType.ThermobaricExplosion or EDamageType.MachineGunner or EDamageType.SniperBlackDivision)__1*=.85f;
 }
 static void Walk(MovementContext __instance,ref float __result){
  if((role==1||role==2)&&local&&body!=null&&local.MovementContext?.Pointer==__instance.Pointer&&!body.Sprinting)__result*=role==1?.92f:1.08f;
 }
 static void Fire(ShotEffector __instance,ref float __0){
  if(role==2&&local&&local.ProceduralWeaponAnimation?.Shootingg?.Pointer==__instance.Pointer)__0*=.85f;
 }
 static void Handle(EFT.InventoryLogic.Weapon __instance,ref float __result){
  if(role==3&&local&&local.HandsController?.Item?.Pointer==__instance.Pointer)__result+=20f;
 }
 // Modify only the local PMC's two magazine skill multipliers; never edit global configuration.
 sealed class Drill{
  SkillManager.FloatBuff target;
  float original,adjusted;
  public void Release(){
   var old=target;target=null;
   if(old==null)return;
   try{if(old.Value==adjusted)old.Value=original;}
   catch(Exception e){UnityEngine.Debug.LogWarning("[Resonance] Mag drill cleanup: "+e.Message);}
  }
  public void Apply(SkillManager.FloatBuff next){
   if(next==null)return;
   if(target?.Pointer!=next.Pointer){Release();target=next;}
   else if(next.Value==adjusted)return;
   original=next.Value;
   adjusted=(1f+original)*1.15f-1f;
   next.Value=adjusted;
  }
 }
 static readonly Drill load=new(),unload=new();
 static PhysicalBase body;
 static float aim=-1,nextShake,noise,voice,next;
 static readonly System.Random rng=new();
 static bool Has(int i)=>Array.IndexOf(selected,i)>=0;
 public static void Sync(JsonElement state){
  if(state.TryGetProperty("PerkMode",out var mode))
   selected=mode.GetInt32()==2?state.GetProperty("Perks").EnumerateArray().Select(p=>p.GetInt32()).ToArray():Array.Empty<int>();
 }
 public static void Web(string text){
  try{
   var root=JsonSerializer.Deserialize<JsonElement>(text);
   if(root.ValueKind==JsonValueKind.String)root=JsonSerializer.Deserialize<JsonElement>(root.GetString());
   if(root.TryGetProperty("s",out var s))Sync(s);
  }catch(Exception){}
 }
 public static void Install(Action<string> log){
  var h=new Harmony("sptecho.seasons.personal");
  void Patch(Type t,string name,string handler,bool after=false,Type[] args=null){
   try{
    var method=AccessTools.Method(t,name,args)??throw new MissingMethodException(name);
    var hook=new HarmonyMethod(typeof(RaidPerks),handler);
    if(after)h.Patch(method,postfix:hook);else h.Patch(method,prefix:hook);
   }catch(Exception e){log(handler+" unavailable: "+e.Message);}
  }
  Patch(typeof(MatchMakerSideSelectionScreen),"get_ScavAvailable",nameof(Scav),true);
  Patch(typeof(MatchMakerSideSelectionScreen),"SetSelectedSide",nameof(Side));
  Patch(typeof(ActiveHealthController),"DoBleed",nameof(Bleed),false,new[]{typeof(bool),typeof(EBodyPart)});
  Patch(typeof(PhysicalBase),"UpdateWeightLimits",nameof(Weight),true);
  Patch(typeof(ActiveHealthController),"ApplyDamage",nameof(Incoming),false,new[]{typeof(EBodyPart),typeof(float),typeof(EFT.Ballistics.DamageInfo)});
  Patch(typeof(MovementContext),"get_CharacterMovementSpeed",nameof(Walk),true);
  Patch(typeof(ShotEffector),"Process",nameof(Fire),false,new[]{typeof(float)});
  Patch(typeof(EFT.InventoryLogic.Weapon),"get_ErgonomicsTotal",nameof(Handle),true);
  Patch(typeof(PhysicalBase),"get_SprintSpeed",nameof(Speed),true);
 }
 static void Scav(ref bool __result){if(Has(45))__result=false;}
 static void Side(ref ESideType __0){if(Has(45)&&__0!=ESideType.Pmc)__0=ESideType.Pmc;}
 static void Bleed(ActiveHealthController __instance,ref bool __0){
  if(!__0&&Has(47)&&local&&__instance.Player==local)__0=true;
 }
 static bool Mine(PhysicalBase p)=>local&&body!=null&&p.Pointer==body.Pointer;
 static void Speed(PhysicalBase __instance,ref float __result){if(Mine(__instance))__result*=sprintFactor*(Has(52)?.95f:1f);}
 static Vector2 Raise(Vector2 v)=>new Vector2(v.x+(Has(52)?5:0),v.y+(Has(52)?30:0)+(role==1?20:0));
 static Vector2[] applied;
 static void Weight(PhysicalBase __instance){
  if(!Mine(__instance)||role!=1&&!Has(52))return;
  var p=__instance;
  var values=new[]{p.BaseOverweightLimits,p.WalkOverweightLimits,p.SprintOverweightLimits,p.WalkSpeedOverweightLimits};
  for(int i=0;i<4;i++)if(values[i].y>0&&(applied==null||values[i]!=applied[i]))values[i]=Raise(values[i]);
  applied=values;
  p.BaseOverweightLimits=values[0];p.WalkOverweightLimits=values[1];p.SprintOverweightLimits=values[2];p.WalkSpeedOverweightLimits=values[3];
 }
 static void Clear(){load.Release();unload.Release();local=null;body=null;applied=null;aim=-1;}
 public static void Tick(){
  if(role==0&&!Has(39)&&!Has(40)&&!Has(44)&&!Has(47)&&!Has(52)){if(body!=null||local)Clear();return;}
  float now=Time.unscaledTime;
  if(now<next)return;
  next=now+.15f;
  try{
   var world=Singleton<GameWorld>.Instance;
   var p=world?world.MainPlayer:null;
   if(!p||!p.gameObject.activeInHierarchy||!p.IsYourPlayer||p.Profile==null||p.Profile.Side==EPlayerSide.Savage||p.HealthController==null||!p.HealthController.IsAlive){if(body!=null||local)Clear();return;}
   if(p!=local){
    Clear();local=p;noise=now+rng.Next(45,101);voice=now+rng.Next(60,121);nextShake=0;
   }
   if((Has(52)||role==1||role==2)&&body==null&&p.Physical!=null){
    body=p.Physical;Weight(body);body.MarkWeightAsDirty();
   }
   if(role==2&&p.Skills!=null){
    load.Apply(p.Skills.MagDrillsLoadSpeed);unload.Apply(p.Skills.MagDrillsUnloadSpeed);
   }
   if(Has(44)&&p.ProceduralWeaponAnimation?.IsAiming==true){
    if(aim<0)aim=now;
    if(now-aim>=3&&now>=nextShake&&p.ActiveHealthController!=null){
     nextShake=now+2;
     var hp=p.ActiveHealthController;hp.ApplyPerkTremor(2.1f);hp.ApplyPerkTunnelVision(2.1f);hp.ApplyPerkPain(2.1f);
    }
   }else aim=-1;
   if(Has(39)&&now>=noise){
    noise=now+rng.Next(45,101);
    var s=UnityEngine.Object.FindObjectOfType<GUISounds>();
    if(s)s.PlayUISound(new[]{EUISoundType.BackpackOpen,EUISoundType.MenuInstallMag,EUISoundType.MenuOpenContainer}[rng.Next(3)]);
   }
   if(Has(40)&&now>=voice){
    voice=now+rng.Next(60,121);
    p.Say(new[]{EPhraseTrigger.OnMutter,EPhraseTrigger.OnFirstContact,EPhraseTrigger.OnFight}[rng.Next(3)],true,0,default,100,false,default);
   }
  }catch(Exception e){next=now+5;UnityEngine.Debug.LogWarning("[Resonance] "+e.Message);}
 }
}
