const fs=require('fs'),d=process.argv[2]||'D:/Client.1.3.5.1.48982/SPT_Runtime/SPT_Data/database/',db=k=>require(d+'/'+k+'.json'),json=JSON.stringify
const ranks=db('templates/leagueRanks').slice(0,7).map(r=>r.rewards.map(x=>x.reward).filter(x=>x.type==='Item').map(x=>x.items[0]._tpl))
const raw=db('season/perks').personal,order=[0,1,4,5,16,19,17,18,30,2,25,10,28]
for(let i=0;i<34;i++)if(!order.includes(i))order.push(i)
const p=order.map(i=>raw[i]),ids=p.map(x=>x.id),cost=p.map(x=>x.points),conf=p.map(x=>x.mutuallyExclusiveSeasonalPerkIds.map(k=>ids.indexOf(k)))
if(new Set(ids).size!==34||conf.flat().includes(-1))throw Error('perk schema')
const zh='出血 +25%|骨折 +25% / 摔伤 +20%|水分消耗 +20%|能量消耗 +20%|出血 −25%|骨折 −25% / 摔伤 −20%|水分消耗 −20%|能量消耗 −20%|冲刺 +5%|医疗包消耗 +25%|耐力 −10 / 恢复 −20%|耐力消耗 −20%|耐力 +10 / 能耗 −20%|技能成长减速与等级上限|冻结魅力 / 商人涨价|新伤口持续到战局结束|随机物品过敏|限制跳蚤市场交易|降低植被阻力与噪音|果汁镇痛|每周保护费邮件|栓动步枪专精|饮食消耗减半|减速 / 医疗商折扣|Kappa 邮件|技能经验 +30%|幸运|厄运|钥匙耐久保护|鱼罐头回血|力量与耐力预设|固定技能等级|额外起始点数|安全箱物品限制'.split('|')
const en='Bleed +25%|Fracture +25% / fall +20%|Thirst +20%|Hunger +20%|Bleed −25%|Fracture −25% / fall −20%|Thirst −20%|Hunger −20%|Sprint +5%|Med use +25%|Stamina −10 / regen −20%|Stamina drain −20%|Stamina +10 / hunger −20%|Slower skills and level cap|No charisma XP / price hike|Fresh wounds persist|Random allergies|Restrict flea trading|Reduced bush noise and drag|Juice pain relief|Weekly protection mail|Bolt-action training|Half food and drink use|Slower / Therapist discount|Kappa mail|Skill XP +30%|Lucky|Unlucky|Key durability protection|Canned fish healing|Strength and endurance preset|Fixed skill levels|Extra starting points|Secure container limits'.split('|')
if(zh.length!==34||en.length!==34)throw Error('labels')
const zhRank=["新兵浮雕","海报 · 幸存者浮雕","老兵浮雕 + 靶纸","战士浮雕 + 红墙","战斗刀 · 重生浮雕","升格浮雕 + 狗牌","升格浮雕 VII + 上衣及短裤"],enRank=["Recruit relief","Poster + Survivor","Veteran relief + Target","Warrior relief + Wall","Knife + Rebirth","Ascension relief + Dog tag","Ascension relief VII + Outfit + shorts"];
fs.writeFileSync('work/Season.cs',`namespace Echo;
public static class Season {
 public static readonly string[] Ids=${json(ids)};
 public static readonly int[] Costs=${json(cost)};
 public static readonly int[][] Exclusions=${json(conf)};
 public static bool Conflict(int i,int j)=>System.Array.IndexOf(Exclusions[i],j)>=0||System.Array.IndexOf(Exclusions[j],i)>=0;
 public static readonly string[] Zh=${json(zh)},En=${json(en)};
 public static readonly string[][] Gifts=${json(ranks)};
 public static readonly string[] RankZh=${json(zhRank)},RankEn=${json(enRank)};
}`)
const chain=Object.values(db('templates/questChains').elements).find(x=>x.includes('6a4f5c207368e70cae00e6ec'))
const quests={},labels={},maps=['','bigmap','Woods','Interchange','Shoreline','RezervBase','TarkovStreets','Lighthouse','factory4_day','']
const cn=['','海关','森林','立交桥','海岸线','储备站','塔科夫街区','灯塔','工厂（白天）','']
const us=['','Customs','Woods','Interchange','Shoreline','Reserve','Streets','Lighthouse','Factory (day)','']
for(let [n,k] of chain.entries()){
 let id=i=>'72ea00000000000000'+String(n*100+i).padStart(6,'0'),j=n>>1,exit=n%2===1,num=exit?1+Math.floor(j/5):3+j,zone=maps[j]
 let props={index:0,dynamicLocale:false,visibilityConditions:[],globalQuestCounterId:'',parentId:''}
 let tests=[exit?{id:id(3),conditionType:'ExitStatus',status:['Survived'],dynamicLocale:false}:{id:id(3),conditionType:'Kills',target:'Savage',value:1,compareMethod:'>=',dynamicLocale:false,weapon:[],weaponModsInclusive:[],weaponModsExclusive:[],enemyEquipmentInclusive:[],enemyEquipmentExclusive:[],weaponCaliber:[],savageRole:[],bodyPart:[],enemyHealthEffects:[],enemyHealthBuffs:[],resetOnSessionEnd:false}]
 if(zone)tests.push({id:id(4),conditionType:'Location',target:[zone],dynamicLocale:false})
 let type=exit?'Completion':'Elimination',finish={...props,id:id(1),value:num,type,oneSessionOnly:false,isResetOnConditionFailed:false,isNecessary:false,doNotResetIfCounterCompleted:false,counter:{id:id(2),conditions:tests},completeInSeconds:0,conditionType:'CounterCreator',props,isFinisher:false}
 let start=n?[{...props,id:id(5),target:chain[n-1],status:[4],availableAfter:0,dispersion:0,conditionType:'Quest',props,isFinisher:false}]:[]
 let reward={value:1000+n*250,id:id(6),type:'Experience',unknown:false,gameMode:['regular','pve'],availableInGameEditions:[],illustrationConfig:{image:'',bigImage:'',isBigImage:false},isHidden:false,isImportant:false}
 let q={_id:k,canShowNotificationsInGame:true,conditions:{AvailableForStart:start,AvailableForFinish:[finish],Fail:[],AutoStart:[]},traderId:'54cb50c76803fa8b248b4571',location:'any',image:'/files/quest/icon/default.jpg',type,isStoryQuest:false,isKey:false,restartable:false,instantComplete:false,secretQuest:false,acceptanceAndFinishingSource:'eft',rewards:{Started:[],Success:[reward],Fail:[]},status:0,side:'Pmc',progressSource:'eft',rankingModes:[],gameModes:['regular','pve'],arenaLocations:[],icon:'',inBufferZoneOnly:false,localization:{},notDisplayedQuest:false,notes:{Started:null,Success:null,Fail:null},rewardsInfo:[],tierAccessory:0}
 let line=[(cn[j]||'任意地点')+' · '+(exit?'成功撤离 '+num+' 次':'击杀 '+num+' 名 Scav'),(us[j]||'Any map')+' / '+(exit?'Survive and extract '+num+' time(s)':'Eliminate '+num+' Scavs')]
 labels[id(1)]=line
 for(let field of ['name','description','failMessageText','note','startedMessageText','successMessageText','acceptPlayerMessage','declinePlayerMessage','completePlayerMessage','changeQuestMessageText']){
  q[field]=k+' '+field
  if(field!=='name')labels[q[field]]=field==='successMessageText'?['任务完成，报酬已结算。','Objective complete. Payment issued.']:line
 }
 quests[k]=q
}
fs.writeFileSync('work/Chain.json',json(quests))
fs.writeFileSync('work/ChainLabels.json',json(labels))
fs.writeFileSync('work/webSeason.json',json({cost,conf,zh,en,zhRank,enRank}))
console.log(zh.map((x,i)=>order[i]+x).slice(13).join(' '),chain.length)

