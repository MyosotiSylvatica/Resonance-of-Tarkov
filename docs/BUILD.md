# Build and test / 构建与测试

## English

Use PowerShell 7 on Windows, a .NET 10 SDK, and your own SPT 5.0 installation. Launch the game once to generate BepInEx interop assemblies. The game folder must contain `BepInEx/core`, `BepInEx/interop`, `BepInEx/plugins/sptushonka`, `dotnet`, and `SPT_Runtime` with the SPT server and database. No game libraries are redistributed.

From the repository root, replace the example path with your game directory.

```powershell
./build.ps1 -GameRoot 'D:\Games\SPT' -Test -Package
```

- Omit both switches for a compile-only build. The script writes to `artifacts/` and does not install into your game.
- Alternatively set `ROT_GAME` to the game root. If using a local Roslyn toolset, set `ROT_CSC` to the full path of `csc.dll` or pass `-CompilerPath`. The tested toolset is Microsoft.Net.Compilers.Toolset 4.14.0 with .NET 10 Runtime. The default SDK path uses the last installed 10.x SDK.
- `-Test` uses the local SPT database, simulated profiles and a mock rig. Verify real Fika gameplay separately.
- `-Package` builds the combined installer ZIP. Check that it contains the client DLL and two HTML pages under `BepInEx/plugins/SPTEcho.Seasons/`, and the server DLL under `SPT_Runtime/user/mods/SPTEcho.Seasons/`.

## 中文

使用 Windows、PowerShell 7、.NET 10 SDK 和本机 SPT 5.0。先运行游戏一次，生成 BepInEx 互操作程序集。游戏根目录应包含上面列出的目录，服务端及数据库放在 `SPT_Runtime`。把示例命令中的路径换成自己的游戏根目录，在仓库根目录执行。

- 省略两个开关只编译。输出位于 `artifacts/`，不会自动覆盖游戏文件。
- 可以用环境变量 `ROT_GAME` 指定游戏目录。已有独立 Roslyn 编译器时，可通过 `-CompilerPath` 或 `ROT_CSC` 指向 `csc.dll`。本次验证使用 4.14.0 工具集与 .NET 10 运行时。
- `-Test` 读取本机 SPT 数据库，使用模拟档案与模拟骨骼运行回归测试。联机表现需另行实测。
- `-Package` 生成单人标准目录整合包。上传 Workshop 前核对压缩包内的目录和文件。

## Web panel / 网页面板

The generated pages are tracked. Node.js is only needed after editing the web sources. Run from the repository root before compiling again.  
已包含生成后的网页，仅修改网页源码时需要 Node.js。在根目录运行下列命令，然后重新编译。

```powershell
node web/russian.cjs
node tests/russian.cjs
```

Regenerate Pass.ru.html from Pass.en.html and ru.json. The legacy page.cjs overwrites the three-language selector and client code. Do not run it for this release.

从英文页面和俄语词典生成俄语网页。旧版 page.cjs 会覆盖三语切换与客户端代码，本版本请勿使用。

## Layout / 目录

- `src/Client` — BepInEx plugin, menus, HUD, visual effects / 客户端插件、菜单与特效
- `src/Server` — SPT plugin, events, progression, payouts / 服务端、事件、成长与结算
- `src/Shared` — catalog and season definitions compiled into both plugins / 双端共用数据
- `assets` — embedded icons and quest data / 嵌入图标与任务数据
- `tests` — simulation and rig checks / 模拟结算与骨骼检查
