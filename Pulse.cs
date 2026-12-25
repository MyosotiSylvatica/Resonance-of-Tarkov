using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using EFT;
using EFT.Communications;
using Comfort.Common;
namespace Echo;
internal static class Pulse {
 sealed class Target {
  public Player player;
  public List<SkinnedMeshRenderer> parts=new();
 }
 static readonly List<Target> targets=new();
 static Material edge,center;
 static RenderTexture mask;
 static CommandBuffer cmd;
 static float started,ready; static int frame;
 static bool visible;
 static void Tell(string zh,string en)=>NotificationManager.DisplayMessageNotification(Language.English?en:zh,ENotificationDurationType.Default,ENotificationIconType.Note);
 static void Stop(){
  visible=false;targets.Clear();
  if(cmd!=null){cmd.Release();cmd=null;}
  if(mask){mask.Release();UnityEngine.Object.Destroy(mask);mask=null;}
  if(edge)UnityEngine.Object.Destroy(edge);
  if(center)UnityEngine.Object.Destroy(center);
  edge=center=null;
 }
 internal static void Reset(){ready=0;Stop();}
 static Material Ink(Shader s,Color color){
  var m=new Material(s);m.SetInt("_SrcBlend",(int)BlendMode.One);m.SetInt("_DstBlend",0);
  m.SetInt("_Cull",0);m.SetInt("_ZWrite",0);m.SetInt("_ZTest",(int)CompareFunction.Always);
  m.SetColor("_Color",color);return m;
 }
 static bool Alive(Player p)=>p&&p.gameObject.activeInHierarchy&&p.HealthController?.IsAlive==true;
 internal static void Tick(float now){
  try{
   if(!visible&&now<ready)return;
   var world=Singleton<GameWorld>.Instance;var me=world?world.MainPlayer:null;
   if(!Alive(me)){if(visible)Stop();return;}
   if(visible){if(now-started>=2.5f)Stop();return;}
   bool first=ready==0;
   ready=now+30;
   if(first){
    Tell("UAV 已上线 · 每 30 秒自动扫描周围 100 米","UAV online · Scanning 100 m every 30 seconds");
    return;
   }
   var list=world.AllAlivePlayersList;
   for(int i=0;i<list.Count;i++){
    var p=list[i];
    if(!p||!p.IsAI||(p.Position-me.Position).sqrMagnitude>10000||!Alive(p))continue;
    if(p.Profile?.Info?.Settings?.Role is not (WildSpawnType.infectedAssault or WildSpawnType.infectedScreamer or WildSpawnType.infectedCivil or WildSpawnType.infectedPmc or WildSpawnType.infectedLaborant))continue;
    var t=new Target{player=p};
    foreach(var mesh in p.GetComponentsInChildren<SkinnedMeshRenderer>(false))
     if(mesh&&mesh.sharedMesh)t.parts.Add(mesh);
    if(t.parts.Count>0)targets.Add(t);
   }
   int n=targets.Count;
   if(n>0){
    var shader=Shader.Find("Hidden/Internal-Colored");
    if(!shader||!shader.isSupported||!Camera.main)throw new InvalidOperationException("camera or color shader unavailable");
    edge=Ink(shader,Color.white);center=Ink(shader,Color.clear);
    cmd=new CommandBuffer();
    mask=new RenderTexture(Math.Max(1,Screen.width/2),Math.Max(1,Screen.height/2),0,RenderTextureFormat.ARGB32);
    if(!mask.Create())throw new InvalidOperationException("mask allocation");
    started=now;visible=true;frame=-1;
   }
   Tell($"UAV 扫描 · 100 米内发现 {n} 名感染者",$"UAV scan · {n} infected within 100 m");
  }catch(Exception e){Fail(e);}
 }
 static void Fail(Exception e){
  Stop();Debug.LogWarning("[Resonance] UAV "+e.Message);
  try{Tell("UAV 扫描不可用","UAV scan unavailable");}catch{}
 }
 internal static void Draw(){
  if(!visible||Event.current.type!=EventType.Repaint)return;
  var tint=GUI.color;int depth=GUI.depth;
  try{
   var cam=Camera.main;if(!cam)return;
   float age=Time.unscaledTime-started;
   if(age>=2.5f)return;
   if(frame!=Time.frameCount){
    frame=Time.frameCount;
    cmd.Clear();cmd.SetRenderTarget(new RenderTargetIdentifier(mask));
    cmd.ClearRenderTarget(false,true,Color.clear);
    var proj=GL.GetGPUProjectionMatrix(cam.projectionMatrix,true);
    var view=cam.worldToCameraMatrix;
    for(int i=targets.Count-1;i>=0;i--)if(!Alive(targets[i].player))targets.RemoveAt(i);
    for(int pass=0;pass<5;pass++){
     var shift=Matrix4x4.identity;
     shift.m03=(pass==0?-2f:pass==1?2f:0)/mask.width;
     shift.m13=(pass==2?-2f:pass==3?2f:0)/mask.height;
     cmd.SetViewProjectionMatrices(view,shift*proj);
     foreach(var t in targets)foreach(var part in t.parts){
      if(!part||!part.enabled||!part.gameObject.activeInHierarchy)continue;
      var mesh=part.sharedMesh;if(!mesh)continue;
      int count=mesh.subMeshCount;
      for(int sub=0;sub<count;sub++)cmd.DrawRenderer(part,pass==4?center:edge,sub,0);
     }
    }
    Graphics.ExecuteCommandBuffer(cmd);
   }
   GUI.depth=-850;GUI.color=new Color(1f,.46f,.13f,Mathf.Clamp01((2.5f-age)*2));
   GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),mask);
  }catch(Exception e){Fail(e);}finally{GUI.color=tint;GUI.depth=depth;}
 }
}

