$ErrorActionPreference='Stop'
$source=Get-Content "$PSScriptRoot/../src/Client/NativeRank.cs" -Raw -Encoding utf8
$logic=$source.Substring($source.IndexOf(' static readonly Dictionary<string, string> traders ='),$source.IndexOf(' public static bool SeasonVisible')-$source.IndexOf(' static readonly Dictionary<string, string> traders ='))
$template = Get-Content "$PSScriptRoot/fixtures/Kord.cs" -Raw -Encoding utf8
$stub = $template.Replace('// INSERT_PRODUCTION_METHODS', $logic)
Add-Type -TypeDefinition $stub
[KordTest]::Run()
'KORD sync simulation passed'
