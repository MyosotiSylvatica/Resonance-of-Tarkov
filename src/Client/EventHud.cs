using System;
using RaidSpawnPoint=EFT.Game.Spawning.ISpawnPoint;
using PointArray=Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<EFT.Game.Spawning.ISpawnPoint>;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using EFT.Communications;
using EFT.Weather;
using Comfort.Common;
using UnityEngine;
using SPTushonka.Common.Http;
namespace Echo;
internal static class EventHud {
 public static int Finished;
 static PropertyInfo host,code,scav;
 static MethodInfo findCoop;
 static PropertyInfo serverFlag;
 internal static class Horde {
  static string token="";
  sealed class Watch {
   public Vector3 anchor;public float since,seen;public float redirect;
  }
  static readonly System.Collections.Generic.Dictionary<int,Watch> watch=new();
  static readonly System.Collections.Generic.List<int> expired=new();

  static float nextWalk;static int cursor,walkLogs;
  static readonly System.Collections.Generic.List<Vector3> living=new();
  static void Patrol(float now){
   if(!authority||token==""||now<nextWalk)return;
   nextWalk=now+.5f;
   try{
    var world=Singleton<EFT.GameWorld>.Instance;if(!world)return;
    var players=world.AllAlivePlayersList;
    expired.Clear();
    foreach(var pair in watch)if(now-pair.Value.seen>30)expired.Add(pair.Key);
    foreach(int k in expired)watch.Remove(k);
    int count=players.Count;
    living.Clear();
    for(int j=0;j<count;j++){
     var h=players[j];if(h&&!h.IsAI&&h.HealthController?.IsAlive==true)living.Add(h.Position);
    }
    if(living.Count==0)return;
    int orders=0;
    for(int i=0;i<count;i++){
     if(cursor>=count)cursor=0;
     var p=players[cursor++];
     if(!p||!p.IsAI||p.Profile?.Info?.Settings?.Role is not (EFT.WildSpawnType.infectedAssault or EFT.WildSpawnType.infectedScreamer or EFT.WildSpawnType.infectedCivil or EFT.WildSpawnType.infectedPmc or EFT.WildSpawnType.infectedLaborant))continue;
     int key=p.GetInstanceID();var pos=p.Position;
     var bot=p.AIData?.BotOwner;
     if(!bot||bot.BotState!=EFT.EBotState.Active||bot.Memory==null||bot.Memory.HaveEnemy||bot.Memory.IsUnderFire||bot.Mover==null){
      watch.Remove(key);continue;
     }
     if(!watch.TryGetValue(key,out var state))watch[key]=state=new Watch{anchor=pos,since=now};
     state.seen=now;
     var focus=living[0];float dist=(focus-pos).sqrMagnitude;
     foreach(var h in living){float d=(h-pos).sqrMagnitude;if(d<dist){focus=h;dist=d;}}
     if(!HordePolicy.Pursue(heavy,dist)){state.anchor=pos;state.since=now;continue;}
     if((pos-state.anchor).sqrMagnitude>1.44f){state.anchor=pos;state.since=now;}
     if(now<state.redirect)continue;
     bool stalled=now-state.since>=10;
     state.redirect=now+(heavy?2f:4f);
     if(stalled)state.since=now;
     if(!UnityEngine.AI.NavMesh.SamplePosition(focus,out var goal,4,-1))continue;
     // Repath idle infected in batches. Never mark a hidden player as visible.
     bot.GoToPoint(goal.position,false,2f,false,true,true,false,stalled);
     if(++orders>=5)break;
    }
   }catch(Exception e){nextWalk=now+10;if(walkLogs++<40)UnityEngine.Debug.LogWarning("[Resonance] patrol "+e.Message);}
  }

  static float poll,wave;
  static int turn,remaining;
  static float nextBatch;
  static string lastZone="";
  static readonly System.Collections.Generic.List<Vector3> infectedPositions=new();
  static readonly System.Collections.Generic.List<Vector3> targets=new();
  static readonly System.Collections.Generic.Dictionary<string,float> blocked=new();
  static readonly System.Collections.Generic.HashSet<string> visited=new();
  static float waveAt;
  static int pendingAlive;
  static readonly System.Collections.Generic.List<RaidSpawnPoint> safePoints=new(),selectedPoints=new();
  static BotZone filtered;
  static PointArray savedPoints,leasedPoints;
  static float restoreAt;
  static void RestorePoints(){
   try{
    if(filtered&&leasedPoints!=null&&filtered._spawnPoints?.Pointer==leasedPoints.Pointer)
     filtered._spawnPoints=savedPoints;
   }catch(Exception ex){UnityEngine.Debug.LogWarning("[Resonance] spawn point restore "+ex.Message);}
   finally{filtered=null;savedPoints=leasedPoints=null;restoreAt=0;safePoints.Clear();selectedPoints.Clear();}
  }
  static string NextZone(EFT.BotsController bots,Vector3 focus,float now,out int slots){
   string best=null;float bestScore=float.MaxValue;int capacity=0;
   visited.Clear();BotZone chosen=null;
   void Consider(BotZone z){
    if(z==null||z.SnipeZone||string.IsNullOrEmpty(z.NameZone)||!visited.Add(z.NameZone))return;
    if(blocked.TryGetValue(z.NameZone,out var until)&&until>now)return;
    var points=z.SpawnPoints;if(points==null||points.Length==0)return;
    float closest=float.MaxValue,dist=float.MaxValue,sum=0;int valid=0;Vector3 nearest=default;
    safePoints.Clear();
    for(int k=0;k<points.Length;k++){
     var point=points[k];if(point==null)continue;
     var pos=point.Position;
     float d=Vector3.Distance(pos,focus);
     if(!HordePolicy.InRing(d)||point.SpawnBlocked)continue;
     bool safe=true;
     foreach(var human in targets)if((pos-human).sqrMagnitude<45*45){safe=false;break;}
     if(!safe)continue;
     safePoints.Add(point);
     sum+=d;valid++;
     if(d<dist){dist=d;nearest=pos;}
     closest=Math.Min(closest,d);
    }
    if(valid==0)return;
    int crowd=0;
    foreach(var zed in infectedPositions)if((zed-nearest).sqrMagnitude<65*65)crowd++;
    float score=HordePolicy.ZoneScore(closest,dist,sum/valid,crowd,lastZone==z.NameZone);
    if(valid<points.Length)score+=200+50f*(points.Length-valid)/points.Length;
    if(score<bestScore){
     best=z.NameZone;bestScore=score;capacity=valid;chosen=z;
     selectedPoints.Clear();selectedPoints.AddRange(safePoints);
    }
   }
   var zones=bots.BotSpawner.SpawnZones(false).GetEnumerator();
   try{while(zones.MoveNext())Consider(zones.Current);}finally{zones.Dispose();}
   if(chosen&&capacity<chosen.SpawnPoints.Length){
    var subset=new PointArray(capacity);
    for(int i=0;i<capacity;i++)subset[i]=selectedPoints[i];
    savedPoints=chosen._spawnPoints;leasedPoints=subset;filtered=chosen;
    restoreAt=now+35;chosen._spawnPoints=subset;
   }
   slots=capacity;
   return best;
  }
  static int goal,total,shown;
  static bool authority,heavy,stopped,uav;
  static int soloLimit,squadLimit;
  internal static bool Scheduling=>authority&&token!="";
  static int stopAttempts;
  internal static bool Heavy=>heavy;
  static IWeatherDebug fog;
  static bool enabledBefore;
  static float fogBefore,nextFog;
  static void RestoreWeather(){
   try{if(fog!=null){fog.Fog=fogBefore;fog.Enabled=enabledBefore;}}
   catch(Exception e){UnityEngine.Debug.LogWarning("[Resonance] fog cleanup "+e.Message);}
   fog=null;
  }
  static void HeavyMap(float now){
   if(token==""||now<nextFog)return;
   nextFog=now+4;
   if(authority&&!stopped&&stopAttempts<12){
    stopAttempts++;
    try{
     object[] args={null};
     if(findCoop?.Invoke(null,args) is true){
      var game=args[0].GetType().GetProperty("LocalGameInstance")?.GetValue(args[0]);
      var controller=game?.GetType().GetProperty("GameController")?.GetValue(game);
      var routine=controller?.GetType().GetField("_nonWavesSpawnScenario",BindingFlags.Instance|BindingFlags.NonPublic)?.GetValue(controller);
      if(routine is EFT.NonWavesSpawnScenario routineImpl&&routineImpl){
       routineImpl.Stop();stopped=true;
       UnityEngine.Debug.Log("[Resonance] infection host non-wave spawning stopped");
      }
     }
    }catch(Exception e){if(stopAttempts==1)UnityEngine.Debug.LogWarning("[Resonance] non-wave stop "+e.Message);}
    if(!stopped&&stopAttempts==12)UnityEngine.Debug.LogWarning("[Resonance] no confirmed non-wave stop; scenario may be absent");
   }
   try{
    if(!heavy)return;
    var weather=WeatherController.Instance;
    var debug=weather?.WeatherDebug;
    if(debug==null)return;
    if(fog==null||fog.Pointer!=debug.Pointer){
     RestoreWeather();fog=debug;enabledBefore=debug.Enabled;fogBefore=debug.Fog;
     if(!enabledBefore)debug.CopyParams(weather.WeatherCurve);
    }
    debug.Fog=EFogType.Fog.ToValue();debug.Enabled=true;
   }catch(Exception e){UnityEngine.Debug.LogWarning("[Resonance] heavy fog "+e.Message);}
  }
  static Task<string> request;
  static Il2CppSystem.Threading.Tasks.Task spawning;
  static readonly System.Random rng=new();
  public static void Reset(){RestorePoints();Pulse.Reset();RestoreWeather();stopAttempts=0;authority=heavy=stopped=uav=false;blocked.Clear();token="";request=null;spawning=null;total=shown=0;}
  public static void Begin(string id,float now,bool severe,JsonElement data){
   RestorePoints();
   uav=data.TryGetProperty("uav",out var paid)&&paid.ValueKind==JsonValueKind.True;
   soloLimit=data.TryGetProperty("soloLimit",out var one)?Math.Clamp(one.GetInt32(),1,18):HordePolicy.DefaultLimit(severe,false);
   squadLimit=data.TryGetProperty("squadLimit",out var many)?Math.Clamp(many.GetInt32(),1,18):HordePolicy.DefaultLimit(severe,true);
   blocked.Clear();
   if(string.IsNullOrEmpty(id))return;
   watch.Clear();cursor=walkLogs=0;nextWalk=now+2;turn=remaining=0;lastZone="";nextBatch=0;pendingAlive=-1;targets.Clear();heavy=severe;nextFog=0;waveStarted=false;token=id;poll=now+2;wave=now+12;goal=Humans()>1?(heavy?60:30):(heavy?30:10);
   authority=hooked?serverFlag?.GetValue(null) is true:!AppDomain.CurrentDomain.GetAssemblies().Any(a=>a.GetName().Name=="Fika.Core");
   UnityEngine.Debug.Log($"[Resonance] infection scheduler authority={authority}");
  }
  static async Task<string> Progress(string room,int kills){
   try{return await Task.Run(()=>RequestHandler.PostJsonAsync("/echo/v17/pass",JsonSerializer.Serialize(new{Action="infectionProgress",Room=room,Level=kills}))).ConfigureAwait(false);}
   catch{return "";}
  }
  public static void Tick(float now){
   if(leasedPoints!=null&&now>=restoreAt)RestorePoints();
   if(token!=""&&now>=nextFog){if(Singleton<EFT.GameWorld>.Instance)HeavyMap(now);else{RestoreWeather();nextFog=now+3;}}
   if(token!=""||RaidPerks.Recon||Pulse.Visible)Pulse.Tick(now,uav&&token!="");
   Patrol(now);
   if(token==""||now<poll&&(!authority||now<wave))return;
   var w=Singleton<EFT.GameWorld>.Instance;
   if(!w){RestorePoints();RestoreWeather();poll=wave=now+3;return;}
   if(now>=poll){
    poll=now+8;
    try{
     if(request?.IsCompleted==true){
      string body=request.GetAwaiter().GetResult();request=null;
      if(!string.IsNullOrEmpty(body)){
       var response=JsonSerializer.Deserialize<JsonElement>(body);
       if(response.ValueKind==JsonValueKind.String)response=JsonSerializer.Deserialize<JsonElement>(response.GetString());
       if(response.TryGetProperty("target",out var target)&&target.GetInt32()>0){
        goal=target.GetInt32();total=response.GetProperty("count").GetInt32();
        if(total!=shown&&(shown<goal||total<goal)){
         shown=total;
         NotificationManager.DisplayMessageNotification(heavy?(Language.Russian?"Заражение · Оценка ":Language.English?"Heavy infection · Est. ":"重度感染区 · 预计 ")+Math.Min(goal,total)+" / "+goal+"  ·  "+Math.Min(60,total*(goal==30?2:1))+" TC":(Language.Russian?"Заражение · Убийства группы ":Language.English?"Infection · Squad kills  ":"感染区 · 清剿感染者  ")+Math.Min(goal,total)+" / "+goal,ENotificationDurationType.Default,ENotificationIconType.Note);
        }
       }
      }
     }
     if(request==null&&w.MainPlayer){
      var victims=w.MainPlayer.Profile.EftStats.Victims;int kills=0;
      for(int i=0;i<victims.Count;i++)if(victims[i].Role.ToString().StartsWith("infected",StringComparison.OrdinalIgnoreCase))kills++;
      request=Progress(token,kills);
     }
    }catch(Exception e){UnityEngine.Debug.LogWarning("[Resonance] infection progress "+e.Message);}
   }
   if(!authority||now<wave)return;
   wave=now+20;
   try{
    if(spawning!=null){
     if(!spawning.IsCompleted&&now-waveAt<35){wave=now+2;return;}
     if(!spawning.IsCompleted||spawning.IsFaulted||spawning.IsCanceled){
      RestorePoints();blocked[lastZone]=now+90;pendingAlive=-1;spawning=null;wave=now+12;
      UnityEngine.Debug.LogWarning("[Resonance] infected wave failed or timed out");return;
     }
     spawning=null;
    }
    int alive=0,humans=0;
    var players=w.AllAlivePlayersList;
    targets.Clear();infectedPositions.Clear();
    for(int i=0;i<players.Count;i++){
     var p=players[i];if(!p)continue;
     if(!p.IsAI){if(p.HealthController?.IsAlive==true){humans++;targets.Add(p.Position);}}
     else if(p.Profile?.Info?.Settings?.Role.ToString().StartsWith("infected",StringComparison.OrdinalIgnoreCase)==true){alive++;infectedPositions.Add(p.Position);}
    }
    if(humans==0)return;
    if(pendingAlive>=0){
     if(alive<=pendingAlive&&now-waveAt<12){wave=now+2;return;}
     if(alive<=pendingAlive)blocked[lastZone]=now+90;
     if(leasedPoints!=null){
      restoreAt=Math.Min(restoreAt,now+3);wave=restoreAt;pendingAlive=-1;return;
     }
     pendingAlive=-1;
    }
    if(remaining==0&&now<nextBatch){wave=nextBatch;return;}
    bool team=humans>1,done=total>=goal;
    float closest=float.MaxValue;int near=0;
    foreach(var zed in infectedPositions){
     float distance=float.MaxValue;
     foreach(var human in targets)distance=Math.Min(distance,Vector3.Distance(zed,human));
     if(distance<=100)near++;
     closest=Math.Min(closest,distance);
    }
    int cap=team?squadLimit:soloLimit;
    bool continuing=remaining>0;
    int budget=continuing?remaining:HordePolicy.Amount(humans,alive,waveStarted,done,rng.Next(0,12),heavy,cap);
    int amount=HordePolicy.Slice(budget,alive,humans,cap);
    UnityEngine.Debug.Log($"[Resonance] infection scan alive={alive} within100m={near} closestM={(alive==0?-1:(int)closest)} budget={budget} request={amount}");
    if(amount<=0){remaining=0;waveStarted=true;wave=Math.Max(wave,nextBatch);return;}
    var bots=Singleton<IBotGame>.Instance?.BotsController;
    if(bots?.BotSpawner==null)return;
    string area=NextZone(bots,targets[turn++%humans],now,out int slots);
    if(area==null){wave=now+12;UnityEngine.Debug.Log("[Resonance] no safe infected zone, retry in 12s");return;}
    amount=Math.Min(amount,slots);
    var nextWave=new EFT.SpawnWave{BotsCount=amount,Side=EFT.EPlayerSide.Savage,WildSpawnType=EFT.WildSpawnType.infectedAssault,
     Difficulty=BotDifficulty.normal,SpawnAreaName=area??"",Time=0,WithCheckMinMax=true};
    spawning=bots.ActivateBotsByWave(nextWave);waveAt=now;pendingAlive=alive;
    waveStarted=true;
    if(!continuing)nextBatch=now+HordePolicy.Delay(heavy,team,done,rng);
    lastZone=area;remaining=budget-amount;
    wave=now+6;
    UnityEngine.Debug.Log($"[Resonance] infection wave requested={amount} alive={alive} humans={humans} zone={nextWave.SpawnAreaName}");
   }catch(Exception e){RestorePoints();UnityEngine.Debug.LogWarning("[Resonance] infection wave "+e.Message);}
  }
  static bool waveStarted;
 }

 static int Humans(){
  try{
   object[] args={null};
   if(findCoop?.Invoke(null,args) is true)return (int)args[0].GetType().GetProperty("AmountOfHumans").GetValue(args[0]);
  }catch{}
  return 0;
 }
 static string aidToken="",near="";
 static float hp=-1,restored;
 static Task<string> treatment;
 static int tries;
 static void Medical(){
  if(aidToken==""||tries>=3)return;
  if(treatment!=null){
   if(!treatment.IsCompleted)return;
   var reply=treatment.GetAwaiter().GetResult();treatment=null;
   if(reply!=null&&reply.Contains("true")){aidToken="";return;}
  }
  var world=Singleton<EFT.GameWorld>.Instance;
  var me=world?world.MainPlayer:null;
  if(!me||me.HealthController==null||!me.HealthController.IsAlive)return;
  float value=me.HealthController.GetBodyPartHealth(EBodyPart.Common,false).Current;
  if(hp>=0&&value>hp){
   string partner="solo";
   var list=world.AllAlivePlayersList;
   for(int i=0;i<list.Count;i++){
    var p=list[i];
    if(p&&p!=me&&!p.IsAI&&(p.Position-me.Position).sqrMagnitude<=64){partner=p.ProfileId;break;}
   }
   if(partner!=near){near=partner;restored=0;}
   restored+=value-hp;
   if(restored>=5&&(partner!="solo"||Humans()<=1)){treatment=Send("aid",partner,aidToken);tries++;restored=0;}
  }
  hp=value;
 }
 static bool hooked;
 static int signal;
 static readonly SyncWindow sync=new();
 static string reason="pending";
 static float sentAt;
 static void Fail(string why){
  sync.Stop();result=null;Notify(9);
  UnityEngine.Debug.LogWarning("[Resonance] event sync stopped: "+why+" requests="+sync.Sent);
 }
 static float next,search;
 static string lastRoom="";
 internal static bool UsesFika=>hooked||AppDomain.CurrentDomain.GetAssemblies().Any(x=>x.GetName().Name=="Fika.Core");
 static float refreshRoom;
 static Task<string> result;
 static Task<string> loadout;
 static readonly SyncWindow loadoutSync=new();
 static void PollLoadout(float now){
  if(!loadoutSync.Active)return;
  if(!RaidPerks.Ready&&loadout?.IsCompleted==true){
   var text=loadout.GetAwaiter().GetResult();loadout=null;
   try{
    var data=JsonSerializer.Deserialize<JsonElement>(text);
    if(data.ValueKind==JsonValueKind.String)data=JsonSerializer.Deserialize<JsonElement>(data.GetString());
    if(data.TryGetProperty("s",out var s))RaidPerks.BeginRaid(s);
   }catch(Exception e){UnityEngine.Debug.LogWarning("[Resonance] loadout: "+e.GetType().Name);}
  }
  if(RaidPerks.Ready||loadoutSync.Expired(now)){
   if(!RaidPerks.Ready)UnityEngine.Debug.LogWarning("[Resonance] No PMC loadout received");
   loadoutSync.Stop();loadout=null;return;
  }
  if(loadoutSync.StartRequest(now,loadout!=null))loadout=Send("raidLoadout","","");
 }
 static EFT.GameWorld previous;
 static void OnEvent(object value){
  switch(value.GetType().Name){
   case "FikaRaidStartedEvent":Interlocked.Exchange(ref signal,1);break;
   case "FikaGameEndedEvent":Interlocked.Increment(ref Finished);Interlocked.Exchange(ref signal,2);break;
  }
 }
 static void Hook(){
  var a=AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x=>x.GetName().Name=="Fika.Core");
  if(a==null)return;
  var utils=a.GetType("Fika.Core.Main.Utils.FikaBackendUtils");
  var evt=a.GetType("Fika.Core.Modding.FikaEventDispatcher")?.GetEvent("OnFikaEvent");
  if(evt==null||utils==null)return;
  findCoop=a.GetType("Fika.Core.Main.Components.CoopHandler")?.GetMethod("TryGetCoopHandler");
  serverFlag=utils.GetProperty("IsServer");host=utils.GetProperty("GroupId");code=utils.GetProperty("RaidCode");scav=utils.GetProperty("IsScav");
  evt.AddEventHandler(null,Delegate.CreateDelegate(evt.EventHandlerType,typeof(EventHud).GetMethod(nameof(OnEvent),BindingFlags.Static|BindingFlags.NonPublic)));
  hooked=true;
 }
 static async Task<string> Send(string action,string h,string c){
  int humans=action=="event"?Humans():0;
  try{return await Task.Run(()=>RequestHandler.PostJsonAsync("/echo/v17/pass",JsonSerializer.Serialize(new{Action=action,Host=h,Room=c,Humans=humans,SupportV1=true}))).ConfigureAwait(false);}
  catch(Exception ex){return "error:"+ex.GetType().Name;}
 }
 static float auditAt;
 static int samples;
 static void Audit(float now){
  if(samples<=0||now<auditAt)return;
  auditAt=now+45;samples--;
  try{
   var world=Singleton<EFT.GameWorld>.Instance;
   if(!world)return;
   var players=world.AllAlivePlayersList;
   int bots=0,zombies=0;
   for(int i=0;i<players.Count;i++){
    var p=players[i];
    if(!p||!p.IsAI)continue;
    bots++;
    if(p.Profile?.Info?.Settings?.Role.ToString().StartsWith("infected",StringComparison.OrdinalIgnoreCase)==true)zombies++;
   }
   UnityEngine.Debug.Log($"[Resonance] infection sample={4-samples} observedAI={bots} infectedAlive={zombies}");
  }catch(Exception e){UnityEngine.Debug.LogWarning("[Resonance] infection sample failed: "+e.Message);}
 }
 static void Reset(){RaidPerks.EndRaid();Horde.Reset();samples=0;aidToken=near="";hp=-1;restored=tries=0;treatment=null;sync.Stop();reason="pending";result=null;}
 public static void Tick(){
  float now=Time.unscaledTime;
  if(now<next)return;
  next=now+.25f;
  try{
   if(!hooked&&now>=search){search=now+10;Hook();}
   int change=Interlocked.Exchange(ref signal,0);
   if(!hooked){
    var world=Singleton<EFT.GameWorld>.Instance;
    if(world&&world.MainPlayer&&world!=previous){previous=world;change=1;}
    else if(!world&&previous!=null){previous=null;change=2;}
   }
   if(change==2){loadoutSync.Stop();loadout=null;Reset();lastRoom="";_=Send("lobby","","");return;}
   string h=host?.GetValue(null) as string??"",c=code?.GetValue(null) as string??"";
   if(change==0&&lastRoom!=""&&(h.Length!=24||c.Length!=6)&&!Singleton<EFT.GameWorld>.Instance){
    lastRoom="";_=Send("lobby","","");
   }
   if(h.Length==24&&c.Length==6&&(lastRoom!=h+c||now>=refreshRoom&&!Singleton<EFT.GameWorld>.Instance)&&change!=1){
    lastRoom=h+c;refreshRoom=now+60;_=Send("lobby",h,c);
   }
   if(change==1){
    UnityEngine.Debug.Log("[Resonance] Local raid detected");
    loadoutSync.Stop();loadout=null;
    Reset();lastRoom=h+c;
    if(scav?.GetValue(null) is true)return;
    loadoutSync.Begin(now);
    sync.Begin(now);
   }
   PollLoadout(now);
   if(!sync.Active){Audit(now);Horde.Tick(now);Medical();return;}
   if(sync.Expired(now)&&result?.IsCompleted!=true){Fail(result==null?reason:"timeout");return;}
   if(result!=null&&result.IsCompleted){
    var body=result.GetAwaiter().GetResult()??"";result=null;
    reason=body?.StartsWith("error:")==true?body:"invalid-response";
    try{
     var data=JsonSerializer.Deserialize<JsonElement>(body);
     if(data.ValueKind==JsonValueKind.String)data=JsonSerializer.Deserialize<JsonElement>(data.GetString());
     
     if(data.TryGetProperty("s",out var selection))RaidPerks.BeginRaid(selection);
     int value=data.GetProperty("kind").GetInt32();
     if(value is >=0 and <=8 or 10){
      if(sync.Sent>1||now-sentAt>2)UnityEngine.Debug.Log("[Resonance] event sync recovered requests="+sync.Sent+" lastSeconds="+(now-sentAt).ToString("0.0"));

      if(value==6)aidToken=data.GetProperty("token").GetString();
      if(value is 1 or 10){Horde.Begin(data.GetProperty("token").GetString(),now,value==10,data);samples=3;auditAt=now+30;}
      sync.Stop();Notify(value);return;
     }
     reason=data.TryGetProperty("reason",out var detail)?detail.GetString():"room-pending";
    }catch(JsonException){}catch(InvalidOperationException){}catch(System.Collections.Generic.KeyNotFoundException){}
   }
   if(result!=null)return;
   if(sync.Sent>=5||sync.Expired(now)){Fail(reason);return;}
   if(sync.StartRequest(now,result!=null)){sentAt=now;result=Send("event",h,c);}
  }catch(Exception e){Console.WriteLine("[Resonance] HUD "+e.Message);next=now+3;}
 }
 static void Notify(int kind){
  string text=Language.English?kind switch{
   1=>"Infection · 30 infected as a squad / 10 solo · 15 TC",
   2=>"Double pass XP · Mission rewards excluded",
   3=>"Sweep · 10 AI kills as a squad / 4 solo · 10 TC",
   4=>"Decapitation · Kill a boss together · 15 TC",
   5=>"All out · Everyone must survive and extract · 20 TC",
   6=>"Field care · Recover 5 HP within 8 m of a teammate or alone if solo · 10 TC",
   7=>"Hold out · 30 combined minutes / 10 solo · 500 pass XP",
   8=>"Logistics · Survive and extract for a random crate",
   10=>"Heavy infection · +50% XP · Solo 2 / Squad 1 TC per kill (60 max, half on death) · Extract +15 TC",
   9=>"Raid event unavailable · You can keep playing",
   _=>"Standard raid · No special event"
  }:kind switch{
   1=>"感染区 · 全队击杀 30 名感染者，单人 10 名 · 15 TC",
   2=>"双倍通行证经验 · 任务奖励不翻倍",
   3=>"联合清剿 · 全队击杀 10 名 AI，单人 4 名 · 10 TC",
   4=>"斩首行动 · 任意队员击杀首领 · 15 TC",
   5=>"全员撤离 · 全员成功撤离 · 20 TC",
   6=>"战地救援 · 队友 8 米内恢复 5 点生命，单排自疗 · 10 TC",
   7=>"坚守阵地 · 全队累计生存 30 分钟，单人 10 分钟 · 500 XP",
   8=>"后勤补给 · 成功撤离，每人一份随机物资箱",
   10=>"重度感染区 · 经验 +50% · 单人每只 2 TC / 组队 1 TC，最高 60，阵亡减半，撤离 +15 TC",
   9=>"事件信息暂不可用，可继续游戏",
   _=>"普通战局 · 本局无特殊事件"
  };
  try{
   NotificationManager.DisplayMessageNotification(CycleUI.Code+"  /  "+Language.Local(text),
    kind==0?ENotificationDurationType.Default:ENotificationDurationType.Long,
    kind switch{1 or 9 or 10=>ENotificationIconType.Alert,2=>ENotificationIconType.Achievement,_=>ENotificationIconType.Note});
  }catch(Exception e){UnityEngine.Debug.LogWarning("[Resonance] native notification: "+e.Message);}
 }
}









