# Use the same SPT assemblies as the production server.
$testArguments = Get-Content artifacts/Server.rsp | Where-Object { $_ -like '/r:*' }
$testArguments += @(
    '/r:artifacts/EchoServer.dll'
    '/out:artifacts/Test.dll'
    '/target:exe'
    '/nostdlib'
    '/nologo'
    'src/Client/SyncWindow.cs'
    'tests/EventTests.cs'
    'tests/BlackFoxTests.cs'
    'tests/DecapTests.cs'
    'src/Client/Language.cs'
    'src/Client/PerkBook.cs'
    '/resource:web/ru.json,rot.ru.json'
    'tests/Test.cs'
    'tests/Mock.cs'
)
$testArguments | Set-Content artifacts/Test.rsp
dotnet $compiler '@artifacts/Test.rsp'
if ($LASTEXITCODE) {
    throw 'Test compilation failed'
}

dotnet exec --runtimeconfig "$runtime/SPT.Server.runtimeconfig.json" artifacts/Test.dll
if ($LASTEXITCODE) {
    throw 'Test run failed'
}
