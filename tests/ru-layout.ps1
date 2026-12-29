param([string]$GameRoot=$env:ROT_GAME,[switch]$Original)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$bmp=[Drawing.Bitmap]::new(4,4)
$g=[Drawing.Graphics]::FromImage($bmp)
$g.PageUnit='Pixel'
$fonts=@{}
$ru=Get-Content web/ru.json -Raw|ConvertFrom-Json -AsHashtable
$db=Get-Content "$GameRoot/SPT_Runtime/SPT_Data/database/locales/global/ru.json" -Raw|ConvertFrom-Json -AsHashtable
$ids=[regex]::Matches((Get-Content src/Shared/Season.cs -Raw),'[a-f0-9]{24}')|Select-Object -First 34
$script:count=0
function Test-Box($label,[int]$width,[int]$height,[int]$size,[string]$value){
 $script:count++
 for($i=$size;$i -ge 11;$i--){
  if(!$fonts[$i]){$fonts[$i]=[Drawing.Font]::new('Arial',$i,[Drawing.GraphicsUnit]::Pixel)}
  $f=$fonts[$i]
  $m=$g.MeasureString($value,$f,($width-6))
  $longest=($value -split '\s+'|ForEach-Object {$g.MeasureString($_,$f).Width}|Measure-Object -Maximum).Maximum
  if($m.Height -le $height-4 -and $longest -le $width-2){return}
  if($Original){break}
 }
 "$label / $value"
}
foreach($key in 'Pass','Store','Rank','Tasks','Perks','Campaign','Dossier','Orders','Special Ops'){
 Test-Box Nav 108 34 17 $ru[$key]
}
foreach($id in $ids){
 Test-Box Name 269 33 16 $db[$id.Value+' name']
 Test-Box Detail 384 $(if($Original){72}else{102}) 15 ("S1 · Перезайдите / "+$db[$id.Value+' description'])
}
Test-Box Conflict 384 58 14 ('Несовместимо с '+(($ids[21,30,13,25]|ForEach-Object {$db[$_.Value+' name']}) -join ' / '))
Test-Box Report 630 30 16 'Пропал без вести     ·     Убийств 120     /     Боссов 10     /     Заражённых 110'
Test-Box Shop 336 88 16 $ru['Collect by mail within 7 days. Each item is limited to one per day, including rerolls.']
Test-Box Shop 336 56 22 'Запертый ящик со снаряжением (Боевой пропуск, сезон 0)'
foreach($key in 'Confirm free selection','Server update required','Insufficient funds   /   30 TC','Switch role','Equip free','Confirm 30 TC'){ Test-Box Role 391 30 16 $ru[$key] }
foreach($key in 'Claim all','Claim reward','Confirm','Redeem','Details','Refresh','Redeemed','Low balance','Sold','Preview'){Test-Box Button 160 36 16 $ru[$key]}
$names=[regex]::Match((Get-Content src/Client/Dashboard.cs -Raw),'string\[\] en\s*=\s*(\[[\s\S]*?\]);').Groups[1].Value|ConvertFrom-Json
foreach($key in $names){
 Test-Box Title 98 30 15 $ru[$key]
 Test-Box ReportTitle 578 49 34 ("Итоги рейда   /   "+$ru[$key])
}
foreach($key in 'Raid pay','Risk pay','Map bounty','Infected bounty','Co-op event','Promotion','Max level'){Test-Box Pay 258 30 16 $ru[$key]}
Test-Box All 162 46 17 'Забрать всё  ×200'
foreach($key in 'Rookie I','Survivor II','Hardened III','Relentless IV','Reborn V','Initiate VI','Conductor VII'){Test-Box Rank 206 36 21 $ru[$key]}
foreach($f in $fonts.Values){$f.Dispose()}
$g.Dispose()
$bmp.Dispose()
Write-Host "Measured $script:count boxes"
