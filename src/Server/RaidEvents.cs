using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Models.Spt.Config;
namespace Echo;

public sealed class EventOdds {
 public bool EnableInfectedZone{get;set;}=true;
 public bool EnableHeavyInfectedZone{get;set;}=true;
 public bool AllowHeavySelection{get;set;}=true;
 public bool RandomHeavy{get;set;}=false;
 public int SoloInfectedLimit{get;set;}=10;
 public int SquadInfectedLimit{get;set;}=16;
 public int HeavySoloLimit{get;set;}=14;
 public int HeavySquadLimit{get;set;}=18;
 public int HeavyInfectionPercent{get;set;}=5;
 public int InfectionPercent{get;set;}=15;
 public int DoubleXpPercent{get;set;}=20;
 public int InfectionIntensity{get;set;}=35;
 public int InfectionCap{get;set;}=22;
 public int SpecialWaveLimit{get;set;}=2;
 public int CoopPercent{get;set;}=30;
 public void Validate(){
  if(new[]{SoloInfectedLimit,SquadInfectedLimit,HeavySoloLimit,HeavySquadLimit}.Any(n=>n is <1 or >18))throw new InvalidDataException("Infected limits must be 1–18");
  if(HeavyInfectionPercent is <0 or >100||InfectionCap is <1 or >100||SpecialWaveLimit is <1 or >8||CoopPercent is <0 or >100||InfectionPercent is <0 or >100||DoubleXpPercent is <0 or >100||DoubleXpPercent+InfectionPercent>100||InfectionIntensity is <1 or >100)throw new InvalidDataException("Invalid raid event configuration");
 }
 public int Filter(int kind)=>kind switch{1 when !EnableInfectedZone=>0,10 when !EnableHeavyInfectedZone=>0,_=>kind};
 public int Pick(int roll,bool supported,bool outdoor=true){
  if(roll<DoubleXpPercent)return 2;
  roll-=DoubleXpPercent;
  if(roll<InfectionPercent)return supported&&outdoor?Filter(1):0;
  roll-=InfectionPercent;
  if(roll<CoopPercent)return 3+roll%6;
  return RandomHeavy&&supported&&outdoor&&roll-CoopPercent<HeavyInfectionPercent?Filter(10):0;
 }
 public static EventOdds Load(string file){
  lock(typeof(EventOdds))return ReadSettings(file);
 }
 static EventOdds ReadSettings(string file){
  try{
   if(!File.Exists(file))File.WriteAllText(file,JsonSerializer.Serialize(new EventOdds(),new JsonSerializerOptions{WriteIndented=true}));
   var raw=File.ReadAllText(file);
   var settings=JsonSerializer.Deserialize<EventOdds>(raw);settings.Validate();
   var doc=System.Text.Json.Nodes.JsonNode.Parse(raw).AsObject();
   bool changed=false;
   foreach(var entry in JsonSerializer.SerializeToElement(settings).EnumerateObject())
    if(!doc.ContainsKey(entry.Name)){doc[entry.Name]=System.Text.Json.Nodes.JsonNode.Parse(entry.Value.GetRawText());changed=true;}
   if(changed){
    try{
     File.WriteAllText(file+".upgrade",doc.ToJsonString(new JsonSerializerOptions{WriteIndented=true}));
     File.Move(file+".upgrade",file,true);
    }catch(IOException e){Console.Error.WriteLine("[Resonance] Could not update events.json: "+e.Message);}
     catch(UnauthorizedAccessException e){Console.Error.WriteLine("[Resonance] Read-only events.json: "+e.Message);}
   }
   return settings;
  }catch(Exception e){Console.Error.WriteLine("[Resonance] events disabled: "+e.Message);return new(){EnableInfectedZone=false,EnableHeavyInfectedZone=false,AllowHeavySelection=false,HeavyInfectionPercent=0,InfectionPercent=0,DoubleXpPercent=0,CoopPercent=0};}
 }
}
public sealed class RaidEvents(EventOdds odds,SeasonalEventConfig config,string file=null){
 sealed class Ticket(string raid,string map,string profile,int kind){
  public Ticket():this("","","",0){}
  public string Raid=raid,Map=map,Profile=profile;
  public int Kind=kind;
  public string Room="";
  public DateTime Time=DateTime.UtcNow;
  public bool Bound,Grouped,Finished;
  public Squad Squad=new();
  public string Aid="";
 }
 sealed class Squad{
  public string Id=Guid.NewGuid().ToString("N");
  public HashSet<string> Profiles=new();
  public Dictionary<string,int> Progress=new();
  public int Expected=1;
 }
 static void Join(Ticket member,Ticket leader){
  leader.Squad.Profiles.UnionWith(member.Squad.Profiles);
  leader.Squad.Expected=Math.Max(member.Squad.Expected,leader.Squad.Expected);
  member.Squad=leader.Squad;
  member.Grouped=leader.Grouped=true;

 }
 readonly object gate=new();
 sealed class Rooms{
  public Dictionary<string,Ticket> Current=new(),Groups=new();
  public Dictionary<string,Lobby> Waiting=new();
 }
 sealed class Lobby{public string Room;public DateTime Time;}
 static readonly JsonSerializerOptions codec=new(){IncludeFields=true,ReferenceHandler=System.Text.Json.Serialization.ReferenceHandler.Preserve};
 static Rooms Load(string path){
  if(path!=null&&File.Exists(path))try{return JsonSerializer.Deserialize<Rooms>(File.ReadAllText(path),codec)??new();}
  catch(Exception e){Console.Error.WriteLine("[Resonance] room recovery: "+e.Message);}
  return new();
 }
 readonly Rooms rooms=Load(file);
 Dictionary<string,Ticket> current=>rooms.Current;
 Dictionary<string,Ticket> groups=>rooms.Groups;
 Dictionary<string,Lobby> waiting=>rooms.Waiting;
 void Save(){
  if(file==null)return;
  try{File.WriteAllText(file+".tmp",JsonSerializer.Serialize(rooms,codec));File.Move(file+".tmp",file,true);}
  catch(Exception e){Console.Error.WriteLine("[Resonance] room save: "+e.Message);}
 }

 void Clean(){
  var now=DateTime.UtcNow;
  foreach(var d in new[]{current,groups})foreach(var k in d.Where(p=>p.Value.Time<now.AddHours(-4)).Select(p=>p.Key).ToArray())d.Remove(k);
  foreach(var k in waiting.Where(p=>p.Value.Time<now.AddMinutes(-5)).Select(p=>p.Key).ToArray())waiting.Remove(k);
 }
 public void Prune(){lock(gate){Clean();Save();}}
 static string Room(string host,string code)=>host?.Length==24&&code?.Length==6&&code.All(char.IsLetterOrDigit)?host+"/"+code:"";
 public string PendingReason(string user){
  lock(gate)return current.ContainsKey(user)?"waiting-host":"no-raid-ticket";
 }
 public int Sync(string user,string host,string code,bool prepare){
  lock(gate){
   Clean();
   string room=Room(host,code);
   if(prepare){
    if(room!="")waiting[user]=new Lobby{Room=room,Time=DateTime.UtcNow};
    else waiting.Remove(user);Save();
    return -1;
   }
   if(!current.TryGetValue(user,out var ticket)||ticket.Finished)return -1;
   if(ticket.Bound&&(ticket.Room!=""||room==""))return odds.Filter(ticket.Kind);
   if(room==""&&ticket.Room!="") {room=ticket.Room;host=room.Split('/')[0];}
   waiting.Remove(user);
   if(room!=""){
    string key=room+"/"+ticket.Map;
    if(host!=ticket.Profile&&host!=user){
     if(groups.TryGetValue(key,out var shared)&&(!shared.Squad.Profiles.Contains(ticket.Profile)||shared.Squad.Id==ticket.Squad.Id)){Join(ticket,shared);ticket.Kind=odds.Filter(shared.Kind);ticket.Room=room;ticket.Bound=true;Save();return odds.Filter(ticket.Kind);}
     var owner=current.FirstOrDefault(p=>p.Key==host||p.Value.Profile==host).Value;
     if(owner==null||owner.Finished||owner.Squad.Profiles.Contains(ticket.Profile)&&owner.Squad.Id!=ticket.Squad.Id||owner.Map!=ticket.Map||Math.Abs((owner.Time-ticket.Time).TotalMinutes)>15||owner.Room!=""&&owner.Room!=room)return -1;
     Join(ticket,owner);ticket.Kind=odds.Filter(owner.Kind);owner.Room=room;
    }
    groups[key]=ticket;ticket.Room=room;
   }
   ticket.Bound=true;Save();return odds.Filter(ticket.Kind);
  }
 }
 public bool Solo(string user,string raid){
  lock(gate){
   if(!current.TryGetValue(user,out var t)||!t.Bound||t.Raid!=raid||t.Grouped)return false;
   if(t.Room=="")return true;
   return (t.Room.StartsWith(t.Profile+"/")||t.Room.StartsWith(user+"/"))&&!current.Values.Any(x=>x!=t&&x.Room==t.Room&&x.Map==t.Map);
  }
 }
 public void Count(string user,int humans){
  lock(gate)if(current.TryGetValue(user,out var t)&&humans is >1 and <=16&&humans>t.Squad.Expected){t.Squad.Expected=humans;Save();}
 }
 public bool AllowsUav=>odds.EnableInfectedZone||odds.EnableHeavyInfectedZone;
 public int Limit(bool heavy,bool squad)=>heavy?(squad?odds.HeavySquadLimit:odds.HeavySoloLimit):(squad?odds.SquadInfectedLimit:odds.SoloInfectedLimit);
 public string BoundRaid(string user,int kind){
  lock(gate)return current.TryGetValue(user,out var t)&&t.Bound&&!t.Finished&&t.Kind==kind?t.Raid:"";
 }
 public void FinishRaid(string user,string raid){
  lock(gate)if(current.TryGetValue(user,out var t)&&t.Raid==raid){t.Finished=true;Save();}
 }
 public string Token(string user){
  lock(gate)return current.TryGetValue(user,out var t)?t.Squad.Id:"";
 }
 public (int Count,int Target) InfectionProgress(string user,string token,int kills){
  lock(gate){
   if(!current.TryGetValue(user,out var t)||t.Kind is not (1 or 10)||!t.Bound||t.Squad.Id!=token||kills<0||kills>10000)return (0,0);
   var progress=t.Squad.Progress;
   progress[t.Profile]=Math.Max(kills,progress.GetValueOrDefault(t.Profile));
   return (progress.Values.Sum(),Math.Max(t.Squad.Expected,t.Squad.Profiles.Count)>1?(t.Kind==10?60:30):(t.Kind==10?30:10));
  }
 }
 public bool Aid(string user,string token,string peer){
  lock(gate){
   if(!current.TryGetValue(user,out var t)||t.Kind!=6||t.Squad.Id!=token||!t.Bound)return false;
   if(peer=="solo"&&t.Squad.Expected==1&&t.Squad.Profiles.Count==1){t.Aid=t.Profile;Save();return true;}
   if(peer==t.Profile||!t.Squad.Profiles.Contains(peer))return false;
   t.Aid=peer;Save();return true;
  }
 }
 public SquadResult Snapshot(string user,Raid r,int applied,long now){
  lock(gate){
   if(!current.TryGetValue(user,out var t)||t.Raid!=r.Id)return null;
   if(t.Kind is 1 or 10)t.Squad.Progress[t.Profile]=r.Infected;
   var size=Math.Max(t.Squad.Expected,t.Squad.Profiles.Count);
   return new(t.Squad.Id,size,t.Kind,r.Result,r.Kills,r.Boss,r.Infected,r.Seconds,
    t.Kind==6&&(size==1?t.Aid==t.Profile:t.Aid!=""&&t.Aid!=t.Profile),applied,now);
  }
 }
 public string PmcMap(string user,string raid){
  if(string.IsNullOrWhiteSpace(raid))return null;
  // Only PMC starts create tickets. A modded server ID need not encode the side.
  lock(gate)if(current.TryGetValue(user,out var t)&&t.Raid==raid)return t.Map;
  var parts=raid.Split('.');
  return parts.Length>=2&&!string.IsNullOrWhiteSpace(parts[0])&&
   !parts[0].Equals("sandbox_start",StringComparison.OrdinalIgnoreCase)&&
   parts[1].Contains("pmc",StringComparison.OrdinalIgnoreCase)?parts[0].ToLowerInvariant():null;
 }
 public int Lookup(string user,string raid){
  lock(gate)return current.TryGetValue(user,out var ticket)&&ticket.Raid==raid?ticket.Kind:0;
 }
 public bool AllowSelection=>odds.EnableHeavyInfectedZone&&odds.AllowHeavySelection;
 public bool LobbyReady(string user){lock(gate)return waiting.TryGetValue(user,out var entry)&&entry.Time>DateTime.UtcNow.AddMinutes(-5);}
 public void Start(string user,string profile,StartLocalRaidRequestData request,StartLocalRaidResponseData response,bool enabled,Func<bool,bool> activate=null){
  lock(gate){
   Clean();
   string map=request.Location?.ToLowerInvariant();
   if(!enabled||string.IsNullOrEmpty(map)||map=="sandbox_start"||!string.Equals(request.PlayerSide,"pmc",StringComparison.OrdinalIgnoreCase)||response?.LocationLoot==null||string.IsNullOrEmpty(response.ServerId)){
    current.Remove(user);waiting.Remove(user);Save();return;
   }
   var loc=response.LocationLoot;
   var halloween=loc.Events?.Halloween2024;
   List<BossLocationSpawn> waves=null;
   if(config?.EventBossSpawns?.TryGetValue("halloweenzombies",out var maps)==true)maps.TryGetValue(map,out waves);
   bool supported=halloween!=null&&waves?.Count>0;
   bool infected=halloween?.InfectionPercentage>0;
   string room=waiting.Remove(user,out var lobby)?lobby.Room:"",key=room+"/"+map;
   // A lobby code may be reused. Retire its lookup, keeping old tickets for late settlements.
   if(room!=""&&groups.TryGetValue(key,out var oldGroup)&&oldGroup.Squad.Profiles.Contains(profile)
      &&(!current.TryGetValue(user,out var previous)||previous.Raid!=response.ServerId)){
    groups.Remove(key);
    foreach(var old in current.Values)if(old.Squad.Id==oldGroup.Squad.Id)old.Room="";
   }
   int kind;
   bool owner=room==""||room.StartsWith(user+"/")||room.StartsWith(profile+"/");
   bool eligible=owner&&AllowSelection&&supported&&!infected&&!map.StartsWith("factory")&&map!="laboratory";
   if(current.TryGetValue(user,out var prior)&&prior.Raid==response.ServerId)kind=prior.Kind;
   else if(eligible&&!(room!=""&&groups.ContainsKey(key))&&activate?.Invoke(room!="")==true){
    kind=10;
    // A joining client may have requested its location before the simulation host.
    if(room!="")foreach(var member in current.Values.Where(t=>t.Room==room&&t.Map==map))member.Kind=10;
   }
   else if(room!=""&&groups.TryGetValue(key,out var entry))kind=entry.Kind;
   else if(room!=""&&current.Values.FirstOrDefault(t=>t.Map==map&&t.Room==room) is {} peer)kind=peer.Kind;
   else kind=infected?1:odds.Pick(Random.Shared.Next(100),supported,!map.StartsWith("factory")&&map!="laboratory");
   kind=odds.Filter(kind);
   if(kind is 1 or 10&&!infected){
    if(!supported)kind=0;
    else{
     bool heavy=kind==10;
     response.LocationLoot=loc=heavy?loc with{
      Waves=[],BossLocationSpawn=[],MinMaxBots=[],OldSpawn=false,NewSpawn=false,OfflineOldSpawn=false,OfflineNewSpawn=false,
      BotMarksman=0,BotAssault=0
     }:loc with{
      Waves=loc.Waves?.Where(x=>x.WildSpawnType.ToString().ToLowerInvariant() is "pmcusec" or "pmcbear").ToList()??[],
      MinMaxBots=[],BotMarksman=0,BotAssault=0
     };
     if(loc.NonWaveGroupScenario is {} scenario)loc.NonWaveGroupScenario=scenario with{IsEnabled=false,Chance=0};
     loc.BotEasy=loc.BotNormal=loc.BotHard=loc.BotImpossible=0;
     // Follow SPT's Halloween rules on the raid copy only. Do not activate global events.
     var intensity=Math.Min(odds.InfectionIntensity,odds.InfectionCap);
     var settings=config.Events?.FirstOrDefault(e=>string.Equals(e.Name,"halloween",StringComparison.OrdinalIgnoreCase))?.Settings;
     var rules=settings?.LocationOverrides?.GetValueOrDefault(map);
     var exempt=settings?.ZombieSettings?.UnscaledBosses;
     var existing=loc.BossLocationSpawn??new();
     if(!heavy&&settings?.ZombieSettings!=null){
      existing=existing.Select(b=>{
       if(string.IsNullOrEmpty(b.BossName)||b.BossName.StartsWith("infected",StringComparison.OrdinalIgnoreCase))return b;
       if(rules?.ZeroChanceBosses?.Contains(b.BossName)==true)return b with{BossChance=0};
       if(exempt?.Contains(b.BossName)==true||b.BossChance==null)return b;
       return b with{BossChance=Math.Ceiling(b.BossChance.Value*(100-intensity)/100d)};
      }).ToList();
     }
     // Keep the non-infected factions and other mods' custom roles intact.
     if(loc.BotLocationModifier is {} modifier&&rules?.AdditionalHostilitySettings is {} overrides){
      var rows=modifier.AdditionalHostilitySettings?.ToList()??new List<AdditionalHostilitySettings>();
      foreach(var rule in overrides){
       if(rule.BotRole?.StartsWith("infected",StringComparison.OrdinalIgnoreCase)!=true)continue;
       rows.RemoveAll(r=>string.Equals(r.BotRole,rule.BotRole,StringComparison.OrdinalIgnoreCase));
       rows.Add(rule with{});
      }
      loc.BotLocationModifier=modifier with{AdditionalHostilitySettings=rows};
     }
     var unique=existing.Select(b=>b.BossName).ToHashSet();
     // The seasonal table contains screamers and Tagilla, not ordinary infected.
     var added=new List<BossLocationSpawn>();
     if(!unique.Contains("infectedAssault")){
      var seed=waves.FirstOrDefault(b=>b.BossName=="infectedScreamer")??waves[0];
      added.Add(seed with{BossName="infectedAssault",BossEscortType="infectedAssault",BossEscortAmount="2",
       BossChance=100,Time=-1,IgnoreMaxBots=false,ForceSpawn=false,Supports=null});
     }
     foreach(var wave in waves.OrderByDescending(b=>b.BossName=="infectedScreamer")){
      if(added.Count>=odds.SpecialWaveLimit)break;
      if(heavy&&wave.BossName!="infectedScreamer")continue;
      if(unique.Add(wave.BossName)&&wave.BossName!="infectedAssault")added.Add(wave with{IgnoreMaxBots=false});
     }
     loc.BossLocationSpawn=existing.Concat(added).ToList();
     Console.WriteLine($"[Resonance] infection map={map} heavy={heavy} intensity={Math.Min(odds.InfectionIntensity,odds.InfectionCap)} scheduled="+string.Join(",",added.Select(b=>$"{b.BossName}+{b.BossEscortAmount}@{b.BossChance}%")));
     loc.Events=loc.Events with{Halloween2024=halloween with{InfectionPercentage=intensity,MinSpawnDistToPlayer=45,TargetPointSearchRadiusLimit=150,ZombieCallRadiusLimit=150}};
    }
   }
   var ticket=new Ticket(response.ServerId,map,profile,kind){Room=room};
   if(prior?.Raid==response.ServerId){ticket.Finished=prior.Finished;ticket.Grouped=prior.Grouped;ticket.Bound=prior.Bound;ticket.Room=prior.Room;}
   if(ticket.Room!="")foreach(var pair in current)if(pair.Key!=user&&pair.Value.Room==ticket.Room&&pair.Value.Map==map)pair.Value.Grouped=ticket.Grouped=true;
   ticket.Squad.Profiles.Add(profile);
   if(prior?.Raid==response.ServerId){ticket.Squad=prior.Squad;ticket.Aid=prior.Aid;}
   else if(room!=""){
    var known=groups.GetValueOrDefault(key)??current.Values.FirstOrDefault(x=>x.Room==room&&x.Map==map);
    if(known!=null)Join(ticket,known);
   }
   current[user]=ticket;
   if(room!=""&&(room.StartsWith(profile+"/")||room.StartsWith(user+"/")))groups[key]=ticket;
   Save();
  }
 }
}

