$ErrorActionPreference='Stop'
$refs=Get-Content work/Server.rsp | Where-Object {$_ -like '/r:*'}
$refs+='/r:"C:\Program Files\dotnet\shared\Microsoft.WindowsDesktop.App\10.0.12\System.Drawing.Common.dll"'
$refs+='/r:"C:\Program Files\dotnet\shared\Microsoft.WindowsDesktop.App\10.0.12\System.Private.Windows.Core.dll"'
$refs+='/r:"C:\Program Files\dotnet\shared\Microsoft.WindowsDesktop.App\10.0.12\System.Private.Windows.GdiPlus.dll"'
$refs+=@('/target:exe','/out:work/Preview.dll','/nostdlib','/nologo','work/Preview04.cs','work/Season.cs','work/Market.cs','work/Language.cs','work/PerkBook.cs','work/Report.cs','work/Dashboard.cs','work/Catalog.cs')
$refs | Set-Content work/preview.rsp
dotnet work/cc/tasks/netcore/bincore/csc.dll '@work/preview.rsp'
if($LASTEXITCODE){throw 'art'}
'{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.WindowsDesktop.App","version":"10.0.0"}}}' | Set-Content work/Preview.runtimeconfig.json
Push-Location work
dotnet Preview.dll
Pop-Location

