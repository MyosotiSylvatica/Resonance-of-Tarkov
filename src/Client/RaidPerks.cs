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
 static float sprintFactor=1f,walkFactor=1f;
 internal static bool Ready=>initialized;
 internal static BepInEx.Configuration.ConfigEntry<bool> Diagnostics;
 static int traced;
 internal static void Sample(int bit,string label,float before,float after){
  if(Diagnostics?.Value!=true){traced=0;return;}
  if((traced&bit)!=0)return;
  traced|=bit;
  UnityEngine.Debug.Log($"[Resonance] PMC role={role} {label} {before:0.####} -> {after:0.####}");
 }
 internal static bool Recon=>role==3&&local&&local.IsYourPlayer&&local.HealthController?.IsAlive==true;
 internal static void EndRaid(){initialized=false;role=0;sprintFactor=walkFactor=1f;traced=0;Clear();}
 internal static void BeginRaid(JsonElement state){
  if(initialized)return;
  Sync(state);
  if(!state.TryGetProperty("Specialization",out var raw))return;
  var chosen=raw.GetInt32();
  if(chosen is <0 or >3)return;
  bool sprint=state.GetProperty("Perks").EnumerateArray().Any(v=>v.GetInt32()==8);
  bool second=state.GetProperty("PerkMode").GetInt32()==2;
  Clear();role=chosen;
  sprintFactor=RoleEffects.Movement(role,true,sprint,second,Has(52));
  walkFactor=RoleEffects.Movement(role,false,sprint,second,false);
  initialized=true;next=0;
  Sample(1,"loadout",0,role);
 }
 static void Incoming(ActiveHealthController __instance,ref float __1,EFT.Ballistics.DamageInfo __2){
  if(role!=1||!local||__instance.Player!=local||__1<=0||__2==null)return;
  if(__2.DamageType is EDamageType.Bullet or EDamageType.Blunt or EDamageType.Melee or EDamageType.Explosion or EDamageType.GrenadeFragment or EDamageType.Landmine or EDamageType.Sniper or EDamageType.Impact or EDamageType.Btr or EDamageType.Artillery or EDamageType.ThermobaricExplosion or EDamageType.MachineGunner or EDamageType.SniperBlackDivision){
   Sample(2,"direct damage",__1,__1*.85f);__1*=.85f;
  }
 }
 static void Motion(MovementContext __instance,ref Vector3 __0){
  if(!initialized||(walkFactor==1f&&sprintFactor==1f)||!local||local.MovementContext?.Pointer!=__instance.Pointer)return;
  var state=local.CurrentStateName;
  if(state is not (EPlayerState.Run or EPlayerState.Sprint or EPlayerState.ProneMove)||!__instance.IsGrounded||__instance.MovementDirection.sqrMagnitude<.0001f)return;
  bool sprint=state==EPlayerState.Sprint;
  float factor=sprint?sprintFactor:walkFactor;
  float d=__0.x*__0.x+__0.z*__0.z;
  if(d<=0)return;
  if(Diagnostics?.Value==true)Sample(sprint?4:8,sprint?"sprint XZ":"walk XZ",MathF.Sqrt(d),MathF.Sqrt(d)*factor);
  __0.x*=factor;__0.z*=factor;
 }
 static void Fire(EFT.Animations.ProceduralWeaponAnimation __instance,ref float __0){
  if(role!=2||!local||local.ProceduralWeaponAnimation?.Pointer!=__instance.Pointer)return;
  Sample(16,"shot strength",__0,__0*.85f);__0*=.85f;
 }
 static void Handle(EFT.InventoryLogic.Weapon __instance,ref float __result){
  if(role==3&&local&&local.HandsController?.Item?.Pointer==__instance.Pointer){
   Sample(32,"ergonomics",__result,__result+20f);__result+=20f;
  }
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
   adjusted=RoleEffects.Drill(original);
   next.Value=adjusted;
   Sample(this==load?64:128,this==load?"pack buff":"unpack buff",original,next.Value);
  }
 }
 static readonly Drill load=new(),unload=new();
 static PhysicalBase body;
 static float aim=-1,nextShake,noise,voice,next;
 static readonly System.Random rng=new();
 static bool Has(int i)=>Array.IndexOf(selected,i)>=0;
 public static void Sync(JsonElement state){
  if(initialized)return;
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
  Patch(typeof(MovementContext),"ApplyMotion",nameof(Motion),false,new[]{typeof(Vector3),typeof(float)});
  Patch(typeof(EFT.Animations.ProceduralWeaponAnimation),"Shoot",nameof(Fire),false,new[]{typeof(float)});
  Patch(typeof(EFT.InventoryLogic.Weapon),"get_ErgonomicsTotal",nameof(Handle),true);
 }
 static void Scav(ref bool __result){if(Has(45))__result=false;}
 static void Side(ref ESideType __0){if(Has(45)&&__0!=ESideType.Pmc)__0=ESideType.Pmc;}
 static void Bleed(ActiveHealthController __instance,ref bool __0){
  if(!__0&&Has(47)&&local&&__instance.Player==local)__0=true;
 }
 static bool Mine(PhysicalBase p)=>local&&body!=null&&p.Pointer==body.Pointer;
 static Vector2[] applied,baseline;
 static Vector2[] ReadLimits(PhysicalBase p)=>new[]{p.BaseOverweightLimits,p.WalkOverweightLimits,p.SprintOverweightLimits,p.WalkSpeedOverweightLimits};
 static void WriteLimits(PhysicalBase p,Vector2[] values){
  p.BaseOverweightLimits=values[0];p.WalkOverweightLimits=values[1];p.SprintOverweightLimits=values[2];p.WalkSpeedOverweightLimits=values[3];
 }
 static void Weight(PhysicalBase __instance){
  if(!Mine(__instance)||role!=1&&!Has(52))return;
  var p=__instance;
  var values=ReadLimits(p);
  baseline??=new Vector2[4];
  for(int i=0;i<4;i++){
   var prior=applied==null?new Vector2(float.NaN,float.NaN):applied[i];
   var v=values[i];
   if(v.x!=prior.x)baseline[i].x=v.x;
   if(v.y!=prior.y)baseline[i].y=v.y;
   if(v.y<=0)continue;
   values[i]=new Vector2(RoleEffects.Limit(v.x,prior.x,Has(52)?5:0),RoleEffects.Limit(v.y,prior.y,(Has(52)?30:0)+(role==1?20:0)));
   if(i==0)Sample(256,"weight limit",v.y,values[i].y);
  }
  applied=values;
  WriteLimits(p,values);
 }
 static void Clear(){
  load.Release();unload.Release();
  var old=body;body=null;
  try{
   if(old!=null&&local&&applied!=null&&baseline!=null){
    var values=ReadLimits(old);
    for(int i=0;i<values.Length;i++){
     if(values[i].x==applied[i].x)values[i].x=baseline[i].x;
     if(values[i].y==applied[i].y)values[i].y=baseline[i].y;
    }
    WriteLimits(old,values);old.MarkWeightAsDirty();
   }
  }catch(Exception e){UnityEngine.Debug.LogWarning("[Resonance] limits cleanup: "+e.Message);}
  local=null;baseline=applied=null;aim=-1;
 }
 public static void Tick(){
  if(!initialized)return;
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
