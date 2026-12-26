using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Utils;
namespace Echo;
public static class Chain{
 // EFT supplies a multiline bullet list in {0} and an already formatted value in {1}.
 public static void InstallSkillLabels(LocaleTable locales){
  foreach(var pair in locales.Global){
   int lang=pair.Key switch{"ch"=>0,"en"=>1,"ru"=>2,_=>-1};
   if(lang<0)continue;
   pair.Value.AddTransformer(dict=>{
    if(dict==null)return dict;
    void Label(string key,string zh,string en,string ru){
     dict["Perks/SkillTooltip/"+key+"{0}{1}"]=(lang==0?zh:lang==1?en:ru)+"\n{0}";
    }
    Label("XpUpMultiplier","技能升级速度加快 {1}","Skill leveling speed increased by {1}","Скорость прокачки выше на {1}");
    Label("XpDownMultiplier","技能升级速度减慢 {1}","Skill leveling speed reduced by {1}","Скорость прокачки ниже на {1}");
    Label("LevelCap","技能等级上限：{1}","Skill level cap: {1}","Максимальный уровень навыка: {1}");
    return dict;
   });
  }
 }
 static string Read(string file){using var s=typeof(Chain).Assembly.GetManifestResourceStream(file);using var r=new StreamReader(s);return r.ReadToEnd();}
 public static readonly HashSet<string> Ids=System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,System.Text.Json.JsonElement>>(Read("Chain.json")).Keys.ToHashSet();
 public static int Install(TemplateTable templates,LocaleTable locales,JsonUtil json){
  var batch=json.Deserialize<Dictionary<MongoId,Quest>>(Read("Chain.json"));
  if(batch.Count!=20)throw new InvalidDataException("Incomplete campaign");
  if(batch.Keys.Any(templates.Quests.ContainsKey))return 0;
  var texts=System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,string[]>>(Read("ChainLabels.json"));
  foreach(var pair in locales.Global){
   int i=pair.Key=="ch"?0:pair.Key=="ru"?2:1;
   pair.Value.AddTransformer(dict=>{
    if(dict==null)return dict;
    foreach(var line in texts)dict[line.Key]=line.Value[i];
    return dict;
   });
  }
  foreach(var q in batch)templates.Quests.Add(q.Key,q.Value);
  return batch.Count;
 }
}
