const token=location.hash.slice(1), $=id=>document.getElementById(id)
let data,s,tab=0,start=1,picks=[],pending=false
const labels=['通行证','赛季配点','排位段位','任务中心','TarCoin 商店','排行榜']
const market=__MARKET__,names=market.names,ranks=market.ranks
const rank=p=>ranks[Math.min(6,Math.floor(p/500))]
const initialSeason=__SEASON_DATA__
let season={...initialSeason},costs=season.cost,perks=season.perks
const controls=(text,code,off=false)=>'<button '+(off?'disabled':'')+' onclick="'+code+'">'+text+'</button>'
const safe=t=>String(t??'PMC').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;')
function dialog(title,html){
 $('pop').innerHTML='<div class=row><strong>'+title+'</strong>'+controls('关闭',"$('pop').close()")+'</div><div class=cards>'+html+'</div>'
 $('pop').showModal()
}
async function request(Action='view',args={}){
 if(pending)return
 pending=true
 $('pop').close()
 $('msg').textContent='同步中…'
 try{
  const res=await fetch('/api',{method:'POST',headers:{'Content-Type':'application/json','X-Echo':token},body:JSON.stringify({Action,Revision:s?.Revision??0,...args}),signal:AbortSignal.timeout(20000)})
  if(!res.ok)throw Error('HTTP '+res.status)
  let x=await res.json()
  if(typeof x==='string')x=JSON.parse(x)
  if(x.error){$('msg').textContent=x.error;return}
  if(!x.s)throw Error('版本不匹配')
  data=x;s=x.s;
  season={...initialSeason};costs=season.cost;perks=season.perks
  if(x.modifiers){
   costs=x.modifiers.map(r=>r.cost)
   perks=x.modifiers.map(r=>location.pathname==='/en'?r.en:r.zh)
   season.conf=x.modifiers.map(r=>r.conf)
  }
  if(Action!=='loadout')picks=s.Perks.slice()
  if(!window.loaded){start=1+6*Math.floor(Math.max(0,s.Level-1)/6);window.loaded=true}
  render()
  $('msg').textContent=x.msg||'同步完成'
 }catch(e){$('msg').textContent='同步未确认，请在角色主菜单刷新并核对余额。'+e.message}
 finally{pending=false}
}
function reward(l,t){
 const v=data.rewards[2*(l-1)+t]
 return [v.Kind===4?'三选一 + '+v.TC+' TC':v.Label+(!t&&v.TC?' + '+v.TC+' TC':''),({1:0,2:3,3:1,4:6,7:6,9:3})[v.Kind]??5]
}
function claim(l,t){
 if(l%20)return request('claim',{Level:l,Track:t})
 dialog((t&&l>=80?'额外赠送黑色军团装备箱 · ':'')+'LV.'+l+' · 选定即领取',market.boxes.slice(t*3,t*3+3).map((a,j)=>controls(a,"request('claim',{Level:"+l+",Track:"+t+",Choice:"+j+"})")).join(''))
}
function track(){
 let h='<div class=row>'+controls('◀', 'start-=6;render()',start<=1)+'奖励轨道　'+start+' – '+Math.min(100,start+5)+controls('▶','start+=6;render()',start>=97)+'</div><div class=wrap><div class=strip><div></div>'
 let levels=Array.from({length:Math.min(6,101-start)},(_,i)=>start+i)
 h+=levels.map(l=>'<div class=lv>LV.'+l+'</div>').join('')
 for(let t of [0,1]){
  h+='<div class="tag '+(t?'gold':'')+'">'+(t?'精英':'普通')+'</div>'
  for(let l of levels){
   let [title,icon]=reward(l,t),done=s.Receipts.includes('c'+t+'-'+l),lock=l>s.Level||t&&!s.Elite
   h+='<button class="cell '+(t?'elite ':'')+(l%20===0?'special':'')+'" '+(done||lock?'disabled':'')+' onclick="claim('+l+','+t+')">'+art(icon)+title+'<i>'+(done?'已领取':lock?'未解锁':'领取')+'</i></button>'
  }
  h+='<div style="display:contents">'+('<div></div>'.repeat(6-levels.length))+'</div>'
 }
 let free=s.Contracts.filter(Boolean).length>=5
 return h+'</div></div><div class=panel>Twitch 2026 物资箱含武器、弹药等，取件后在仓库开启。</div><div class=panel>精英合约　'+(s.Elite?'已激活':controls(free?'免费激活':'支付 500 TC 激活',"if(confirm('确认开通精英轨道？'))request('elite')"))+'<p>任选五项　'+['达到10级','撤离10次','击杀60次','击杀2名首领','撤离4张图','完成15个日常'].map((t,i)=>(s.Contracts[i]?'◆ ':'◇ ')+t).join('　')+'</p></div>'
}
function toggle(i){picks=picks.includes(i)?picks.filter(j=>j!==i):[...picks,i];render()}
let book=[]
async function loadBook(){
 try{
  let r=await fetch(location.pathname==='/en'?'/perks/en':'/perks',{method:'POST',headers:{'X-Echo':token}})
  if(!r.ok)return
  book=await r.json()
  if(tab===1&&s)render()
 }catch{}
}
function entry(i){
 const row=data?.modifiers?.[i]
 if(!row)return book[i]
 const base=i<34&&i!==32?book[i]:null
 const [name,desc]=perks[i].split('·')
 const badge=(location.pathname==='/en'?['Unavailable','Native, unverified','Server','Partial, unverified','Client, unverified']:['未开放','原生待验证','服务端','部分待验证','客户端待验证'])[row.status]
 return {name:base?.name||name,icon:base?.icon,detail:'S2 · '+badge+' / '+(desc||perks[i])}
}
function perkInfo(i){
 const a=entry(i),title=a?.name||perks[i]
 const other=season.conf[i].map(j=>entry(j)?.name||perks[j]).join(' / ')
 const heading=location.pathname==='/en'?'Conflicts':'互斥'
 dialog(safe(title)+' · '+(costs[i]>0?'+':'')+costs[i],'<div style="grid-column:1/-1;white-space:pre-line">'+safe(a?.detail||perks[i])+'<p>'+heading+' · '+safe(other||'—')+'</p></div>')
}
function perkRow(t,i){
 const a=entry(i),pic=a?.icon?'<img style="width:40px;height:40px" alt="i" src="data:image/png;base64,'+a.icon+'">':'ⓘ'
 return '<div style="display:flex"><button style="width:60px;text-align:center" onclick="perkInfo('+i+')">'+pic+'</button>'+controls((picks.includes(i)?'◆ ':'◇ ')+safe(a?.name||t)+' · '+(costs[i]>0?'+':'')+costs[i]+'<br><small>'+safe(data?.modifiers?a.detail:t)+'</small>','toggle('+i+')',data?.modifiers?.[i]?.status===0||picks.some(j=>season.conf[i].includes(j)||season.conf[j].includes(i)))+'</div>'
}
function load33(i){picks=s.Loadouts[i].slice();render()}
function extra33(){
 if(tab===1&&s.Loadouts)return '<div class="panel">'+s.Loadouts.map((ids,i)=>{
  if(i>=s.SlotCount)return '<div class="row">0'+(i+1)+' · LV '+(i===3?50:100)+'</div>'
  const valid=ids&&ids.every(k=>k>=0&&k<costs.length&&data.modifiers?.[k]?.status!==0)
  return '<div class="row">预设 0'+(i+1)+' · '+(ids?ids.length:'—')+controls('载入草稿','load33('+i+')',!valid)+controls('保存草稿',(ids?"if(confirm('覆盖预设？'))":"")+"request('loadout',{Choice:"+i+",Picks:picks})")+'</div>'
 }).join('')+'</div>'
 if(tab!==0||s.Level<100||s.Summit==null)return ''
 const n=s.Summit,c=s.SummitClaimed,t=Math.min(n,c+5-c%5)
 const get=(name,i)=>controls(name+' +'+5*(t-c)+' TC',"request('summit',{Level:"+t+",Choice:"+i+"})")
 let h='<div class="panel"><b>巅峰 '+n+' · 已领至 '+c+'</b><p>每级 5 TC，每 5 级随机箱，10 级稀有箱，25 级自选箱，取最高档。</p>'
 if(t>c)h+=t%25?get('领取',0):market.boxes.slice(3,6).map(get).join('')
 if(n>=50)h+=controls(s.Title===20?'卸下':'称号 · 登峰者',"request('title',{Choice:"+(s.Title===20?-1:20)+"})")
 return h+(n>=100?' ◆ 赛季纪念徽章':'')+'</div>'
}
function setup(){
 const p=picks.reduce((v,i)=>v+costs[i],0)
 let cost=s.Receipts.includes('picked')?s.ResetCost:0
 return '<div class=panel>剩余 '+p+' 点　减益经验加成 '+Math.min(8,picks.reduce((a,i)=>a+Math.max(0,costs[i]),0))*5+'%　'+controls('保存 · '+cost+' TC',"if(confirm('仅在主菜单保存，保存后重启游戏。确认？'))request('perks',{Picks:picks})",p<0)+[20,24].map(i=>(s.Perks||[]).includes(i)?controls(i===20?'25,000 RUB':'Kappa',"request('stipend',{Choice:"+i+"})",s.Receipts.includes(i===20?'stipend-'+s.Week:'kappa')):'').join('')+'<p>实验功能 · 先选减益获得点数。风险加成由服务器计算，角色属性效果需进战局验证。</p><div class=cols>'+[0,1].map(k=>'<div><h3>'+(k?'增益':'减益')+'</h3>'+perks.map((t,i)=>i===43||i===46||Number(costs[i]<0)!==k?'':perkRow(t,i)).join('')+'</div>').join('')+'</div></div>'
}
function tasks(){
 return '<div class=panel>Blockade / Prapor · 20 PMC tasks</div>'+['击杀','撤离','战局经验','击杀','撤离','战局经验','击杀首领','完成战局','单局击杀至少3人并撤离','单局3000经验并撤离'].map((t,i)=>{
 const a=[...s.Daily,...s.Weekly][i]
 return (i===0?'<h3>每日</h3>':i===3?'<h3>每周</h3>':'')+'<div class=panel>'+t+'　'+a+'/'+data.goals[i]+'　<i>+'+data.bonus[i]+' XP '+(a===data.goals[i]?'已结算':'')+'</i><div class=bar style="--p:'+a/data.goals[i]*100+'%"></div></div>'
 }).join('')
}
function shop(){
 const buy=j=>{
  const ammo=market.pages.flat().includes(j),n=names[j]
  const sold=!ammo&&(j>=23&&j<=30&&s.Level<100|| (j>=2&&j<=5?s.Receipts.some(r=>r.startsWith('b')&&r.endsWith('-'+j)):s.Receipts.includes('b'+s.Week+'-'+j)))
  return controls(n+' · '+data.prices[j]+' TC',"if(confirm('确认兑换 "+n+" / "+data.prices[j]+" TC ?'))request('buy',{Choice:"+j+"})",sold||data.balance<data.prices[j])
 }
 return market.pages.map((page,i)=>'<h3>'+market.groups[i]+' · '+market.unlimited+'</h3><div class=cards>'+page.map(buy).join('')+'</div>').join('')+'<h3>'+(location.pathname==='/en'?'Ref parts · FC1 requires base':'裁判配件 · FC1 需搭配基座')+'</h3><div class=cards>'+names.slice(132).map((n,i)=>buy(132+i)).join('')+'</div><h3>官方文件 100 级解锁，取件后在官方通行证上交。常规收纳箱每季每种一次，其他商品每周每种一次 · 系统邮件领取</h3><div class=cards>'+names.map((n,j)=>j>=132||!j||!n||market.pages.flat().includes(j)?'':buy(j)).join('')+'</div>'
}
function board(){
 return data.board.sort((a,b)=>b.Rp-a.Rp).map((a,i)=>'<div class="row panel"><b>#'+(i+1)+' '+safe(a.Name)+'</b><span>'+rank(a.Rp)+'　'+a.Rp+' RP</span><span>LV.'+a.Level+'　撤离 '+a.Wins+'　首领 '+a.Boss+'</span></div>').join('')||'首局结算后上榜'
}
function rating(){
 return '<div class=panel><h2 class=crest>'+rank(s.Rp)+'　'+s.Rp+' RP</h2><p>撤离 '+s.Wins+'　击杀 '+s.Kills+'　首领 '+s.Boss+'　最高段位 '+ranks[s.Peak]+'</p>撤离 +20，普通击杀 +2，首领 +10，阵亡击杀分减半，单局最多 60 RP。阵亡按当前段位扣分。</div>'+ranks.map((t,i)=>'<div class="panel row">'+t+'　'+i*500+' RP <i>首升 ◈ '+[0,30,50,80,120,200,200][i]+'</i>阵亡 −'+[0,5,12,20,30,40,40][i]+controls(season.rank[i]+' · '+(s.Receipts.includes('rank-'+i)?'已领取':'领取'),"request('rank',{Choice:"+i+"})",s.Receipts.includes('rank-'+i)||s.Peak<i||(!i&&!data.played))+'</div>').join('')
}
function render(){
 $('wallet').textContent='◈ '+data.balance+' TarCoin'
 $('tabs').innerHTML=labels.map((t,i)=>controls(t,'tab='+i+';render()').replace('<button ','<button class="'+(i===tab?'on':'')+'" ')).join('')
 $('hero').textContent='S01　/　剩余 '+Math.max(0,60-data.day)+' 天　/　'+rank(s.Rp)+'　'+s.Rp+' RP'
 $('lvl').textContent='LV.'+s.Level
 let need=s.Level===100?(s.Summit==null?2000:5000):1000,has=s.Xp%need
 $('xp').textContent=(need===5000?'巅峰 '+s.Summit+' · ':need===2000?'巅峰 ':'')+has+' / '+need+' XP'
 $('bar').style.setProperty('--p:',has/need*100+'%')
 $('bar').style.setProperty('--p',has/need*100+'%')
 $('last').textContent=s.Last+'　'+(s.Summary||'')
 $('view').innerHTML=extra33()+[track,setup,rating,tasks,shop,board][tab]()
}
loadBook()
request()
