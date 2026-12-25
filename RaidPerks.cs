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
  Patch(typeof(PhysicalBase),"get_SprintSpeed",nameof(Speed),true);
 }
 static void Scav(ref bool __result){if(Has(45))__result=false;}
 static void Side(ref ESideType __0){if(Has(45)&&__0!=ESideType.Pmc)__0=ESideType.Pmc;}
 static void Bleed(ActiveHealthController __instance,ref bool __0){
  if(!__0&&Has(47)&&local&&__instance.Player==local)__0=true;
 }
 static bool Mine(PhysicalBase p)=>Has(52)&&body!=null&&p.Pointer==body.Pointer;
 static void Speed(PhysicalBase __instance,ref float __result){if(Mine(__instance))__result*=.95f;}
 static Vector2 Raise(Vector2 v)=>new Vector2(v.x+5,v.y+30);
 static Vector2[] applied;
 static void Weight(PhysicalBase __instance){
  if(!Mine(__instance))return;
  var p=__instance;
  var values=new[]{p.BaseOverweightLimits,p.WalkOverweightLimits,p.SprintOverweightLimits,p.WalkSpeedOverweightLimits};
  for(int i=0;i<4;i++)if(values[i].y>0&&(applied==null||values[i]!=applied[i]))values[i]=Raise(values[i]);
  applied=values;
  p.BaseOverweightLimits=values[0];p.WalkOverweightLimits=values[1];p.SprintOverweightLimits=values[2];p.WalkSpeedOverweightLimits=values[3];
 }
 static void Clear(){local=null;body=null;applied=null;aim=-1;}
 public static void Tick(){
  if(!Has(39)&&!Has(40)&&!Has(44)&&!Has(47)&&!Has(52)){if(body!=null||local)Clear();return;}
  float now=Time.unscaledTime;
  if(now<next)return;
  next=now+.15f;
  try{
   var world=Singleton<GameWorld>.Instance;
   var p=world?world.MainPlayer:null;
   if(!p||!p.IsYourPlayer||p.Profile==null||p.Profile.Side==EPlayerSide.Savage||p.HealthController==null||!p.HealthController.IsAlive){if(body!=null||local)Clear();return;}
   if(p!=local){
    Clear();local=p;noise=now+rng.Next(45,101);voice=now+rng.Next(60,121);nextShake=0;
   }
   if(Has(52)&&body==null&&p.Physical!=null){
    body=p.Physical;Weight(body);body.MarkWeightAsDirty();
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
