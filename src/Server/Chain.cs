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
