const fs=require('fs'),read=p=>fs.readFileSync(__dirname+'/'+p,'utf8')
const dictionary=JSON.parse(read('ru.json'))
function localize(dict){
 const lookup=new Map(Object.entries(dict).filter(([k])=>k.trim().length>=3).map(([k,v])=>[k.trim(),v.trim()]))
 const pattern=new RegExp('(?<![a-zA-Z])(?:'+[...lookup.keys()].sort((a,b)=>b.length-a.length).map(k=>k.replace(/[.*+?^${}()|[\]\\]/g,'\\$&')).join('|')+')(?![a-zA-Z])','g')
 function translate(node){
  if(node.nodeType===3){
   if(node.parentElement?.closest('style,script,svg,[translate=no]'))return
   const text=node.data
   const next=text.replace(pattern,s=>lookup.get(s))
   if(next!==text)node.data=next
  }else if(node.nodeType===1)node.childNodes.forEach(translate)
 }
 translate(document.body)
 new MutationObserver(records=>records.forEach(r=>r.addedNodes.forEach(translate))).observe(document.body,{subtree:true,childList:true})
}
const layout='<style>html[lang=ru] body{font-family:Arial,sans-serif;line-height:1.35}html[lang=ru] button{white-space:normal;overflow-wrap:anywhere;min-width:0;max-width:100%}.cols>*{min-width:0}.perk>span{overflow-wrap:anywhere}.cards{grid-template-columns:repeat(auto-fit,minmax(min(205px,100%),1fr))}@media(max-width:780px){.cols{grid-template-columns:1fr}nav button{flex:1 1 125px}}</style>'
let html=read('Pass.en.html').replace('</html>',layout+'</html>').replace('lang=zh','lang=ru').replace('· Blockade</title>','· Блокада</title>').replace("location.href='/ru'+","location.href='/'+").replaceAll("location.pathname==='/en'","location.pathname==='/ru'").replaceAll("'/perks/en'","'/perks/ru'").replace("'+safe(a.Name)+'","<span translate=no>'+safe(a.Name)+'</span>").replace('loadBook()\nrequest()',()=> '('+localize.toString()+')('+JSON.stringify(dictionary)+');\nloadBook()\nrequest()')
if(!html.includes('new MutationObserver'))throw Error('missing web entry')
for(const m of html.matchAll(/<script>([\s\S]*?)<\/script>/g))new Function(m[1])
fs.writeFileSync(__dirname+'/Pass.ru.html',html)
