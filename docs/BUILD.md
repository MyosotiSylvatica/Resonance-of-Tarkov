# Resonance of Tarkov · Build and verification / 构建与验证

The 1.1.0 release builds on the readable 1.0.9 revision (8a54f4a). The original 1.0.9 Git tag points to an older 1.0.2 tree. Use 8a54f4a for historical review. The original binary archive and its tag have not been replaced. Formatting changes include HTML, JavaScript, CSS and resource JSON. Rebuilt archives will have different hashes.

1.1.0 版基于可读版 1.0.9（8a54f4a）。原 1.0.9 标签误指向 1.0.2，复核时请使用8a54f4a。原发行包与历史标签保留。网页、脚本、样式和数据文件已重新排版，新构建的压缩包哈希会变化。

## Requirements / 环境

- For 1.1.3 packages, point -GameRoot at an isolated SPT 5.0.0 tree (EFT 48982) with matching generated interop. Do not downgrade the live server. Run the same artifacts/Test.dll with ROT_RUNTIME and --runtimeconfig pointing at each target SPT_Runtime, without rebuilding between runs.
- 1.1.3 打包使用独立的 SPT 5.0.0 目录及对应的 48982 interop。保留运行服原有核心库。分别指定 5.0.0 和 5.0.1 的 ROT_RUNTIME 与运行配置，复测同一份测试程序集。

- Windows, PowerShell 7, .NET 10 SDK or .NET 10 runtime with Microsoft.Net.Compilers.Toolset 4.14.0. The latter was used for verification.
- SPT 5.0 installed locally. Start the game once to generate BepInEx interop assemblies. The game directory must contain BepInEx/core, BepInEx/interop, BepInEx/plugins/sptushonka, dotnet and SPT_Runtime with its server and database.
- For a separate analyzer pass, extract SPTushonka.Analyzers.IL2CPP 1.3.5.1-48982.8 from the SPT NuGet feed and set ROT_ANALYZER to the extracted DLL.
- Node.js 24 for the optional web tests. The three HTML pages are the actual packaged sources. They do not need a generator or minifier.

先运行一次游戏生成互操作程序集。请使用自己的游戏和服务端文件，仓库不分发这些依赖。按实际路径调整以下示例，在仓库根目录执行。使用 .NET 10 SDK 自带的 Roslyn 时可省略 ROT_CSC。

~~~powershell
$env:ROT_CSC = 'D:\tools\tasks\netcore\bincore\csc.dll'
$env:ROT_ANALYZER = $null  # Release build. Run the optional analyzer separately.
./build.ps1 -GameRoot 'D:\SPT' -Test -Package
node tests/menu-sync.cjs
node tests/summit.cjs
node tests/russian.cjs
./tests/ru-layout.ps1 -GameRoot 'D:\SPT'
~~~

## Outputs / 输出

- Compile only by omitting -Test and -Package. The build writes EchoClient.dll and EchoServer.dll to artifacts/ without changing the game installation.
- -Test uses simulated profiles and the local SPT database. It also checks rig handling, zombie pooling, reward synchronization and provision callbacks. Check live rendering and Fika separately.
- -Package checks both plugin declarations and assembly versions. The ZIP contains the client DLL and three pages in BepInEx/plugins/SPTEcho.Seasons plus the server DLL in SPT_Runtime/user/mods/SPTEcho.Seasons. Each folder includes the MIT license. Compare Get-FileHash on the ZIP with the adjacent .sha256 file.

省略两个开关只编译。-Test 使用模拟档案和本地数据库执行测试，-Package 校验插件及程序集版本并输出双端安装包和校验文件。所有产物都在 artifacts/，不会安装到游戏。实机渲染和联机需另外测试。

## Review map / 源码导航

- src/Client/Client.cs, Menu.cs, Banner.cs — startup, loopback web panel and pass entry / 启动、本机网页面板与通行证入口
- src/Client/Dashboard.cs, Inspect.cs — store and previews / 商店和预览
- src/Server/Server.cs, Rules.cs — request validation, wallet, deliveries and save state / 请求校验、扣款、发货与存档
- src/Server/RaidEvents.cs, Coop.cs — event and squad processing / 战局事件和组队结算
- src/Shared — catalog and season data, including [season weapons](../SeasonWeapons.md) / 双端共用配置
- assets, web — embedded icons, quest data, translations and readable web panels / 图标、任务数据、翻译和网页
- tests/fixtures — C# stubs for focused simulations / 独立模拟用的测试代码

For future releases, commit the full tree first. Build from a clean checkout of that commit, run tests, tag that exact commit and compare the published ZIP hash against the local package before submitting for review.
