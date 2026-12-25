const fs=require('fs'),en=JSON.parse(fs.readFileSync('web/en.json','utf8'))
function translate(s){
 return s.replace(/(\d+)\s*万卢布/g,'$10,000 RUB').replace(/[\u4e00-\u9fff]+/g,w=>en[w]??w).replaceAll('，',', ').replaceAll('。','. ').replaceAll('？','?')
}
const cs=String.raw`using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace Echo;
static class Language{
 public static bool English;
 public static Action<bool> Persist {get;set;}
 public static void Toggle(){English=!English;Persist?.Invoke(English);}
 static readonly Dictionary<string,string> words=new(){
 ${Object.entries(en).map(([k,v])=>'["'+k+'"]='+JSON.stringify(v)).join(',\n ')}
 };
 static readonly Dictionary<string,string> cache=new();
 public static string Text(string value){
  if(!English||string.IsNullOrEmpty(value))return value;
  if(cache.TryGetValue(value,out var found))return found;
  if(words.TryGetValue(value,out var exact))return exact;
  var s=Regex.Replace(value,@"(\d+)\s*万卢布","${'$'}{1}0,000 RUB");
  s=Regex.Replace(s,@"[一-鿿]+",m=>words.TryGetValue(m.Value,out var t)?t:m.Value);
  if(cache.Count>1024)cache.Clear();
  return cache[value]=s.Replace("，",", ").Replace("。",". ").Replace("？","?");
 }
}
`
fs.writeFileSync('src/Client/Language.cs',cs)
module.exports={translate,en}

