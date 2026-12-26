$r=Get-Content artifacts/Server.rsp | Where-Object {$_ -like '/r:*'}
$r+=@('/r:artifacts/EchoServer.dll','/out:artifacts/Test.dll','/target:exe','/nostdlib','/nologo','src/Client/SyncWindow.cs','tests/EventTests.cs','src/Client/Language.cs','src/Client/PerkBook.cs','/resource:web/ru.json,rot.ru.json','tests/Test.cs','tests/Mock.cs')
$r | Set-Content artifacts/Test.rsp
dotnet $compiler '@artifacts/Test.rsp'
if($LASTEXITCODE){throw 'test compile failed'}
dotnet exec --runtimeconfig "$runtime/SPT.Server.runtimeconfig.json" artifacts/Test.dll


if($LASTEXITCODE){throw "test run failed"}

