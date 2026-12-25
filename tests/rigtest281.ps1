$ErrorActionPreference='Stop'
$s=Get-Content src/Client/InfectionRig.cs -Raw
$methods=$s.Substring($s.IndexOf(' static bool InfectedMesh'),$s.IndexOf(' static void Check(Skin')-$s.IndexOf(' static bool InfectedMesh'))
$methods+=$s.Substring($s.IndexOf(' static Transform ChainRoot'),$s.IndexOf(' static bool InfectedMesh')-$s.IndexOf(' static Transform ChainRoot'))
$body=@"
using System;
using System.Collections.Generic;
using System.Linq;
class Obj{public int GetInstanceID()=>1; public T GetComponentInParent<T>() where T:new()=>new T();public static implicit operator bool(Obj a)=>a!=null; public string name="Zombie_top";public bool activeInHierarchy=true;}
class Transform:Obj{public Transform parent;public int position,localRotation;
 public Obj gameObject=new();
 public Dictionary<string,Transform> tree=new();
 public Transform Find(string key)=>tree.GetValueOrDefault(key);
}
class Player:Obj{public Obj gameObject=new();public bool IsYourPlayer=false; public Player Profile=>this;public Player Info=>this;public Player Settings=>this;public int Role=>1;public Player PlayerBones=>this;public Transform[] Upperarms;public Transform LeftPalm,RightPalm;public Transform transform=new();public bool IsObservedPlayer;public Transform[] roots;public Transform[] GetComponentsInChildren<T>(bool v)=>roots;}
class Skeleton:Obj{public Player owner=new(); public Dictionary<string,Transform> Bones=new();public Player GetComponentInParent<T>()=>owner;}
class Skin{public string[] _bonePaths; public string _rootBonePath="Root_Joint";public Skeleton _skeleton=new(); public SkinnedMeshRenderer _skinnedMeshRenderer=new();}
class SkinnedMeshRenderer:Obj{public Transform rootBone;public Transform[] bones; public Obj sharedMesh=new();}
class RigTest{
 class PendingBody{public Skin skin;public SkinnedMeshRenderer mesh;}
 class Motion{public List<SkinnedMeshRenderer> tops=new();public Player owner;public Transform left,right,body;public int pos,l,r;public float until;}
 static Dictionary<int,Motion> probes=new();
 static int audits=0;
 static bool IsInfected(int role)=>role==1;
 static int verified,failures;
 static void Schedule(Skin skin,SkinnedMeshRenderer mesh){}
 static class Debug{public static void LogWarning(string s)=>Console.WriteLine(s);public static void Log(string s)=>Console.WriteLine(s);}
$methods
 static void Main(){
 foreach(var side in new[]{"L","R"}){
  var arm="Base Human"+side;
  string path="Root_Joint/Base HumanPelvis/Base HumanSpine2/Base HumanSpine3/"+arm+"Collarbone/"+arm+"Upperarm/"+arm+"Forearm1/"+arm+"Palm";
  string target="Root_Joint/Base HumanPelvis/Base HumanSpine1/Base HumanSpine2/Base HumanSpine3/Base HumanRibcage/"+arm+"Collarbone/"+arm+"Upperarm/"+arm+"Forearm1/"+arm+"Forearm2/"+arm+"Forearm3/"+arm+"Palm";
  if(FullPath(path)!=target||FullPath(target)!=target)throw new Exception(side);
 }
 const string chest="Base HumanPelvis/Base HumanSpine2/Base HumanSpine3/";
 string[] names={chest+"Base HumanLCollarbone",chest+"Base HumanRCollarbone",chest+"Base HumanLCollarbone/Base HumanLUpperarm"};
 Transform Root(){var t=new Transform{name="Root_Joint"};foreach(var n in names)t.tree.Add(n,new Transform());return t;}
 var a=Root();var b=Root();var s=new Skin{_bonePaths=names.Select(n=>"Root_Joint/"+n).ToArray()};
 var m=s._skinnedMeshRenderer;
 m.bones=b.tree.Values.ToArray();m.rootBone=b;
 s._skeleton.owner.roots=new[]{a,b};
 if(Exact(s,m,out _)||s._skeleton.Bones.Count>0)throw new Exception("ambiguous");
 b.tree.Remove(names[2]);
 if(!Exact(s,m,out var root)||root!=a)throw new Exception("unique hierarchy");
 Verify(s,root);
 if(m.rootBone!=a||!m.bones.SequenceEqual(a.tree.Values))throw new Exception("rebind");
 a.gameObject.activeInHierarchy=false;
 if(Exact(s,m,out _))throw new Exception("inactive or partial");
 var owner=s._skeleton.owner;
 owner.IsObservedPlayer=true;
 var pair=new[]{"L","R"}.Select(side=>chest+"Base Human"+side+"Collarbone/Base Human"+side+"Upperarm").ToArray();
 s._bonePaths=pair.Select(p=>"Root_Joint/"+p).ToArray();
 var todo=new PendingBody{skin=s,mesh=m};
 m.bones=new[]{b,b};
 if(Retry(todo,0))throw new Exception("premature");
 owner.Upperarms=new[]{new Transform{parent=b},new Transform{parent=b}};
 b.tree[FullPath(s._bonePaths[0]).Substring(11)]=owner.Upperarms[0];
 if(Retry(todo,0)||m.bones[0]!=b)throw new Exception("partial");
 b.tree[FullPath(s._bonePaths[1]).Substring(11)]=owner.Upperarms[1];
 if(!Retry(todo,1)||!m.bones.SequenceEqual(owner.Upperarms)||m.rootBone!=b)throw new Exception("late");
 owner.IsObservedPlayer=false;
 if(!Retry(todo,2)||!m.bones.SequenceEqual(owner.Upperarms))throw new Exception("repeat");
 Console.WriteLine("Rig path tests passed");
 }
}
"@
$body|Set-Content artifacts/rigtest281.cs -Encoding UTF8
$r=Get-Content artifacts/Server.rsp|Where-Object {$_ -like '/r:*'}
$r+=@('/out:artifacts/rigtest281.dll','/target:exe','/nostdlib','/nologo','artifacts/rigtest281.cs')
$r|Set-Content artifacts/rigtest281.rsp
dotnet $compiler '@artifacts/rigtest281.rsp'
if($LASTEXITCODE){throw 'compile'}
dotnet exec --runtimeconfig "$runtime/SPT.Server.runtimeconfig.json" artifacts/rigtest281.dll







if($LASTEXITCODE){throw "test run failed"}
