(Get-Content src/Client/RaidZombiePool.cs -Raw).Replace('Il2CppSystem.Threading.Tasks','System.Threading.Tasks')|Set-Content artifacts/Pool.cs
$r=Get-Content artifacts/Server.rsp|Where-Object {$_ -like '/r:*'}
$r+=@('/out:artifacts/Pool.dll','/target:exe','/nostdlib','/nologo','artifacts/Pool.cs','tests/PoolStubs.cs')
$r|Set-Content artifacts/Pool.rsp
dotnet $compiler '@artifacts/Pool.rsp'
if($LASTEXITCODE){throw 'pool compile'}
dotnet exec --runtimeconfig "$runtime/SPT.Server.runtimeconfig.json" artifacts/Pool.dll
if($LASTEXITCODE){throw 'pool simulation'}
