#requires -Version 7.2
<#
.SYNOPSIS
    Rebuilds Resonance from an isolated source tree and checks a proposed Forge ZIP.
.DESCRIPTION
    Normal mode requires a clean checkout with the release tag at HEAD. Candidate
    mode tests the working files before tagging. Neither mode creates a tag or uploads.
#>
[CmdletBinding()]
param(
    [switch]$Candidate,
    [string]$Repository = (Join-Path $PSScriptRoot '..'),
    [string]$PackageDirectory = 'artifacts',
    [string]$GameRoot = $env:ROT_GAME,
    [string]$CompilerPath = $env:ROT_CSC,
    [string]$CSharpierPath = $env:ROT_CSHARPIER,
    [string]$PrettierPath = $env:ROT_PRETTIER,
    [string]$Tag,
    [ValidatePattern('^[0-9a-fA-F]{64}$')]
    [string]$ExpectedSha256
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Invoke-Checked([string]$Command, [string[]]$Arguments) {
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Command $($Arguments[0]) exited with code $LASTEXITCODE."
    }
}

function Get-SourceVersion([string]$Source) {
    $build = Get-Content -LiteralPath "$Source/build.ps1" -Raw
    $declarations = [regex]::Matches($build, '(?m)^\s*\$version\s*=\s*[''"](\d+\.\d+\.\d+)[''"]\s*$')
    if ($declarations.Count -ne 1) { throw 'Expected one release version in build.ps1.' }
    $version = $declarations[0].Groups[1].Value
    $expected = [regex]::Escape($version)
    $client = Get-Content -LiteralPath "$Source/src/Client/Client.cs" -Raw
    $server = Get-Content -LiteralPath "$Source/src/Server/Server.cs" -Raw
    if ($client -cnotmatch ('BepInPlugin\(\s*"sptecho\.seasons",\s*"Resonance of Tarkov",\s*"' + $expected + '"') -or
        $server -cnotmatch 'ModGuid\s*\{[^}]+\}\s*=\s*"sptecho\.seasons"' -or
        $server -cnotmatch ('SemanticVersioning\.Version\s+Version\s*\{[^}]+\}\s*=\s*new\(\s*"' + $expected + '"')) {
        throw "Client/server plugin metadata differs from Resonance $version."
    }
    return $version
}

function Test-ReleaseZip([string]$Source, [string]$Path, [string]$Version) {
    $client = 'BepInEx/plugins/SPTEcho.Seasons'
    $server = 'SPT_Runtime/user/mods/SPTEcho.Seasons'
    $files = @{
        "$client/EchoClient.dll" = 'artifacts/EchoClient.dll'
        "$server/EchoServer.dll" = 'artifacts/EchoServer.dll'
        "$client/LICENSE" = 'LICENSE'
        "$server/LICENSE" = 'LICENSE'
        "$client/Pass.html" = 'web/Pass.html'
        "$client/Pass.en.html" = 'web/Pass.en.html'
        "$client/Pass.ru.html" = 'web/Pass.ru.html'
    }
    $license = Get-Content -LiteralPath "$Source/LICENSE" -Raw
    if ($license -notmatch 'MIT License' -or $license -notmatch 'Copyright \(c\) \d{4} Echo') {
        throw 'Expected the MIT license with the original Echo copyright.'
    }
    $zip = [IO.Compression.ZipFile]::OpenRead($Path)
    try {
        foreach ($entry in $zip.Entries) {
            $name = $entry.FullName
            if ($files.Keys -cnotcontains $name) { throw "Unexpected or duplicate ZIP entry $name" }
            $local = Join-Path $Source $files[$name]
            $files.Remove($name)
            if ($entry.Length -ne (Get-Item -LiteralPath $local).Length) { throw "Size mismatch for $name" }
            $stream = $entry.Open()
            try {
                $digest = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash
            } finally {
                $stream.Dispose()
            }
            if ($digest -ne (Get-FileHash -LiteralPath $local -Algorithm SHA256).Hash) {
                throw "SHA-256 mismatch for $name. Rebuild from the same checkout and compiler."
            }
            if ($name.EndsWith('.dll')) {
                $assembly = [Reflection.AssemblyName]::GetAssemblyName($local)
                $fileVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo($local).FileVersion
                if ($assembly.Name -cne [IO.Path]::GetFileNameWithoutExtension($name) -or
                    $assembly.Version.ToString() -ne "$Version.0" -or $fileVersion -ne "$Version.0") {
                    throw "Assembly name or version mismatch for $name"
                }
            }
            Write-Host "$name  $digest"
        }
        if ($files.Count) { throw "Missing ZIP entries $($files.Keys -join ', ')" }
    } finally {
        $zip.Dispose()
    }
}

$root = (Resolve-Path -LiteralPath $Repository).Path
if (!$CSharpierPath) { $CSharpierPath = "$root/../fmt/tools/net10.0/any/CSharpier.dll" }
if (!$PrettierPath) { $PrettierPath = "$root/../package/bin/prettier.cjs" }
$CSharpierPath = (Resolve-Path -LiteralPath $CSharpierPath).Path
$PrettierPath = (Resolve-Path -LiteralPath $PrettierPath).Path
if (!$GameRoot) { throw 'Specify -GameRoot or set ROT_GAME to the local SPT installation.' }
$GameRoot = (Resolve-Path -LiteralPath $GameRoot).Path
if ($CompilerPath) { $CompilerPath = (Resolve-Path -LiteralPath $CompilerPath).Path }

Push-Location $root
try {
    $head = Invoke-Checked git @('rev-parse', '--verify', 'HEAD')
    $top = Invoke-Checked git @('rev-parse', '--show-toplevel')
    if ((Resolve-Path -LiteralPath $top).Path -ne $root) { throw 'Specify the root of the Resonance repository.' }
    $dirty = Invoke-Checked git @('status', '--porcelain', '--untracked-files=all')
    $version = Get-SourceVersion $root
    if (!$Tag) { $Tag = $version }
    if ($Tag -cnotin @($version, "v$version")) { throw "Tag $Tag does not identify version $version." }
    $tagCommit = git rev-parse --verify --quiet "refs/tags/$Tag^{commit}"
    if ($LASTEXITCODE -ne 0 -or $tagCommit -ne $head) {
        if (!$Candidate) { throw "Tag $Tag is missing or does not point to HEAD $head." }
        Write-Warning "Candidate only. No matching tag $Tag at HEAD."
    }
    if ($dirty) {
        if (!$Candidate) { throw 'Tracked changes or untracked files in the release checkout.' }
        Write-Warning 'Candidate only. This checkout contains uncommitted files.'
    }
    $name = "Resonance-of-Tarkov-$version.zip"
    $package = (Resolve-Path -LiteralPath (Join-Path $PackageDirectory $name)).Path
    $hash = (Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash.ToLowerInvariant()
    $sidecar = (Get-Content -LiteralPath "$package.sha256" -Raw).TrimEnd()
    if ($sidecar -cne "$hash  $name") { throw 'Invalid ZIP digest or filename in .sha256 file.' }
    if ($ExpectedSha256 -and $ExpectedSha256 -ne $hash) { throw 'External SHA-256 differs from the ZIP.' }

    # Keep the build isolated from the ZIP being checked, even when the ZIP is in artifacts/.
    $work = Join-Path $root "artifacts/review-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path $work | Out-Null
    Write-Host "Verification directory $work"
    if ($Candidate) {
        foreach ($part in 'assets','src','tests','tools','web','LICENSE','build.ps1') {
            Copy-Item -LiteralPath $part -Destination $work -Recurse
        }
    } else {
        # Export the exact commit, excluding ignored files and local build outputs.
        Invoke-Checked git @('archive','--format=zip',"--output=$work/source.zip",$head)
        Expand-Archive -LiteralPath "$work/source.zip" -DestinationPath $work
    }
    if ((Get-SourceVersion $work) -ne $version) { throw 'Version changed while preparing the isolated build.' }
    Push-Location $work
    try {
        # The parent repo ignores artifacts/. Override that rule or the check can
        # succeed without visiting a single file in the isolated checkout.
        Set-Content -LiteralPath .review-ignore -Value '# Check all source files'
        $count = @(Get-ChildItem src,tests -Recurse -File -Filter '*.cs').Count
        $format = Invoke-Checked dotnet @(
            $CSharpierPath, 'check', 'src', 'tests', '--include-generated', '--ignore-path', '.review-ignore'
        )
        $format | Write-Host
        if (!$count -or !($format -match "Checked $count files?\b")) {
            throw "CSharpier did not confirm checking all $count C# files."
        }
        Invoke-Checked node @(
            $PrettierPath, '--check', '--ignore-path', '.review-ignore',
            '--print-width', '100', 'web/*.html', 'tests/*.cjs', 'tools/*.cjs'
        )
        Invoke-Checked node @('tools/Check-Bazaar.cjs', '--game-root', $GameRoot)
        & ./build.ps1 -GameRoot $GameRoot -CompilerPath $CompilerPath -Test
        foreach ($test in 'menu-sync','summit','russian') {
            Invoke-Checked node @("tests/$test.cjs")
        }
        Test-ReleaseZip $work $package $version
    } finally {
        Pop-Location
    }
    if ((Get-FileHash -LiteralPath $package).Hash -ne $hash) { throw 'Package changed during verification.' }
    if (!$Candidate) {
        $finalTag = Invoke-Checked git @('rev-parse','--verify',"refs/tags/$Tag^{commit}")
        $finalHead = Invoke-Checked git @('rev-parse','--verify','HEAD')
        $changes = Invoke-Checked git @('status','--porcelain','--untracked-files=all')
        if ($finalTag -ne $head -or $finalHead -ne $head -or $changes) {
            throw 'Release tag, HEAD or checkout changed during verification.'
        }
    }
    $mode = if ($Candidate) { 'CANDIDATE' } else { 'RELEASE' }
    Write-Host "$mode verified  $version  HEAD $head  ZIP SHA-256 $hash"
} finally {
    Pop-Location
}
