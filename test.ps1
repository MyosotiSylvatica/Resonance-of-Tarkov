$r=Get-Content work/Server.rsp | Where-Object {$_ -like '/r:*'}
$r+=@('/r:work/EchoServer.dll','/out:work/Test.dll','/target:exe','/nostdlib','/nologo','work/SyncWindow.cs','work/EventTests.cs','work/Test.cs','work/Mock.cs')
$r | Set-Content work/Test.rsp
dotnet work/cc/tasks/netcore/bincore/csc.dll '@work/Test.rsp'
if($LASTEXITCODE){throw 'test compile failed'}
dotnet exec --runtimeconfig D:\Client.1.3.5.1.48982\SPT_Runtime\SPT.Server.runtimeconfig.json work/Test.dll

