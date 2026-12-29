$ErrorActionPreference='Stop'
$s=Get-Content src/Client/InfectionRig.cs -Raw
if($s -match 'mesh\.bones\s*=|mesh\.rootBone\s*=|PendingBody|PatchPostfix'){throw 'renderer override'}
$methods=$s.Substring($s.IndexOf(' static bool InfectedMesh')).TrimEnd()
$methods=$methods.Substring(0,$methods.LastIndexOf('}'))
$template = Get-Content "$PSScriptRoot/fixtures/Rig.cs" -Raw -Encoding utf8
$body = $template.Replace('// INSERT_PRODUCTION_METHODS', $methods)
$body|Set-Content artifacts/rigtest281.cs -Encoding UTF8
$r=Get-Content artifacts/Server.rsp|Where-Object {$_ -like '/r:*'}
$r+=@('/out:artifacts/rigtest281.dll','/target:exe','/nostdlib','/nologo','artifacts/rigtest281.cs')
$r|Set-Content artifacts/rigtest281.rsp
dotnet $compiler '@artifacts/rigtest281.rsp'
if($LASTEXITCODE){throw 'compile'}
dotnet exec --runtimeconfig "$runtime/SPT.Server.runtimeconfig.json" artifacts/rigtest281.dll

if($LASTEXITCODE){throw "test run failed"}
