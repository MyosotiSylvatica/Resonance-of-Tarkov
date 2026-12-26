using System;
using UnityEngine;
using UnityEngine.EventSystems;
using EFT.InputSystem;
using EFT.UI;
using HarmonyLib;
namespace Echo;
internal static class ModalInput{
 static EventSystem suspended;
 static GameObject selected;
 static int releaseFrame=-1;
 static bool active;
 public static bool EscapeRequested;
 public static bool Blocked=>active||releaseFrame>=0;
 public static void Install(){
  new Harmony("sptecho.seasons.menu").Patch(AccessTools.Method(typeof(MenuScreen),"TranslateCommand"),prefix:new HarmonyMethod(typeof(ModalInput),nameof(Filter)));
 }
 static bool Filter(ECommand __0,ref InputNode.ETranslateResult __result){
  if(!Blocked)return true;
  if(active&&__0==ECommand.Escape)EscapeRequested=true;
  __result=InputNode.ETranslateResult.BlockAll;
  return false;
 }
 public static void Enter(){
  active=true;releaseFrame=-1;EscapeRequested=false;
  Pause();
 }
 static void Pause(){
  if(suspended)return;
  var current=EventSystem.current;
  if(!current||!current.isActiveAndEnabled)return;
  selected=current.currentSelectedGameObject;
  suspended=current;
  current.enabled=false;
 }
 public static void Exit(){
  active=false;EscapeRequested=false;
  releaseFrame=Time.frameCount+2;
 }
 public static void Tick(){
  if(active){Pause();return;}
  if(releaseFrame<0||Time.frameCount<releaseFrame)return;
  if(Input.GetMouseButton(0)||Input.GetMouseButton(1)||Input.GetMouseButton(2)||Input.GetKey(KeyCode.Escape))return;
  Restore();
 }
 public static void Restore(bool restoreFocus=true){
  active=false;EscapeRequested=false;releaseFrame=-1;
  var previous=suspended;var focus=selected;
  suspended=null;selected=null;
  if(!previous)return;
  previous.enabled=true;
  if(restoreFocus&&focus&&focus.activeInHierarchy&&EventSystem.current==previous)previous.SetSelectedGameObject(focus);
 }
}
internal static class SoundFx{
 static GUISounds sounds;
 static float retry,hoverTime;
 static int last=-1,seen=-1;
 static AudioClip links;
 public static void Curse(){
  try{
   if(!sounds)sounds=UnityEngine.Object.FindObjectOfType<GUISounds>();
   if(!sounds)return;
   if(!links){
    // Short overlapping metal impacts, generated once for the reveal.
    const int rate=24000;
    var samples=new float[14000];
    var random=new System.Random(35);
    foreach(int start in new[]{0,790,1650,1920,2980,4840,7180}){
     double f=780+random.Next(870);
     for(int j=0;j<6200;j++){
      double t=j/(double)rate;
      samples[start+j]+=(float)((.14*Math.Sin(6.283*t*f)+.09*Math.Sin(14.81*t*f)+.05*Math.Sin(22.37*t*f))*Math.Exp(-24*t)+.32*(random.NextDouble()-.5)*Math.Exp(-190*t));
     }
    }
    links=AudioClip.Create("Echo chain snap",samples.Length,1,rate,false);
    if(!links.SetData((Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float>)samples,0)){UnityEngine.Object.Destroy(links);links=null;throw new InvalidOperationException();}
   }
   var source=sounds.GetComponent<AudioSource>();
   if(source&&source.isActiveAndEnabled)source.PlayOneShot(links,.48f);
   else Play(EUISoundType.SeasonBPRankButtonClick);
  }catch{Play(EUISoundType.SeasonBPRankButtonClick);}
 }
 public static void Play(EUISoundType sound){
  try{
   if(!sounds){
    if(Time.unscaledTime<retry)return;
    retry=Time.unscaledTime+3;
    sounds=UnityEngine.Object.FindObjectOfType<GUISounds>();
   }
   if(sounds)sounds.PlayUISound(sound);
  }catch(Exception e){sounds=null;retry=Time.unscaledTime+15;Console.WriteLine("[Echo UI] "+e.Message);}
 }
 public static bool Click(int x,int y,int w,int h,bool hit){
  if(Event.current.type==EventType.Repaint&&UI.Hover(x,y,w,h)){
   int key=x*1024+y;
   if(last!=key&&Time.unscaledTime>=hoverTime){
    Play(w==518?EUISoundType.SeasonWidgetButtonHover:h==64?EUISoundType.SeasonModifierHover:EUISoundType.ButtonOver);
    hoverTime=Time.unscaledTime+.11f;
   }
   seen=key;
  }
  if(hit)Play(w==518?EUISoundType.SeasonWidgetButtonClick:x==1294?EUISoundType.MenuEscape:
    h==86||h==116?EUISoundType.SeasonSmallRewardChooseButtonClick:
    y==680?EUISoundType.SeasonPageTurnButtonClick:
    h==78?EUISoundType.MenuCheckBox:h==54&&x==526?EUISoundType.SeasonBPRankButtonClick:EUISoundType.ButtonClick);
  return hit;
 }
 public static void EndFrame(){
  if(Event.current.type!=EventType.Repaint)return;
  last=seen;seen=-1;
 }
 public static void Response(string action,bool success){
  if(action=="view")return;
  Play(!success?EUISoundType.ErrorMessage:action=="claim"?EUISoundType.BattlePassRewardReceived:
   action=="perks"?EUISoundType.SeasonModificatorOnButtonClick:EUISoundType.TradeOperationComplete);
 }
}
