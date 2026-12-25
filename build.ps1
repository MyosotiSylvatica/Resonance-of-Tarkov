$root='D:\Client.1.3.5.1.48982'
$runtime="$root\SPT_Runtime"
$compiler='work/cc/tasks/netcore/bincore/csc.dll'
function BuildEcho($project,$refs,$files){
 $params=@('/nologo','/target:library',"/out:work/Echo$project.dll",'/langversion:preview','/optimize+','/nostdlib')
 $params+=@($refs | ForEach-Object {'/r:"'+$_.FullName+'"'})
 $params+=$files
 $params | Set-Content work/$project.rsp
 dotnet $compiler "@work/$project.rsp"
 if($LASTEXITCODE){throw 'compile failed'}
}
$serverRefs=Get-ChildItem 'C:\Program Files\dotnet\shared\Microsoft.NETCore.App\10.0.12\*.dll' | Where-Object {$_.Name -match '^(System|netstandard|mscorlib|Microsoft.CSharp)' -and $_.Name -notmatch 'Native'}
$serverRefs+=Get-Item "$runtime\SPTarkov*.dll","$runtime\SemanticVersioning.dll","$runtime\0Harmony.dll"
BuildEcho Server $serverRefs @('work/RaidEvents.cs','work/Economy.cs','work/Coop.cs','work/S2.cs','work/Server.cs','work/Chain.cs','work/Market.cs','work/Season.cs','/resource:work/Chain.json,Chain.json','/resource:work/ChainLabels.json,ChainLabels.json','work/Catalog.cs','work/Rules.cs')
if(Test-Path work/Client.cs){
 $clientRefs=Get-ChildItem "$root\dotnet\*.dll" | Where-Object {$_.Name -match '^(System|netstandard|mscorlib)' -and $_.Name -notmatch 'Native'}
 $clientRefs+=Get-Item "$root\BepInEx\core\BepInEx*.dll","$root\BepInEx\plugins\sptushonka\SPTushonka.Common.dll","$root\BepInEx\core\Il2CppInterop.Runtime.dll"
 $clientRefs+=Get-Item "$root\BepInEx\interop\UnityEngine.CoreModule.dll","$root\BepInEx\interop\UnityEngine.IMGUIModule.dll","$root\BepInEx\interop\Il2Cppmscorlib.dll","$root\BepInEx\interop\Assembly-CSharp.dll","$root\BepInEx\interop\UnityEngine.UI.dll","$root\BepInEx\interop\Sirenix.Serialization.dll","$root\BepInEx\interop\UnityEngine.TextRenderingModule.dll"
 $clientRefs+=Get-Item "$root\BepInEx\interop\UnityEngine.ImageConversionModule.dll"
 $clientRefs+=Get-Item "$root\BepInEx\interop\Comfort.dll","$root\BepInEx\interop\CoreServices.dll","$root\BepInEx\interop\Il2CppSystem.dll"
 $clientRefs+=Get-Item "$root\BepInEx\core\0Harmony.dll","$root\BepInEx\interop\UnityEngine.InputLegacyModule.dll","$root\BepInEx\interop\UnityEngine.UIModule.dll"
 $assets=0..35 | ForEach-Object {"/resource:work/echo$_.png,echo$_.png"}
 $clientRefs+=Get-Item "$root\BepInEx\interop\PlayerEnums.dll","$root\BepInEx\interop\UnityEngine.AIModule.dll"
 $clientRefs+=Get-Item "$root\BepInEx\interop\Unity.TextMeshPro.dll","$root\BepInEx\interop\Diz.Binding.dll"
 BuildEcho Client $clientRefs ($assets+@('work/RaidPerks.cs','work/SyncWindow.cs','work/NativeRank.cs','work/Pulse.cs','work/InfectionRig.cs','work/EventHud.cs','work/Client.cs','work/Menu.cs','work/Modal.cs','work/Banner.cs','work/Catalog.cs','work/Market.cs','work/Season.cs','work/Language.cs','work/PerkBook.cs','work/Report.cs','work/Dashboard.cs','work/Inspect.cs','work/UI.cs'))
}






