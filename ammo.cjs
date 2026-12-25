const fs=require('fs')
module.exports=function(d,items,ids,cat){
 const config=require(d+'/../configs/inventory.json'),en=require(d+'/locales/global/en.json')
 const extras=[
 ['006a56','5.56 M856A1',1,23],['03e715','5.56 M995',1,39],['03e739','5.56 M995',1,75],
 ['7cd243','5.45 BS',2,32],['399d56','5.45 7N40',2,38],['0226aa','7.62×39 PP',5,25],
 ['01791b','7.62×39 MAI AP',5,85],['006a25','7.62×51 M80',5,29],['093247','7.62×51 M62',5,49],
 ['07857c','9×19 AP 6.3',1,13],['09a151','9×19 PBP',1,22],['5a04ef','.45 ACP AP',1,19],
 ['006a0a','4.6 FMJ SX',1,14],['4fb685','4.6 AP SX',1,29],['01791e','5.7 SS190',1,19],['000a20','12/70 AP-20',1,18]]
 const names=JSON.parse(cat.match(/Names=(\[.*?\]);/)[1]).slice(0,31)
 const rows=[[6,'5.56 M855A1',1,17],[7,'7.62×39 BP',5,42],[8,'7.62×51 M61',5,75],[9,'.300 CBJ',1,17],[10,'9×39 SP-6',5,34],[11,'12.7 PS12B',10,84],[12,'7.62R 7BT1',5,50],[13,'5.56 M855A1',1,33]]
 for(let [suffix,...r] of extras){
 let a=Object.keys(items).filter(k=>k.endsWith(suffix)&&items[k]._parent===items[ids[6]]._parent)
 if(a.length!==1)throw Error(suffix)
 rows.push([ids.length,...r]);ids.push(a[0])
 }
 const pages=[[31,6,13,32,33,34,35,9],[36,7,37,38,39,8,12,10],[40,41,42,43,44,45,46,11]]
 const ammo=rows.map(([j,label,count,price])=>{
 let slot=items[ids[j]]._props.StackSlots[0],tpl=slot._props.filters[0].Filter[0],size=slot._max_count,max=items[tpl]._props.StackMaxSize
 if(!max||!size||!pages.flat().includes(j))throw Error(j)
 names[j]=label+' · '+size+'×'+count
 return {j,label,count,price,tpl,size,max}
 })
 const cases=['665732f4464c4b4ba4670fa9','64897ffc3656831810043165','66573310a1657263d816a139','66582972ac60f009f270d2aa','64897ffc3656831810043165','665829a6efd94e2d665b14a8']
 if(cases.some((k,j)=>!items[k]||j%3!==1&&!config.randomLootContainers[k]))throw Error('case')
 const boxes=cases.map(k=>ids.includes(k)?ids.indexOf(k):ids.push(k)-1)
 const titles=['新兵 I','幸存者 II','老兵 III','冷酷战士 IV','重生 V','升格 VI','引领者 VII']
 const english=['Rookie I','Survivor II','Hardened III','Relentless IV','Reborn V','Initiate VI','Conductor VII']
 const cn=['稀有物资箱','密封武器箱','稀有贵重物品箱','特等物资箱','密封武器箱','特等贵重物品箱'],us=['Rare supplies','Sealed weapon case','Rare valuables','Epic supplies','Sealed weapon case','Epic valuables']
 const j=JSON.stringify
 fs.writeFileSync('work/Market.cs',`namespace Echo;
public static class Market {
 public record struct Pack(int Count,int Price,string Round,int Size,int Max);
 public static readonly int[][] Pages=${j(pages)};
 public static readonly int[] Boxes=${j(boxes)};
 public static readonly string[] Zh=${j(cn)},En=${j(us)},Titles=${j(titles)},English=${j(english)};
 public static bool Ammo(int id)=>id is >=6 and <=13 or >=31 and <=46;
 public static Pack Get(int id)=>id switch{
 ${ammo.map(a=>a.j+'=>new('+[a.count,a.price,j(a.tpl),a.size,a.max]+'),').join('\n ')}
 _=>throw new System.ArgumentOutOfRangeException(nameof(id))};
}`)
 fs.writeFileSync('work/market.json',j({names,pages,cn,us,titles,english}))
 fs.writeFileSync('outputs/Ammo-0.12.0.md',['# Tarcoin 弹药商店','弹药不限购。每笔订单按表中盒数发放。','','弹药 | 每盒发数 | 盒数 | 总发数 | TC','---|---:|---:|---:|---:',...pages.flat().map(k=>{let a=ammo.find(x=>x.j===k);return [en[ids[k]+' Name'],a.size,a.count,a.size*a.count,a.price].join(' | ')})].join('\n'))
 return {names,cn}
}
