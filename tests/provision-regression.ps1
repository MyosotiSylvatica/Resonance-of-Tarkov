$ErrorActionPreference='Stop'
$s=Get-Content "$PSScriptRoot/../src/Client/RaidPerks.cs" -Raw
$hooks=[regex]::Matches($s,'Patch\(typeof\(ActiveHealthController\),\s*"([^"]+)",\s*nameof\(Provision\),\s*true\);')
if($hooks.Count -ne 1 -or $hooks[0].Groups[1].Value -ne 'ApplyPerkItemUseEffects'){throw 'unexpected provision hooks'}
$body=$s.Substring($s.IndexOf(' static void Provision('),$s.IndexOf(' public static void Install(')-$s.IndexOf(' static void Provision('))
$template = Get-Content "$PSScriptRoot/fixtures/Provision.cs" -Raw -Encoding utf8
$stub = $template.Replace('// INSERT_PRODUCTION_METHODS', $body)
$stub = $stub.Replace('PROVISION_CALLBACK', $hooks[0].Groups[1].Value)
Add-Type -TypeDefinition $stub
[ProvisionRegression]::Run()
'Provision simulated callback regression passed'
