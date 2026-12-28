using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using EFT;
using EFT.Communications;
using Comfort.Common;
namespace Echo;
internal static class Pulse {
 internal static BepInEx.Configuration.ConfigEntry<bool> flip;
 sealed class Part {
  public Renderer renderer;
  public int count;
 }
 static readonly List<Part> active=new();
 sealed class Target {
  public Player player;
  public List<Part> parts=new();
 }
 static readonly List<Target> targets=new();
 static Material edge,center;
 static RenderTexture mask;
 static CommandBuffer cmd;
 static float started,ready; static int frame;
 static bool visible,personal,logged;
 static Camera.CameraCallback renderScan;
 static int sourceCamera;
 static Rect output;
 internal static bool Visible=>visible;
 static float duration=2.5f;
 static void Tell(string zh,string en)=>NotificationManager.DisplayMessageNotification(Language.Russian?en.Replace("Recon · Scanning 50 m every 60 seconds","Разведчик · 50 м каждые 60 с").Replace("UAV online · Scanning ","БПЛА · ").Replace(" m every 30 seconds"," м каждые 30 с").Replace("Recon · ","Разведчик · ").Replace(" AI targets within 50 m"," целей ИИ в радиусе 50 м").Replace("UAV scan · ","БПЛА · ").Replace(" infected within "," заражённых в радиусе ").Replace("UAV scan unavailable","БПЛА недоступен"):Language.English?en:zh,ENotificationDurationType.Default,ENotificationIconType.Note);
 static Camera WorldCamera(){
  var manager=EFT.CameraControl.CameraManager.Instance;
  var camera=manager?.Camera;
  return camera&&camera.isActiveAndEnabled?camera:Camera.main;
 }
 static Rect OutputRect(Camera cam,int width,int height){
  var v=cam.rect;
  var main=EFT.CameraControl.CameraManager.Instance?.Camera;
  bool gameplay=main&&main.Pointer==cam.Pointer||(!main||!main.isActiveAndEnabled)&&cam.name=="FPS Camera RS";
  var r=ScanViewport.Output(v.x,v.y,v.width,v.height,width,height,gameplay);
  return new Rect(r.x,r.y,r.width,r.height);
 }
 static void Stop(){
  visible=false;frame=-1;
  if(renderScan!=null){Camera.onPostRender-=renderScan;renderScan=null;}
  targets.Clear();active.Clear();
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
 internal static void Tick(float now,bool infection){
  try{
   if(!visible&&now<ready)return;
   var world=Singleton<GameWorld>.Instance;var me=world?world.MainPlayer:null;
   if(!Alive(me)||!infection&&!RaidPerks.Recon){if(visible)Stop();return;}
   if(visible){if(now-started>=duration)Stop();return;}
   bool first=ready==0;
   personal=!infection;
   int radius=personal?50:RaidPerks.Recon?125:100;
   duration=radius==125?3.5f:2.5f;
   ready=now+(personal?60:30);
   if(first){
    if(personal)Tell("侦查手 · 每 60 秒感知 50 米内敌情","Recon · Scanning 50 m every 60 seconds");
    else Tell($"UAV 已上线 · 每 30 秒扫描 {radius} 米",$"UAV online · Scanning {radius} m every 30 seconds");
    return;
   }
   var list=world.AllAlivePlayersList;
   string group=personal?me.GroupId:null;
   for(int i=0;i<list.Count;i++){
    var p=list[i];
    if(!p||p==me||p.IsYourPlayer||!p.IsAI||(p.Position-me.Position).sqrMagnitude>radius*radius||!Alive(p))continue;
    if(personal&&!string.IsNullOrEmpty(group)&&group!="0"&&p.GroupId==group)continue;
    if(!personal&&p.Profile?.Info?.Settings?.Role is not (WildSpawnType.infectedAssault or WildSpawnType.infectedScreamer or WildSpawnType.infectedCivil or WildSpawnType.infectedPmc or WildSpawnType.infectedLaborant))continue;
    var t=new Target{player=p};
    // Cache all LODs, including ones disabled at scan time.
    foreach(var mesh in p.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
     if(!mesh||!mesh.sharedMesh)continue;
     t.parts.Add(new Part{renderer=mesh,count=mesh.sharedMesh.subMeshCount});
    }
    foreach(var item in p.GetComponentsInChildren<MeshRenderer>(true)){
     if(!item)continue;
     var filter=item.GetComponent<MeshFilter>();
     if(!filter||!filter.sharedMesh)continue;
     string label=(item.name+" "+filter.sharedMesh.name).ToLowerInvariant();
     if(label.Contains("head")||label.Contains("body")||label.Contains("zombie")||label.Contains("infected")||label.Contains("boots")||label.Contains("glove"))
      t.parts.Add(new Part{renderer=item,count=filter.sharedMesh.subMeshCount});
    }
    if(t.parts.Count>0)targets.Add(t);
   }
   int n=targets.Count;
   if(RaidPerks.Recon)RaidPerks.Sample(512,"scan radius -> targets",radius,n);
   if(n>0){
    var shader=Shader.Find("Hidden/Internal-Colored");
    if(!shader||!shader.isSupported||!WorldCamera())throw new InvalidOperationException("camera or color shader unavailable");
    edge=Ink(shader,Color.white);center=Ink(shader,Color.clear);
    cmd=new CommandBuffer();
    mask=new RenderTexture(Math.Max(1,Screen.width),Math.Max(1,Screen.height),0,RenderTextureFormat.ARGB32);
    mask.filterMode=FilterMode.Point;
    if(!mask.Create())throw new InvalidOperationException("mask allocation");
    started=now;logged=false;visible=true;frame=-1;
    renderScan=(Action<Camera>)Capture;
    Camera.onPostRender+=renderScan;
   }
   if(personal)Tell($"侦查手 · 50 米内发现 {n} 个 AI 目标",$"Recon · {n} AI targets within 50 m");
   else Tell($"UAV 扫描 · {radius} 米内发现 {n} 名感染者",$"UAV scan · {n} infected within {radius} m");
  }catch(Exception e){Fail(e);}
 }
 static void Fail(Exception e){
  Stop();Debug.LogWarning("[Resonance] UAV "+e.Message);
  try{Tell("UAV 扫描不可用","UAV scan unavailable");}catch{}
 }
 // Build the mask while the world camera still owns this frame's pose and projection.
 static void Capture(Camera cam){
  try{
   if(!visible||!cam||cam!=WorldCamera()||Time.unscaledTime-started>=duration)return;
   using var sample=PassSample.Scan.Start();
   int maskWidth=mask.width,maskHeight=mask.height;
   if(maskWidth!=Screen.width||maskHeight!=Screen.height){Stop();return;}
   var rect=OutputRect(cam,Screen.width,Screen.height);
   if(rect.width<=0||rect.height<=0)return;
   if(!logged){logged=true;Debug.Log($"[Resonance] UAV camera={cam.name} screen={Screen.width}x{Screen.height} rendered={cam.pixelWidth}x{cam.pixelHeight} viewport={cam.rect} mask={mask.width}x{mask.height} output={rect.x},{rect.y},{rect.width},{rect.height} fov={cam.fieldOfView}");}
   float age=Time.unscaledTime-started;
   if(age>=duration)return;
   {
    frame=-1;
    cmd.Clear();cmd.SetRenderTarget(new RenderTargetIdentifier(mask));
    cmd.ClearRenderTarget(false,true,Color.clear);
    // Supply camera-space projection once. The command buffer handles the render target.
    cmd.SetViewport(new Rect(0,0,mask.width,mask.height));
    var proj=cam.projectionMatrix;
    var view=cam.worldToCameraMatrix;
    for(int i=targets.Count-1;i>=0;i--)if(!Alive(targets[i].player))targets.RemoveAt(i);
    active.Clear();
    foreach(var target in targets){
     int start=active.Count;
     bool seen=false;
     foreach(var part in target.parts){
      var renderer=part.renderer;
      if(!renderer||!renderer.enabled||!renderer.gameObject.activeInHierarchy||renderer.forceRenderingOff)continue;
      bool drawn=renderer.isVisible;
      if(drawn&&!seen){active.RemoveRange(start,active.Count-start);seen=true;}
      if(seen&&!drawn)continue;
      active.Add(part);
     }
    }
    if(active.Count==0)return;
    // Eight neighbouring pixels form the outside edge. Clear the shared interior last.
    float step=maskHeight>=1800?4f:2f;
    for(int pass=0;pass<9;pass++){
     var shift=Matrix4x4.identity;
     int cell=pass==8?4:pass<4?pass:pass+1;
     shift.m03=(cell%3-1)*step/maskWidth;
     shift.m13=(cell/3-1)*step/maskHeight;
     cmd.SetViewProjectionMatrices(view,shift*proj);
     foreach(var part in active)
      for(int sub=0;sub<part.count;sub++)cmd.DrawRenderer(part.renderer,pass==8?center:edge,sub,0);
    }
    Graphics.ExecuteCommandBuffer(cmd);
    output=rect;sourceCamera=cam.GetInstanceID();frame=Time.frameCount;
   }
  }catch(Exception e){Fail(e);}
 }
 internal static void Draw(){
  if(!visible||frame!=Time.frameCount||Event.current.type!=EventType.Repaint)return;
  var tint=GUI.color;int depth=GUI.depth;var matrix=GUI.matrix;
  try{
   var cam=WorldCamera();
   if(!cam||cam.GetInstanceID()!=sourceCamera||mask.width!=Screen.width||mask.height!=Screen.height)return;
   var rect=output;
   float age=Time.unscaledTime-started;
   if(age>=duration)return;
   GUI.matrix=Matrix4x4.identity;GUI.depth=-850;GUI.color=personal?new Color(.3f,1f,.87f,Mathf.Clamp01((duration-age)*2)):new Color(1f,.46f,.13f,Mathf.Clamp01((duration-age)*2));

   GUI.DrawTextureWithTexCoords(rect,mask,flip?.Value==true?new Rect(0,1,1,-1):new Rect(0,0,1,1));
  }catch(Exception e){Fail(e);}finally{GUI.matrix=matrix;GUI.color=tint;GUI.depth=depth;}
 }
}

