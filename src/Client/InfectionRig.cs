using SPTushonka.Reflection.Patching;
using System;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using EFT;
using Diz.Skinning;
using System.Collections.Generic;
namespace Echo;
internal static class RigPlugin{
 sealed class AmbientHook(System.Reflection.MethodBase target):ModulePatch{
  protected override System.Reflection.MethodBase GetTargetMethod()=>target;
  [PatchPrefix] private static bool Prefix(){
   try{return AllowAmbient();}
   catch(System.Exception ex){HookErrors.Report(nameof(AmbientHook),ex);return true;}
  }
 }
 sealed class OverlayHook(System.Reflection.MethodBase target):ModulePatch{
  protected override System.Reflection.MethodBase GetTargetMethod()=>target;
  [PatchPrefix] private static void Prefix(ref float __0){
   try{LimitVision(ref __0);}
   catch(System.Exception ex){HookErrors.Report(nameof(OverlayHook),ex);}
  }
 }
 sealed class SkinApplyHook(System.Reflection.MethodBase target):ModulePatch{
  protected override System.Reflection.MethodBase GetTargetMethod()=>target;
  [PatchPrefix] private static void Prefix(Skin __instance,out Transform __state){
   try{Check(__instance,out __state);}
   catch(System.Exception ex){__state=null;HookErrors.Report(nameof(SkinApplyHook),ex);}
  }
  [PatchPostfix] private static void Postfix(Skin __instance,Transform __state){
   try{Verify(__instance,__state);}
   catch(System.Exception ex){HookErrors.Report(nameof(SkinApplyHook),ex);}
  }
 }
 sealed class ReceiveHook(System.Reflection.MethodBase target):ModulePatch{
  protected override System.Reflection.MethodBase GetTargetMethod()=>target;
  [PatchPrefix] private static void Prefix(Profile profile,bool isAI,ref bool isZombie){
   try{Received(profile,isAI,ref isZombie);}
   catch(System.Exception ex){HookErrors.Report(nameof(ReceiveHook),ex);}
  }
 }
 sealed class SpawnHook(System.Reflection.MethodBase target):ModulePatch{
  protected override System.Reflection.MethodBase GetTargetMethod()=>target;
  [PatchPrefix] private static void Prefix(Profile profile){
   try{Prepare(profile);}
   catch(System.Exception ex){HookErrors.Report(nameof(SpawnHook),ex);}
  }
 }
 static int count,logged,seen,failures,verified;
 static bool AllowAmbient()=>!EventHud.Horde.Scheduling;
 public static void Install(Client client){
  foreach(var pair in new[]{(typeof(BotHalloweenCrowdSpawn),"DoSpawn"),(typeof(BotHalloweenWithZombies),"SpawnAction"),(typeof(BotHalloweenWithZombies),"CheckMidSessionTriggerBotsSpawn")}){
   try{new AmbientHook(AccessTools.DeclaredMethod(pair.Item1,pair.Item2)).Enable();}
   catch(Exception ex){Debug.LogWarning("[Resonance] ambient spawn hook "+pair.Item2+" "+ex.Message);}
  }
  try{new OverlayHook(AccessTools.PropertySetter(typeof(InfectionEffect),"EffectValue")).Enable();}
  catch(Exception e){Debug.LogWarning("[Rig] infection overlay "+e.Message);}
  if(BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance.Plugins.ContainsKey("sptecho.infectedrig")){
   Debug.LogWarning("[Rig] standalone installed, using external rig");return;
  }
  try{new SkinApplyHook(AccessTools.DeclaredMethod(typeof(Skin),"ApplySkin",Type.EmptyTypes)).Enable();Debug.Log("[Rig] ApplySkin attached");}catch(Exception e){Debug.LogWarning("[Rig] ApplySkin unavailable "+e.Message);}
  client.AddComponent<WaitFika>();
 }
 static void LimitVision(ref float __0){
  if(EventHud.Horde.Heavy&&__0>0.22f)__0=0.22f;
 }
 public class WaitFika(IntPtr ptr):MonoBehaviour(ptr){
  float next; int tries; bool received;
  public void Update(){
   if(Time.realtimeSinceStartup<next)return;next=Time.realtimeSinceStartup+2;
   try{
    var t=AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x=>x.GetName().Name=="Fika.Core")?.GetType("Fika.Core.Main.GameMode.HostGameController");
    if(t!=null&&!received){
     received=true;
     try{
      var reader=t.Assembly.GetType("Fika.Core.Main.Components.CoopHandler",true);
      var queue=reader.GetMethods(AccessTools.all).Single(x=>x.Name=="QueueProfile"&&x.GetParameters().Any(p=>p.Name=="isZombie"&&p.ParameterType==typeof(bool)));
      new ReceiveHook(queue).Enable();
      Debug.Log("[Rig] Fika receive attached");
     }catch(Exception e){Debug.LogWarning("[Rig] receive "+e.Message);}
    }
    var m=t?.GetMethods(AccessTools.all).FirstOrDefault(m=>m.Name=="CreateBot"&&m.GetParameters().Any(p=>p.Name=="profile"&&p.ParameterType==typeof(Profile)));
    if(m!=null){new SpawnHook(m).Enable();Debug.Log("[Rig] Fika pre-sync attached");enabled=false;}
    else if(++tries>=30){Debug.LogWarning("[Rig] Fika host hook unavailable");enabled=false;}
   }catch(Exception e){Debug.LogWarning("[Rig] "+e.Message);enabled=false;}
  }
 }
 static void Prepare(Profile profile)=>Fix(profile?.Info?.Settings);
 static void Received(Profile profile,bool isAI,ref bool isZombie){
  try{
   if(!isAI||profile==null)return;
   var s=profile.Info?.Settings;
   if(s==null||!IsInfected(s.Role))return;
   if(!isZombie&&count<20)Debug.Log("[Rig] corrected Fika IsZombie for "+s.Role);
   isZombie=true;Fix(s);
  }catch(Exception e){Debug.LogWarning("[Rig] queue "+e.Message);}
 }
 static bool IsInfected(WildSpawnType role)=>role is WildSpawnType.infectedAssault or WildSpawnType.infectedScreamer or WildSpawnType.infectedCivil or WildSpawnType.infectedPmc or WildSpawnType.infectedLaborant;
 static void Fix(ProfileSettings s){
  try{
   if(s==null)return;
   var role=s.Role.ToString().ToLowerInvariant();
   if(!IsInfected(s.Role))return;
   bool old=s.UseSimpleAnimator;
   if(!old)s.UseSimpleAnimator=true;
   if(count++<20)Debug.Log($"[Rig] {role} simple={old}->{s.UseSimpleAnimator}");
  }catch(Exception e){Debug.LogWarning("[Rig] "+e.Message);}
 }
 // A pooled body may not have its Player or animation hierarchy during ApplySkin.
 sealed class PendingBody{
  public Skin skin; public SkinnedMeshRenderer mesh; public float due; public int tries;
 }
 sealed class Visual {
  public Transform bone,copy; public bool left;
 }
 sealed class Binding {
  public SkinnedMeshRenderer mesh;
  public Dictionary<int,Visual> slots=new();
 }
 sealed class Swing {
  public GameObject root=new GameObject("Echo_VisualArms");
  public List<Binding> meshes=new();
  public Dictionary<int,Visual> bones=new();
  public Vector3 prev; public float phase,blend;
  public void Bind(Motion a){
   prev=a.body.position;
   foreach(var mesh in a.owner.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
    if(!mesh)continue;
    var list=mesh.bones;var b=new Binding{mesh=mesh};
    for(int i=0;i<list.Length;i++){
     Transform t=list[i];if(!t)continue;
     bool l=t==a.left||t.IsChildOf(a.left);
     if(!l&&t!=a.right&&!t.IsChildOf(a.right))continue;
     int id=t.GetInstanceID();
     if(!bones.TryGetValue(id,out var v)){
      var p=new GameObject("EchoArm").transform;p.SetParent(root.transform,false);
      p.localScale=t.lossyScale;p.SetPositionAndRotation(t.position,t.rotation);
      bones[id]=v=new Visual{bone=t,copy=p,left=l};
     }
     list[i]=v.copy;b.slots[i]=v;
    }
    if(b.slots.Count>0){meshes.Add(b);mesh.bones=list;}
   }
  }
  public void Release(){
   foreach(var b in meshes)try{
    if(!b.mesh)continue;
    var list=b.mesh.bones;
    foreach(var kv in b.slots)
     if(kv.Key<list.Length&&list[kv.Key]==kv.Value.copy)list[kv.Key]=kv.Value.bone;
    b.mesh.bones=list;
   }catch(Exception e){Warn(e.Message);}
   if(root)UnityEngine.Object.Destroy(root);
  }
  public bool Draw(Motion a){
   if(!root||!a.left||!a.right||!a.body||!a.body.gameObject.activeInHierarchy||!a.owner||a.owner.HealthController?.IsAlive!=true)return false;
   float step=Vector3.Distance(prev,a.body.position);prev=a.body.position;
   if(step>4||Delta(a)>1f)return false;
   phase+=step*3.6f;
   blend=Mathf.MoveTowards(blend,a.moving?1:0,Time.deltaTime*5);
   float angle=10*blend*Mathf.Sin(phase);
   var axis=a.body.right;var l=a.left.position;var r=a.right.position;
   var ql=Quaternion.AngleAxis(angle,axis);var qr=Quaternion.AngleAxis(-angle,axis);
   foreach(var v in bones.Values){
    if(!v.copy||!v.bone)return false;
    var q=v.left?ql:qr;var p=v.left?l:r;
    v.copy.SetPositionAndRotation(p+q*(v.bone.position-p),q*v.bone.rotation);
   }
   return true;
  }
 }
 static float Delta(Motion a)=>Math.Max(Quaternion.Angle(a.l,a.left.localRotation),Quaternion.Angle(a.r,a.right.localRotation));
 static void Drop(Motion a){var s=a.swing;a.swing=null;s?.Release();}
 internal static void DrawArms(){
  foreach(var a in probes.Values)if(a.swing!=null)try{
   if(!a.swing.Draw(a))Drop(a);
  }catch(Exception e){Drop(a);Warn(e.Message);}
 }
 static void Sample(int key,Motion a,float now,Camera cam){
  if(!a.left||!a.right||!a.body||!a.body.gameObject.activeInHierarchy||!a.owner||a.owner.HealthController?.IsAlive==false||!IsInfected(a.owner.Profile.Info.Settings.Role)){
   Drop(a);probes.Remove(key);return;
  }
  var pos=a.body.position;float d=Vector3.Distance(pos,a.pos);a.pos=pos;
  if(d>4||Delta(a)>1){
   Drop(a);a.travel=0;a.l=a.left.localRotation;a.r=a.right.localRotation;return;
  }
  if(cam&&(cam.transform.position-pos).sqrMagnitude>3600){Drop(a);a.travel=0;return;}
  bool visible=false;
  foreach(var top in a.tops)if(top&&top.isVisible){visible=true;break;}
  if(!visible){
   if(now>a.until+1)Drop(a);
   a.travel=0;return;
  }
  a.moving=d>.06f;
  if(a.moving){a.travel+=d;a.until=now+1;}else if(now>a.until)a.travel=0;
  if(a.swing!=null&&now>a.until+2)Drop(a);
  if(a.swing==null&&a.travel>=2&&a.moving&&a.owner.HealthController?.IsAlive==true){
   a.swing=new Swing();a.swing.Bind(a);
   if(audits++<32)Debug.Log($"[Rig] visual swing id={key} bones={a.swing.bones.Count} observed={a.owner.PlayerBones.IsObservedPlayer}");
  }
 }

 sealed class Motion{
  public Transform left,right,body; public Vector3 pos; public Quaternion l,r;
  public float travel,until;public List<SkinnedMeshRenderer> tops=new();public Player owner;public Swing swing;public bool moving;
 }
 static readonly Dictionary<int,PendingBody> pending=new();
 static readonly Dictionary<int,Motion> probes=new();
 static readonly List<int> ids=new();
 static float next;static int audits;
 static void Schedule(Skin skin,SkinnedMeshRenderer mesh){
  if(pending.Count>=128)return;
  pending[mesh.GetInstanceID()]=new PendingBody{skin=skin,mesh=mesh,due=Time.unscaledTime+.35f};
 }
 internal static void Tick(){
  float now=Time.unscaledTime;
  if(now<next||pending.Count+probes.Count==0)return;
  next=now+.25f;
  try{
   ids.Clear();ids.AddRange(pending.Keys);
   int work=0;
   foreach(int id in ids){
    var task=pending[id];if(now<task.due)continue;
    if(++work>4)break;
    try{
     if(!task.skin||!task.mesh||task.skin._skinnedMeshRenderer!=task.mesh){pending.Remove(id);continue;}
     if(Retry(task,now)){pending.Remove(id);continue;}
     if(++task.tries>=4){pending.Remove(id);Warn("no complete animated arm chain: "+task.mesh.name);}
     else task.due=now+.75f;
    }catch(Exception e){pending.Remove(id);Warn("retry "+e.Message);}
   }
   ids.Clear();ids.AddRange(probes.Keys);var cam=ids.Count>0?Camera.main:null;
   foreach(int key in ids){
    var a=probes[key];
    try{Sample(key,a,now,cam);}catch(Exception e){Drop(a);probes.Remove(key);Warn(e.Message);}
   }
  }catch(Exception e){Warn("sampling "+e.Message);}
 }
 static Transform ChainRoot(Transform joint){
  for(int i=0;joint&&i<20;i++,joint=joint.parent)if(joint.name=="Root_Joint")return joint;
  return null;
 }
 static Transform Upper(Transform palm,string side){
  string wanted="Base Human"+side+"Upperarm";
  for(int depth=0;palm&&depth<9;depth++,palm=palm.parent)if(palm.name==wanted)return palm;
  return null;
 }
 static bool Retry(PendingBody task,float now){
  var skin=task.skin;var mesh=task.mesh;
  var sk=skin._skeleton;if(!sk)return false;
  Player owner=sk.GetComponentInParent<Player>();
  if(!owner)owner=mesh.GetComponentInParent<Player>();
  if(!owner||!owner.gameObject.activeInHierarchy||owner.IsYourPlayer)return false;
  var settings=owner.Profile?.Info?.Settings;
  if(settings==null)return false;
  if(!IsInfected(settings.Role))return true;
  var pb=owner.PlayerBones;var arms=pb?.Upperarms;
  if(!pb)return false;
  var firstArm=Upper(pb.LeftPalm,"L");var secondArm=Upper(pb.RightPalm,"R");
  if(!firstArm||!secondArm){
   if(arms==null||arms.Length!=2||!arms[0]||!arms[1])return false;
   firstArm=arms[0];secondArm=arms[1];
  }
  var root=ChainRoot(firstArm);
  if(!root||root!=ChainRoot(secondArm)||!root.gameObject.activeInHierarchy)return false;
  var paths=skin._bonePaths;var bound=mesh.bones;
  if(paths==null||bound==null||paths.Length!=bound.Length)return false;
  for(int mode=0;mode<2;mode++){
   bool complete=true,first=false,second=false;
   var refs=new Transform[paths.Length];
   for(int i=0;i<paths.Length;i++){
    var bone=Resolve(root,mode==0?paths[i]:FullPath(paths[i]));
    if(!bone){complete=false;break;}
    refs[i]=bone;first|=bone==firstArm;second|=bone==secondArm;
   }
   if(!complete||!first||!second)continue;
   string pivotPath=skin._rootBonePath;
   var pivot=Resolve(root,mode==0?pivotPath:FullPath(pivotPath));
   if(!string.IsNullOrEmpty(pivotPath)&&!pivot)continue;
   int changed=0;
   for(int i=0;i<refs.Length;i++)if(bound[i]!=refs[i]){bound[i]=refs[i];changed++;}
   if(changed>0)mesh.bones=bound;
   if(pivot&&mesh.rootBone!=pivot){mesh.rootBone=pivot;changed++;}
   int id=owner.GetInstanceID();
   if(verified++<36)Debug.Log($"[Rig] animated arms id={id} lod={mesh.name} extended={mode==1} corrected={changed} observed={pb.IsObservedPlayer}");
   if(!probes.ContainsKey(id)&&probes.Count<128)probes[id]=new Motion{owner=owner,left=firstArm,right=secondArm,body=owner.transform,pos=owner.transform.position,l=firstArm.localRotation,r=secondArm.localRotation,until=now+1};
   if(probes.TryGetValue(id,out var probe)&&!probe.tops.Contains(mesh))probe.tops.Add(mesh);
   return true;
  }
  return false;
 }
 static bool InfectedMesh(string label)=>!string.IsNullOrEmpty(label)&&(label.Contains("zombie",StringComparison.OrdinalIgnoreCase)||label.Contains("infected",StringComparison.OrdinalIgnoreCase));
 static void Warn(string text){if(failures++<24)Debug.LogWarning("[Rig] "+text);}
 static bool Zombie(SkinnedMeshRenderer mesh)=>mesh&&(InfectedMesh(mesh.name)||InfectedMesh(mesh.sharedMesh?.name));
 static string FullPath(string path){
  if(string.IsNullOrEmpty(path))return path;
  path=path.Replace("HumanPelvis/Base HumanSpine2","HumanPelvis/Base HumanSpine1/Base HumanSpine2");
  foreach(string side in new[]{"L","R"}){
   path=path.Replace("HumanSpine3/Base Human"+side+"Collarbone","HumanSpine3/Base HumanRibcage/Base Human"+side+"Collarbone")
    .Replace("Human"+side+"Forearm1/Base Human"+side+"Palm","Human"+side+"Forearm1/Base Human"+side+"Forearm2/Base Human"+side+"Forearm3/Base Human"+side+"Palm");
  }
  return path;
 }
 static Transform Resolve(Transform root,string path){
  if(string.IsNullOrEmpty(path))return null;
  if(path=="Root_Joint")return root;
  return path.StartsWith("Root_Joint/",StringComparison.Ordinal)?root.Find(path.Substring(11)):null;
 }
 // Keep every renderer on the same hierarchy, including the pelvis and root.
 static bool Exact(Skin skin,SkinnedMeshRenderer mesh,out Transform resolved){
  resolved=null;
  var paths=skin._bonePaths;var skeleton=skin._skeleton;
  if(paths==null||paths.Length==0||!skeleton||skeleton.Bones==null)return false;
  var owner=skeleton.GetComponentInParent<Player>();
  if(!owner)return false;
  Transform chosen=null;
  foreach(var root in owner.GetComponentsInChildren<Transform>(true)){
   if(!root||root.name!="Root_Joint"||!root.gameObject.activeInHierarchy)continue;
   if(!root.Find("Base HumanPelvis/Base HumanSpine2/Base HumanSpine3/Base HumanLCollarbone")||
      !root.Find("Base HumanPelvis/Base HumanSpine2/Base HumanSpine3/Base HumanRCollarbone"))continue;
   if(!string.IsNullOrEmpty(skin._rootBonePath)&&!Resolve(root,skin._rootBonePath))continue;
   bool complete=true;
   for(int i=0;i<paths.Length;i++)if(!Resolve(root,paths[i])){complete=false;break;}
   if(!complete)continue;
   if(chosen&&chosen!=root){Warn("multiple complete zombie hierarchies: "+mesh.name);return false;}
   chosen=root;
  }
  if(!chosen)return false;
  var bones=skeleton.Bones;
  // Do not overwrite shared keys used by unrelated skins. Verify replaces renderer bindings locally.
  for(int i=-1;i<paths.Length;i++){
   var path=i<0?skin._rootBonePath:paths[i];
   if(!string.IsNullOrEmpty(path)&&(!bones.ContainsKey(path)||!bones[path]))bones[path]=Resolve(chosen,path);
  }
  resolved=chosen;return true;
 }
 static void Verify(Skin __instance,Transform __state){
  try{
   var mesh=__instance._skinnedMeshRenderer;if(!Zombie(mesh))return;
   if((mesh.name+" "+mesh.sharedMesh?.name).IndexOf("top",StringComparison.OrdinalIgnoreCase)>=0)Schedule(__instance,mesh);
   var paths=__instance._bonePaths;var bones=__instance._skeleton?.Bones;
   if(paths==null||paths.Length==0||bones==null)return;
   var bound=mesh.bones;
   if(bound==null||bound.Length!=paths.Length){Warn("renderer bone count mismatch "+mesh.name);return;}
   var root=__state;
   if(!root){
    // Retry tops after PlayerBones initialization.
    return;
   }
   var pivot=Resolve(root,__instance._rootBonePath);
   if(!string.IsNullOrEmpty(__instance._rootBonePath)&&!pivot)return;
   bool changed=false;
   for(int i=0;i<paths.Length;i++){
    var match=Resolve(root,paths[i]);
    if(!match){Warn("incomplete chain "+mesh.name+" "+paths[i]);return;}
    if(bound[i]!=match){bound[i]=match;changed=true;}
   }
   if(changed)mesh.bones=bound;
   if(pivot&&mesh.rootBone!=pivot)mesh.rootBone=pivot;
   if(verified++<12)Debug.Log("[Rig] full hierarchy "+mesh.name+" joints="+paths.Length+" rebound="+changed);
  }catch(Exception e){Warn("verify "+e.Message);}
 }
 static void Check(Skin __instance,out Transform __state){
  __state=null;
  try{
   var mesh=__instance._skinnedMeshRenderer;
   if(!mesh)return;
   var label=mesh.name;
   if(!InfectedMesh(label)){
    label=mesh.sharedMesh?.name;
    if(string.IsNullOrEmpty(label)||!InfectedMesh(label))return;
   }
   var bones=__instance._skeleton?.Bones;var paths=__instance._bonePaths;if(bones==null||paths==null)return;
   try{if(Exact(__instance,mesh,out __state))return;}catch(Exception ex){Warn("hierarchy lookup "+ex.Message);}
   if(seen++<8)Debug.Log($"[Rig] binding {label} paths={paths.Length} bones={bones.Count}");
   Dictionary<string,Transform> aliases=null;
   for(int i=-1;i<paths.Length;i++){
    string path=i<0?__instance._rootBonePath:paths[i];
    if(string.IsNullOrEmpty(path)||bones.ContainsKey(path)&&bones[path])continue;
    string leaf=path.Split('/').Last();
    if(leaf.Length<3)return;
    Transform found=null;
    var it=bones.GetEnumerator();
    while(it.MoveNext()){
     var entry=it.Current;
     if(!entry.Value||entry.Value.name!=leaf)continue;
     if(found&&found!=entry.Value){if(failures++<24)Debug.LogWarning("[Rig] ambiguous "+path);return;}
     found=entry.Value;
    }
    if(!found){
     if(failures++<24){
      var audit=bones.GetEnumerator();var spine=new List<string>();
      while(audit.MoveNext()&&spine.Count<6)if(audit.Current.Key.EndsWith("Spine3")||audit.Current.Key.EndsWith("Spine2")||audit.Current.Key.EndsWith("Pelvis"))spine.Add(audit.Current.Key);
      Debug.LogWarning("[Rig] missing "+path+" on "+label+" skeleton="+bones.Count+" spine="+string.Join(" | ",spine));
     }
     return;
    }
    (aliases??=new())[path]=found;
   }
   if(aliases==null)return;
   foreach(var kv in aliases)bones[kv.Key]=kv.Value;
   if(logged++<12)Debug.Log("[Rig] "+mesh.name+" matched original bone names: "+aliases.Count);
  }catch(Exception e){if(failures++<24)Debug.LogWarning("[Rig] "+e.Message);}
 }
}









