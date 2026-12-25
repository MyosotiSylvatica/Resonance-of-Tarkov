const fs=require('fs'),d=process.argv[2]||'D:/Client.1.3.5.1.48982/SPT_Runtime/SPT_Data/database/',items=require(d+'/templates/items.json')
const read=f=>fs.readFileSync('work/'+f,'utf8'),cat=read('Catalog.cs').split('// Route')[0],ids=JSON.parse(cat.match(/Templates=(\[.*?\]);/)[1]).slice(0,23),coins=JSON.parse(read('Rules.cs').match(/Coins=(\[.*?\]);/)[1])
const documents=["6a31807f17005505b70d5827","6a317b9692cfdcddcb02a58e","6a3181f178450ec91c0ea1aa","6a31824878450ec91c0ea1ae","6a31828557705071410ca00e","6a3182b72fd891345e047eef","6a3182dc6cd8de21cf0a3a7d","6a31830dde69ceafd805afa0"]
const pass=require(d+'/season/battlePass.json').battlePasses[0]
for(let id of documents){
 if(!pass.documents.some(x=>x.itemId===id)||items[id]._props.StackMaxSize<5)throw Error(id)
 ids.push(id)
}
const market=require('./ammo.cjs')(d,items,ids,cat)
const route=[],notes=['# S01 双轨奖励','普通每五级附赠 TC，里程碑任选一项。精英每组首尾各发一次 TC。Twitch 2026 赛季物资箱含武器、弹药等混合物资。','','等级 | 普通 | 精英','---|---|---']
function sku(name){
 let a=Object.values(items).filter(x=>x._name===name&&x._type==='Item')
 if(a.length!==1)throw Error(name)
 let id=a[0]._id
 if(!ids.includes(id))ids.push(id)
 return ids.indexOf(id)
}
function pool(prefix,s){return s.split(' ').map(x=>{let [key,label]=x.split(':');return [sku(prefix+key),label]})}
const med=pool('item_meds_','medkit_car:汽车急救包 medkit_ifak:IFAK calok:CALOK-B splint_alu:铝夹板 medkit_salewa:Salewa pills_ibuprofen:布洛芬 surgical_cms:CMS balm_vaseline:凡士林 medkit_afak:AFAK surgical_surv12:Surv12')
const stim=pool('item_meds_','medkit_afak:AFAK stim_morphine:吗啡 stim_adrenaline:肾上腺素 medkit_grizzly:灰熊 stim_propital:Propital stim_sj_06:SJ6 stim_zagustin:扎古斯汀 stim_mule:M.U.L.E. stim_etg_change:eTG stim_meldonin:米屈肼')
const food=pool('item_','food_canned_beef_small:牛肉罐头 drink_water_plastic:瓶装水 food_slickers:士力架 drink_juice_apple:苹果汁 food_canned_saury:秋刀鱼 drink_energy_hotrod:Hot Rod'.replace('Hot Rod','HotRod')+' food_alyonka:巧克力 drink_milk:牛奶 food_ration_iskra:火花口粮 drink_water_aquamari:净化水')
const rich=pool('item_','food_ration_iskra:火花口粮 drink_energy_max:Max能量饮料 food_ration_mre:MRE drink_water_aquamari:净化水 food_sausage:香肠 drink_juice_army:军用果汁 food_sugar:糖 drink_soda_tarcola:塔可乐 food_jerky:牛肉干 drink_energy_hotrod:HotRod')
const gear=pool('item_equipment_','backpack_scav:拾荒背包 headset_m32:M32 backpack_daypack14:DayPack headset_comtac_2_odgreen:ComTac2 backpack_trizip_foliage:Tri-Zip headset_sordin:Sordin backpack_betav2:Beta2 headset_walkers_razor:Razor backpack_pilgrim:朝圣者 headset_comtac_v:ComTac5 backpack_attack_2_khaki:Attack2 headset_xcel:XCEL backpack_trooper_35:Trooper35 headset_comtac_IV:ComTac4 backpack_blackjack:Blackjack')
const mods=pool('','foregrip_all_kac_vertical_grip:KAC前握把 tactical_all_surefire_xc1:XC1 scope_all_eotech_553:553全息 foregrip_all_zenit_rk_0:RK-0 tactical_all_surefire_x400_vis_laser:X400 scope_all_eotech_xps3-0:XPS3-0 foregrip_all_zenit_rk_1:RK-1 tactical_all_insight_anpeq15:PEQ-15 scope_all_eotech_exps3:EXPS3 foregrip_all_zenit_rk_2:RK-2')
const sealedCase=[sku('event_container_airdrop_01'),'已密封的武器箱']
const pools=require(d+'/../configs/inventory.json').randomLootContainers
const twitch='d390 d397 d3b4 d3bb d3cf d407 d410 d42c d56d d575 d57b d584 d5b6 d5c5 d5d7 d5df d713 d729 d751 d769'.split(' ').map((code,b)=>{
 const keys=Object.keys(pools).filter(k=>k.startsWith('6a60'+code))
 const id=keys[0],tpl=items[id],group=b<8?0:b<16?1:2
 const loot=pools[id].rewardGroups.flatMap(g=>Object.keys(g.rewardTplPool).map(t=>items[t]))
 if(keys.length!==1||!tpl._name.includes('Twitch_Drops_SE_2026_'+['common_','rar_Drop_','superrar_Drop_'][group])||loot.filter(x=>x._parent===items[ids[6]]._parent).length<2||loot.some(x=>ids.slice(2,6).includes(x._id))||loot.filter(x=>x._name.startsWith('weapon_')).length!==1)throw Error(code)
 return [sku(tpl._name),'Twitch '+['普通','稀有','史诗'][group]+'箱']
})
let gi=0
for(let b=0;b<20;b++){
 let p=Math.floor(b/4),q=(b%2?1:0)*5+p,r=b%10,c=coins[b]
 function row([id,label],kind,count=1,tc=0){return {id,label:label+(count>1&&id?' ×'+count:''),kind,count,tc}}
 let block=[row([0,(3+p*2)+' 万卢布'],2,30000+p*20000),row([22,c+' TC'],3,1,c),row(med[r],1),row(stim[(r+(b>=10?3:0))%10],1),row(food[r],5),row(rich[(r+3*p)%10],5,2+(p>=3?1:0)),row(twitch[b],7),row(mods[(r+2*p)%10],6),b%4===3?row(sealedCase,4,1,c):row(gear[gi++],5,1,c),row([22,c+' TC'],b%4===3?4:3,1,c)]
 route.push(...block)
 for(let j=0;j<10;j+=2){
 let [x,y]=block.slice(j,j+2),l=b*5+j/2+1
 notes.push(l+' | '+(x.kind===4?market.cn.slice(0,3).join(' / '):x.label)+(x.tc?' + '+c+' TC':'')+' | '+(y.kind===4?market.cn.slice(3).join(' / ')+' + ':'')+y.label)
 }
}
if(ids.filter(Boolean).some(x=>!items[x]))throw Error('tpl')
fs.writeFileSync('outputs/Rewards-0.12.0.md',notes.join('\n'))
fs.writeFileSync('work/Catalog.cs',cat.trim().replace(/Names=\[.*?\];/,"Names="+JSON.stringify(market.names)+";").replace(/Templates=\[.*?\];/,'Templates='+JSON.stringify(ids)+';')+'\n// Route\ninternal static class Route {\n internal record struct Gift(int Id,string Label,int Kind,int Count,int TC);\n internal static readonly Gift[] All=[\n'+route.map(x=>'new('+[x.id,JSON.stringify(x.label),x.kind,x.count,x.tc]+')').join(',\n')+'];\n internal static Gift At(int l,int t)=>All[(l-1)*2+t];\n}\n')

