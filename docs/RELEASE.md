# 发布前核验 / Release verification

使用 [构建说明](BUILD.md) 中的本地 SPT、PowerShell 7、Roslyn 和可选分析器。测试所用的格式检查工具是 CSharpier 1.2.6 和 Prettier 3.6.2。安装 CSharpier 的 .NET 10 版本需要对应的 ASP.NET Core 运行时。所有命令均在仓库根目录运行。

Use the dependencies in [BUILD.md](BUILD.md) and a trusted checkout. The checks run project code and tests locally. Supply the paths to CSharpier 1.2.6 and Prettier 3.6.2, or use the sibling tool directories shown below. Use the same game installation, compiler and analyzer settings to build and verify.

## 候选包 / Candidate

```powershell
$env:ROT_GAME = 'D:\SPT'
$env:ROT_CSC = 'D:\tools\tasks\netcore\bincore\csc.dll'
$env:ROT_ANALYZER = $null  # Release build. Run the optional analyzer separately.
$env:ROT_CSHARPIER = (Resolve-Path ../fmt/tools/net10.0/any/CSharpier.dll).Path
$env:ROT_PRETTIER = (Resolve-Path ../package/bin/prettier.cjs).Path

./build.ps1 -GameRoot $env:ROT_GAME -Test -Package
./tools/Verify-Release.ps1 -Candidate
```

`-Candidate` 允许开发中的未提交改动和缺少标签。脚本会在 `artifacts/review-<id>/` 复制本地构建输入，重新编译并执行测试。运行结果保存在独立目录中，原安装包不会被覆盖。出现 `CANDIDATE verified` 仅表示本地候选包通过。

Candidate mode warns about a dirty checkout or a missing or mismatched tag. It tests the working files. Use `-PackageDirectory` for an alternate folder containing the ZIP and its adjacent `.sha256` file. Relative package directories are resolved from the repository root.

## 正式发布 / Tagged release

1. 提交完整源码、测试、资源和构建脚本。在该提交上创建与版本匹配的标签。不要移动现有发布标签。
2. 从该标签干净检出，在相同编译环境重新生成发布包。执行以下检查。标签默认与包版本相同，使用带 v 前缀的标签时，显式传入 `-Tag vX.Y.Z`。
3. 发布前确认 GitHub 的标签指向日志里的 HEAD 提交。将通过验证的同一个 ZIP 提交扫描和发布。发布后用下载文件或扫描报告的 SHA-256 再次核对。

```powershell
./build.ps1 -GameRoot $env:ROT_GAME -Test -Package
./tools/Verify-Release.ps1

# Optional independent check against a downloaded ZIP.
$download = Read-Host 'Path to the downloaded release ZIP'
$digest = (Get-FileHash -Algorithm SHA256 -LiteralPath $download).Hash
./tools/Verify-Release.ps1 -ExpectedSha256 $digest
```

Release mode checks the clean Git tree and local tag at the beginning and end. It exports the exact commit into an isolated directory and verifies the following items.

- Client and server plugin IDs, versions, assembly names and file versions.
- CSharpier coverage of all C# files under `src` and `tests`, plus Prettier checks for the three web pages, JavaScript tests and catalog checker.
- Clean recompilation, the project test suite and web regressions.
- Exactly seven ZIP entries, including both DLLs, both MIT license copies and the three localized pages. Every entry must match the isolated build or source byte for byte.
- SHA-256 of the submitted ZIP against the adjacent checksum file and, when supplied, the external digest.

Only `RELEASE verified` indicates a successful tagged check. The script does not push, tag, publish, install or contact external services. Verify the public tag, download link, Forge settings and VirusTotal report separately. Archive timestamps can change the ZIP digest across packaging runs. Submit the exact ZIP that was scanned. Live game and Fika checks remain separate.
