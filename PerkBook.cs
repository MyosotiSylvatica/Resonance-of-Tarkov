using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
namespace Echo;
static class PerkBook {
 public sealed class Entry{
  public string Name{get;set;}
  public string Detail{get;set;}
  public string PathName{get;set;}
 }
 static Entry[] zh,en;
 static volatile bool ready;
 public static void Load(string root){
  var names=new string[Season.Ids.Length];
  try{
   using var file=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"database","season","perks.json")));
   foreach(var row in file.RootElement.GetProperty("personal").EnumerateArray()){
    int i=Array.IndexOf(Season.Ids,row.GetProperty("id").GetString());
    if(i<0)continue;
    var f=Path.GetFileName(row.GetProperty("imageUrl").GetString());
    if(f?.Length==28&&f.EndsWith(".png")&&f.Take(24).All(Uri.IsHexDigit))names[i]=Path.Combine(root,"images","seasonal-perks",f);
   }
  }catch(Exception ex){Console.WriteLine("[RoT] "+ex.Message);}
  Entry[] Read(bool english){
   var fallback=english?Season.En:Season.Zh;
   var rows=fallback.Select((t,i)=>new Entry{Name=t,Detail=t,PathName=names[i]}).ToArray();
   try{
    using var doc=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"database","locales","global",english?"en.json":"ch.json")));
    for(int i=0;i<rows.Length;i++){
     string id=Season.Ids[i];
     if(doc.RootElement.TryGetProperty(id+" name",out var n))rows[i].Name=n.GetString()??fallback[i];
     if(doc.RootElement.TryGetProperty(id+" description",out var d))rows[i].Detail=d.GetString()??fallback[i];
    }
   }catch(Exception ex){Console.WriteLine("[RoT] "+ex.Message);}
   rows[2].Detail=english?"Hydration drains 20% faster (×1.20 in this build). The original tooltip says 15%.":"水分消耗速度增加 20%（本机配置 ×1.20，原说明为 15%）。";
   rows[20].Detail=english?"Save this perk, then claim 25,000 RUB by mail once per season week.":"保存该词条后，在配点页领取 25,000 卢布。每赛季周一次，系统邮件发放。";
   rows[24].Detail=english?"Save this perk, then claim one Kappa by mail here. Once per season, including after resets.":"保存后在配点页领取 Kappa 安全箱，系统邮件发放。每赛季限一次，洗点不重置。";
   rows[32].Detail=english?"Grants 4 allocation points. No additional native effect is defined.":"获得 4 点配点。本机配置没有额外的角色属性效果。";
   return rows;
  }
  zh=Read(false);en=Read(true);ready=true;
 }
 public static Entry Get(int i,bool english)=>ready?(english?en:zh)[i]:null;
 public static string Web(bool english){
  if(!ready)return "[]";
  return JsonSerializer.Serialize((english?en:zh).Select(row=>{
   string icon="";
   try{if(File.Exists(row.PathName))icon=Convert.ToBase64String(File.ReadAllBytes(row.PathName));}catch(IOException){}
   return new{name=row.Name,detail=row.Detail,icon};
  }));
 }
}
