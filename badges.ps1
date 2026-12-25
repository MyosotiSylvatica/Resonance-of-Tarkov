$ErrorActionPreference='Stop'
$refs=Get-Content work/Server.rsp | Where-Object {$_ -like '/r:*'}
$refs+='/r:"C:\Program Files\dotnet\shared\Microsoft.WindowsDesktop.App\10.0.12\System.Drawing.Common.dll"'
$refs+=Get-ChildItem "C:\Program Files\dotnet\shared\Microsoft.WindowsDesktop.App\10.0.12\System.Private.Windows*.dll"|ForEach-Object {'/r:"'+$_.FullName+'"'}
$refs+=@('/target:exe','/out:work/Badges.dll','/nostdlib','/nologo','work/Badges.cs')
$refs | Set-Content work/badges.rsp
dotnet work/cc/tasks/netcore/bincore/csc.dll '@work/badges.rsp'
if($LASTEXITCODE){throw 'art'}
'{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.WindowsDesktop.App","version":"10.0.0"}}}' | Set-Content work/Badges.runtimeconfig.json
Push-Location work
dotnet Badges.dll
Pop-Location


