$ErrorActionPreference='Stop'
$refs=Get-Content work/Server.rsp | Where-Object {$_ -like '/r:*'}
$refs+='/r:"C:\Program Files\dotnet\shared\Microsoft.WindowsDesktop.App\10.0.12\System.Drawing.Common.dll"'
$refs+=@('/target:exe','/out:work/Art.dll','/nostdlib','/nologo','work/Art.cs')
$refs | Set-Content work/art.rsp
dotnet work/cc/tasks/netcore/bincore/csc.dll '@work/art.rsp'
if($LASTEXITCODE){throw 'art'}
'{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.WindowsDesktop.App","version":"10.0.0"}}}' | Set-Content work/Art.runtimeconfig.json
Push-Location work
dotnet Art.dll
Pop-Location
