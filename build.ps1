[CmdletBinding()]
param(
 [string]$GameRoot=$env:ROT_GAME,
 [string]$CompilerPath=$env:ROT_CSC,
 [switch]$Test,
 [switch]$Package,
 [string]$PackageDirectory='artifacts'
)
$ErrorActionPreference='Stop'
$oldRuntime=$env:ROT_RUNTIME
Push-Location $PSScriptRoot
try {
 if(!$GameRoot){throw 'Specify -GameRoot or ROT_GAME.'}
 $root=(Resolve-Path -LiteralPath $GameRoot).Path
 $runtime=Join-Path $root SPT_Runtime
 if ($Package) {
  # Keep the binary dependency floor aligned with the declared ~5.0.0 range.
  $dependencies = @(Get-ChildItem "$runtime/SPTarkov*.dll")
  $dependencies += Get-Item "$root/BepInEx/plugins/sptushonka/SPTushonka.Common.dll",
                            "$root/BepInEx/plugins/sptushonka/SPTushonka.Reflection.dll"
  foreach ($dependency in $dependencies) {
   $identity = [Reflection.AssemblyName]::GetAssemblyName($dependency.FullName)
   if ($identity.Version -ne [version]'5.0.0.0') {
    throw "Packaging requires SPT 5.0.0 references. Found $identity. Use -GameRoot with a separate 5.0.0 build tree."
   }
  }
 }
 $env:ROT_RUNTIME=$runtime
 if(!$CompilerPath){
  $sdk=dotnet --list-sdks | Where-Object {$_ -match '^10\.'} | Select-Object -Last 1
  if(!$sdk){throw 'Install .NET SDK 10 or specify -CompilerPath pointing to csc.dll.'}
  $CompilerPath=Join-Path ($sdk.Split('[')[1].TrimEnd(']')) ($sdk.Split(' ')[0]+'/Roslyn/bincore/csc.dll')
 }
 $compiler=(Resolve-Path -LiteralPath $CompilerPath).Path
 $fx=dotnet --list-runtimes | Where-Object {$_ -match '^Microsoft.NETCore.App 10\.'} | Select-Object -Last 1
 if(!$fx){throw 'Install .NET 10 Runtime.'}
 $core=Join-Path ($fx.Split('[')[1].TrimEnd(']')) ($fx.Split(' ')[1]+'/System.Private.CoreLib.dll')
 New-Item -ItemType Directory -Force artifacts | Out-Null
function BuildEcho($project,$refs,$files){
 $params=@('/nologo','/target:library',"/out:artifacts/Echo$project.dll",'/langversion:preview','/optimize+', '/deterministic+','/nostdlib')
 $params+=@($refs | ForEach-Object {'/r:"'+$_.FullName+'"'})
 if($project -eq 'Client'){
  $params+='/r:"'+$root+'\BepInEx\plugins\sptushonka\SPTushonka.Reflection.dll"'
  if($env:ROT_ANALYZER){$params+='/analyzer:"'+$env:ROT_ANALYZER+'"'}
 }
 $params+=$files
 $params | Set-Content artifacts/$project.rsp
 dotnet $compiler "@artifacts/$project.rsp"
 if($LASTEXITCODE){throw 'compile failed'}
}
$serverRefs=Get-ChildItem "$(Split-Path $core)/*.dll" | Where-Object {$_.Name -match '^(System|netstandard|mscorlib|Microsoft.CSharp)' -and $_.Name -notmatch 'Native'}
$serverRefs+=Get-Item "$runtime\SPTarkov*.dll",
    "$runtime\SemanticVersioning.dll",
    "$runtime\0Harmony.dll"
BuildEcho Server $serverRefs @(
    'src/Server/RaidEvents.cs'
    'src/Server/BlackFox.cs'
    'src/Server/Economy.cs'
    'src/Server/Coop.cs'
    'src/Server/S2.cs'
    'src/Server/Server.cs'
    'src/Server/Chain.cs'
    'src/Shared/Market.cs'
    'src/Shared/Season.cs'
    '/resource:assets/data/Chain.json,Chain.json'
    '/resource:assets/data/ChainLabels.json,ChainLabels.json'
    'src/Shared/Catalog.cs'
    'src/Server/Bazaar.cs'
    '/resource:assets/data/Bazaar.json,Bazaar.json'
    'src/Server/Rules.cs'
    'src/Server/SeasonSchedule.cs'
)
& {
 $clientRefs=Get-ChildItem "$root\dotnet\*.dll" | Where-Object {$_.Name -match '^(System|netstandard|mscorlib)' -and $_.Name -notmatch 'Native'}
 $clientRefs+=Get-Item "$root\BepInEx\core\BepInEx*.dll",
    "$root\BepInEx\plugins\sptushonka\SPTushonka.Common.dll",
    "$root\BepInEx\core\Il2CppInterop.Runtime.dll"
 $clientRefs+=Get-Item "$root\BepInEx\interop\UnityEngine.CoreModule.dll",
    "$root\BepInEx\interop\UnityEngine.IMGUIModule.dll",
    "$root\BepInEx\interop\Il2Cppmscorlib.dll",
    "$root\BepInEx\interop\Assembly-CSharp.dll",
    "$root\BepInEx\interop\UnityEngine.UI.dll",
    "$root\BepInEx\interop\Sirenix.Serialization.dll",
    "$root\BepInEx\interop\UnityEngine.TextRenderingModule.dll"
 $clientRefs+=Get-Item "$root\BepInEx\interop\UnityEngine.ImageConversionModule.dll"
 $clientRefs+=Get-Item "$root\BepInEx\interop\DissonanceVoip.dll",
    "$root\BepInEx\interop\Comfort.dll",
    "$root\BepInEx\interop\CoreServices.dll",
    "$root\BepInEx\interop\Il2CppSystem.dll"
 $clientRefs+=Get-Item "$root\BepInEx\core\0Harmony.dll",
    "$root\BepInEx\interop\UnityEngine.InputLegacyModule.dll",
    "$root\BepInEx\interop\UnityEngine.UIModule.dll"
 $clientRefs+=Get-Item "$root\BepInEx\interop\UnityEngine.AudioModule.dll"
 $assets=0..134 | Where-Object { $_ -lt 48 -or $_ -gt 56 } | ForEach-Object {"/resource:assets/icons/echo$_.png,echo$_.png"}
 $assets+=1..30 | ForEach-Object {"/resource:assets/cards/face$_.png,echo$($_ + 134).png"}
 $clientRefs+=Get-Item "$root\BepInEx\interop\PlayerEnums.dll",
    "$root\BepInEx\interop\UnityEngine.AIModule.dll"
 $clientRefs+=Get-Item "$root\BepInEx\interop\Unity.TextMeshPro.dll",
    "$root\BepInEx\interop\Diz.Binding.dll",
    "$root/BepInEx/interop/Diz.Resources.dll",
    "$root/BepInEx/interop/Diz.Jobs.dll"
 $clientRefs+=Get-Item "$root/BepInEx/interop/AnimationSystem.Types.dll",
    "$root/BepInEx/interop/UnityEngine.AnimationModule.dll"
 BuildEcho Client $clientRefs ($assets+@(
    'src/Client/RaidPerks.cs'
    'src/Client/SyncWindow.cs'
    'src/Client/NativeRank.cs'
    'src/Client/Pulse.cs'
    'src/Client/InfectedDecisionTrace.cs'
    'src/Client/InfectionRig.cs'
    'src/Client/RaidMapAudit.cs'
    'src/Client/RaidZombiePool.cs'
    'src/Client/EventHud.cs'
    'src/Client/Client.cs'
    'src/Client/Menu.cs'
    'src/Client/Modal.cs'
    'src/Client/Banner.cs'
    'src/Shared/Catalog.cs'
    'src/Shared/Market.cs'
    'src/Shared/Season.cs'
    'src/Client/Language.cs'
    '/resource:web/ru.json,rot.ru.json'
    'src/Client/PerkBook.cs'
    'src/Client/Report.cs'
    'src/Client/Dashboard.cs'
    'src/Client/Inspect.cs'
    'src/Client/UI.cs'
))
}

 if($Test){
  & ./tests/test.ps1
  & ./tests/rigtest281.ps1
  & ./tests/Pool.ps1
  & ./tests/kord-sync.ps1
  & ./tests/provision-regression.ps1
 }
 if($Package){
  $version='1.1.6'
  $clientSource = Get-Content src/Client/Client.cs -Raw
  $serverSource = Get-Content src/Server/Server.cs -Raw
  $expected = [regex]::Escape($version)
  if ($clientSource -notmatch ('BepInPlugin\(\s*"sptecho\.seasons",\s*"Resonance of Tarkov",\s*"' + $expected + '"') -or
      $serverSource -notmatch ('SemanticVersioning\.Version\s+Version\s*\{[^}]+\}\s*=\s*new\("' + $expected + '"')) {
      throw "Plugin metadata must match release $version"
  }
  # Check the compiled assemblies independently of whitespace in source attributes.
  foreach ($project in 'Client','Server') {
    $assembly = (Resolve-Path "artifacts/Echo$project.dll").Path
    $actual = [Reflection.AssemblyName]::GetAssemblyName($assembly).Version.ToString(3)
    if ($actual -ne $version) { throw "$project assembly version $actual does not match $version" }
  }
  $zip=Join-Path (Resolve-Path $PackageDirectory).Path "Resonance-of-Tarkov-$version.zip"
  Add-Type -AssemblyName System.IO.Compression.FileSystem
  $archive=[IO.Compression.ZipFile]::Open("$zip.tmp",'Create')
  try{
   foreach($folder in 'BepInEx/plugins/SPTEcho.Seasons','SPT_Runtime/user/mods/SPTEcho.Seasons'){
    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,(Resolve-Path LICENSE).Path,"$folder/LICENSE")|Out-Null
   }
   foreach($file in 'artifacts/EchoClient.dll','web/Pass.en.html','web/Pass.ru.html','web/Pass.html','artifacts/EchoServer.dll'){
    $prefix=if($file -like '*Server.dll'){'SPT_Runtime/user/mods/'}else{'BepInEx/plugins/'}
    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,(Resolve-Path $file).Path,$prefix+'SPTEcho.Seasons/'+(Split-Path $file -Leaf))|Out-Null
   }
  }finally{$archive.Dispose()}
  Move-Item -LiteralPath "$zip.tmp" -Destination $zip -Force
  $hash=(Get-FileHash -Algorithm SHA256 -LiteralPath $zip).Hash.ToLowerInvariant()
  "$hash  $(Split-Path $zip -Leaf)" | Set-Content -LiteralPath "$zip.sha256" -Encoding ascii
 }
}finally{
 $env:ROT_RUNTIME=$oldRuntime
 Pop-Location
}
