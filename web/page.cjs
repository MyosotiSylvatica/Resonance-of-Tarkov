const fs=require('fs')
let html=fs.readFileSync('web/Pass-V3.html','utf8')
let sheet=html.slice(html.indexOf('const $='),html.indexOf('let tab=')).replace(/const \$=.*?, sprites=/,'const sprites=')
let ui=fs.readFileSync('web/ui.js','utf8').replace(/.*setProperty\('--p:'.*/,'')
html=html.slice(0,html.indexOf('<script>'))+'<script>'+sheet+ui+'</script>'+html.slice(html.indexOf('<script>',html.indexOf('<script>')+1),html.indexOf('const options=')).split('<script>\nconst options')[0]
html=html.slice(0,html.lastIndexOf('<script>'))+'<style>.cards svg{height:68px;display:block;margin:auto}.cols button{width:100%;text-align:left;margin:3px}.panel{line-height:1.8}</style></html>'
html=html.replace('SEASON 01　 /　剩余 42 天','同步中').replace('<i>同步中','<i id=hero>同步中').replace('<strong>LV. 40','<strong id=lvl>LV. —').replace('<small>680 / 1,000 XP','<small id=xp>—').replace('<div class=bar style="--p:68%"','<div id=bar class=bar style="--p:0%"').replace(/<section id=view>.*<\/footer>/,'<div class=row><small id=last></small><button onclick="request()">刷新进度</button></div><div id=msg aria-live=polite></div><section id=view></section><footer>SPTECHO　/　S01　·　战局后请刷新</footer>')
const {translate,en}=require('./locale.cjs')
html=html.replaceAll('SPTECHO','Resonance of Tarkov').replace('</head>','<style>body,button,input{font-family:Segoe UI,Microsoft YaHei,sans-serif}.hero:after,.cell:after{display:none}.cell svg,.cards svg{display:none!important}.cell{background:#142326;border:1px solid #364848}.bar{background:linear-gradient(90deg,var(--b) var(--p),#43545a var(--p))}#lvl,#wallet,#xp{font-family:Consolas,monospace;font-variant-numeric:tabular-nums}</style></head>')
const langButton='<button onclick="location.href=LANG+location.hash">中 / EN</button>'
const insert=(s,url)=>s.replace('<span id=wallet>',langButton.replace('LANG',"'"+url+"'")+'<span id=wallet>')
let english=translate(html.replace("官方文件 100 级解锁，取件后在官方通行证上交。","Official documents unlock at pass level 100. Collect by mail and submit in the official pass. ")).replace('lang="zh-CN"','lang="en"').replace('if(x.error)',"const tr="+translate.toString()+";const en="+JSON.stringify(en)+";for(const k of ['msg','error'])if(x[k])x[k]=tr(x[k]);if(x.s){for(const k of ['Last','Summary'])if(x.s[k])x.s[k]=tr(x.s[k]);for(const v of x.rewards||[])v.Label=tr(v.Label)}if(x.error)")
const pack=JSON.parse(fs.readFileSync('web/webSeason.json','utf8'))
const m=require('./market.json')
const put=(s,lang)=>s.replace('__MARKET__',JSON.stringify({names:lang==='zh'?m.names:m.names.map(translate),boxes:lang==='zh'?m.cn:m.us,ranks:lang==='zh'?m.titles:m.english,pages:m.pages,groups:['5.56 / 5.45 / .300','7.62 / 9×39',lang==='zh'?'短弹与特种':'PDW / Special'],unlimited:lang==='zh'?'不限购 · 每盒发数 × 盒数':'Unlimited · rounds × packs'})).replace('__SEASON_DATA__',JSON.stringify({cost:pack.cost,conf:pack.conf,perks:pack[lang],rank:lang==='zh'?pack.zhRank:pack.enRank}))
html=put(html,'zh').replace('Blockade / Prapor · 20 PMC tasks','封锁线 / 前往 Prapor 接取 20 节 PMC 任务')
english=insert(put(english,'en'),'/')
html=insert(html,'/en')
for(const v of [english,html]){
 if(!v.includes('中 / EN'))throw Error('toggle')
 for(const m of v.matchAll(/<script>([\s\S]*?)<\/script>/g))new Function(m[1])
}
fs.writeFileSync('web/Pass.en.html',english.replaceAll('额外赠送黑色军团装备箱','Bonus Black Division crate'))
fs.writeFileSync('web/Pass.html',html)
for(const page of [html,english]){
let scripts=[...page.matchAll(/<script>([\s\S]*?)<\/script>/g)].map(m=>m[1])
scripts.forEach(x=>new Function(x))
if(scripts.length!==2||!html.includes('resetArt()'))throw Error('HTML')
let nodes={},location={hash:'#x',pathname:page===english?'/en':'/'},document={getElementById:id=>nodes[id]??={style:{setProperty(){}},close(){}}}
eval(scripts[0].slice(0,scripts[0].lastIndexOf('loadBook()'))+`
s={Level:40,Day:2,Xp:40800,Rp:1480,Peak:2,Contracts:[],Daily:[],Weekly:[],Receipts:[]}
data={rewards:Array.from({length:200},(_,i)=>({Label:1,TC:10,Kind:[1,2,3,4,5,6,9][i%7]})),goals:[],bonus:[],board:[],prices:[]}
if(perks.length!==34||season.rank.length!==7)throw Error("Season metadata");for(tab=0;tab<6;tab++){render();if(!nodes.view.innerHTML)throw Error(tab)}
book=perks.map(name=>({name,detail:name,icon:'AA=='}));if(!setup().includes('perkInfo(33)'))throw Error('perk details');console.log('6 panels + 34 perk buttons OK')
if(fs.existsSync('artifacts/sample13.json')){
 data.modifiers=JSON.parse(fs.readFileSync('artifacts/sample13.json','utf8'))
 costs=data.modifiers.map(v=>v.cost);season.conf=data.modifiers.map(v=>v.conf);perks=data.modifiers.map(v=>location.pathname==='/en'?v.en:v.zh)
 const rendered=setup()
 if(!rendered.includes('perkInfo(55)')||rendered.includes('toggle(43)')||rendered.includes('toggle(46)')||!rendered.includes('disabled onclick="toggle(41)')||entry(32).name===book[32].name)throw Error('S2')
 s.Week=1;data.balance=500
 if(!shop().includes('DI FC1')||!shop().includes('FC1 Base'))throw Error("Ref parts")
 console.log('S2 web + parts passed')
}`)
}

