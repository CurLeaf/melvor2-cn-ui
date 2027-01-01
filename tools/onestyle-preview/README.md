# 模组窗口独立预览（不启动游戏本体）

用 Godot 4.8 mono 直接加载仓库里真实的 C# 窗口类并截图/交互，不启动 Melvor 主流程、不读存档。
当前启用组合为：手机端（PhoneScreen）+ 修改器菜单（CheatMenu）+ 动作队列（ActionQueue）+ 存档备份（SaveBackup）。其中手机端是游戏内浏览器页面、存档备份没有窗口，预览自带一个顶部切换栏，把下面 3 个可见窗口放在一起逐个查看：

| 切换栏名称 | 窗口 | 来源 |
|---|---|---|
| 动作队列 | 动作队列 | `Mods/ActionQueue/QueueWindow.cs` |
| 修改器菜单 | 修改器菜单 | `Mods/CheatMenu/Menu.cs` |
| 模组管理 | 模组管理主面板 | `Loader/` 的 `Hotkeys` + `MenuView` |

未启用的模组（OneStyle、BulkSell、Multitask、Facelift 等）源码仍在仓库，但预览壳不再加载它们；如需重新启用，在 `tools/onestyle-preview/Preview.cs` 的 `_names` 与 `Preview.csproj` 中加回。

## macOS 一键运行（推荐）

前置（本机已装好）：
- .NET 10 SDK：`~/.dotnet/dotnet`
- Godot 4.8 mono：`~/WorkSpace/tools/Godot_mono.app/Contents/MacOS/Godot`
- 游戏脚本 DLL：Steam 安装目录里的 `Melvor2.app/Contents/Resources/data_GamesByMalcs.Melvor2_macos_arm64/`（`Directory.Build.props` 默认值，可用 `-p:MelvorGameData=...` 覆盖；`Preview.csproj` 也已按 `MelvorGameData` 取游戏 DLL）

```bash
bash scripts/preview-mac.sh                       # 编译 Loader + 相关模组 + 预览壳，再打开交互预览
bash scripts/preview-mac.sh --window=ActionQueue  # 直接打开某个窗口（不区分大小写）
bash scripts/preview-mac.sh --shots               # 依次截图 3 个可见窗口到 tools/onestyle-preview/shots/，然后自动退出
bash scripts/preview-mac.sh --no-build            # 未改代码时跳过编译，快速启动
```

脚本可用环境变量：`RESOLUTION=1300x1000`（窗口/截图分辨率）、`GODOT=/path/to/Godot`、`DOTNET=/path/to/dotnet`。

### 程序坞一键入口

```bash
bash scripts/install-preview-app-mac.sh              # 封装「模组界面预览.app」到 ~/Applications，并加入程序坞
bash scripts/install-preview-app-mac.sh --no-dock    # 只安装/更新应用，不修改程序坞
```

点击程序坞里的「模组界面预览」即可使用：它会先增量编译 Loader、相关模组和预览壳，再启动内嵌的 Godot 4.8 mono 打开交互预览。启动日志在 `~/Library/Logs/MelvorModPreview/preview.log`。应用包内嵌一份 Godot 运行时（约 210 MB），并记录当前仓库与 dotnet 路径；移动仓库或更换 dotnet 安装位置后，重新运行安装脚本即可。重复安装只更新应用包，不会重复添加程序坞项；修改前的 Dock 配置备份在 `~/Library/Application Support/MelvorModPreview/`。

### 交互快捷键

- `Tab` / `←` `→`：切换窗口
- `1`–`3`：直达对应窗口（顺序同顶部切换栏）
- `F12`：保存当前窗口截图到 `tools/onestyle-preview/shots/`
- `H`：显示/隐藏顶部切换栏
- 启动时默认显示 `Mods` 页（与游戏里打开 Mods / F1 的「模组管理」总览一致）；可用 `--window=<名称>` 指定其它首屏。

### 行为说明

- 交互运行时窗口会按 1300x1000 设计稿等比放大到屏幕可用区域（最高 2 倍物理像素）并居中，整张画布（窗口、字号、顶部栏）随窗口大小保持等比缩放；`--shots` 固定输出 1300x1000 的干净截图（不含预览切换栏），保存到 `tools/onestyle-preview/shots/preview-{actionqueue,cheatmenu,mods}.png`（该目录已加入 `.gitignore`，不会污染仓库）。
- 预览直接实例化各模组的真实 C# 窗口类，字号/配色/圆角/排版全部来自模组源码本身；与 Linux 参考截图相比，除平台字体光栅化差异外窗口样式一致。
- 界面固定为简体中文，不随游戏语言变化；`--lang=...` 仅为兼容旧命令而接受，会被忽略，不会切换语言。
- 独立预览不启动游戏逻辑，窗口内数据为空（不会读存档），适合看布局/文案/配色；需要真实数据的交互（如批量出售列表、特效）请进游戏验证。
- ActionQueue 窗口原生最小宽度约 2325px（Linux 旧截图在 1300 宽下被裁切、还叠着 Facelift）。macOS 预览里只缩放它的 holder 容器使其在 1300x1000 设计画布内完整可见（全屏遮罩不缩放），再随窗口等比放大显示。
- Loader 的 Mods 主面板由预览壳用反射初始化 `Hotkeys` 后打开，只注册当前启用的窗口条目（模组名、标题、默认键同各模组的 `WindowKey`）：手机端 (PhoneScreen) F2、动作队列 (ActionQueue) F6、修改器菜单 (CheatMenu) F8、此菜单 F1。存档备份没有窗口和快捷键，因此不出现在列表。预览每帧调用 `Hotkeys.OnFrame`，因此菜单行按钮（打开、改快捷键的按键捕获、停用、重置所有快捷键）和 F1/F2/F6/F8 快捷键都走真实 Loader 代码；手机端没有独立预览页，其「打开」按钮与 F2 触发后只会关闭菜单、不显示窗口。
- 修改 `Mods/<Mod>/*.cs` 后重新运行 `bash scripts/preview-mac.sh`（不要加 `--no-build`）即可看到改动。

## Linux（旧脚本）

```bash
bash scripts/preview-onestyle.sh
```

旧脚本用 `--rendering-driver opengl3` 运行并自动把 `tools/onestyle-preview/preview-*.png` 复制到 `docs/preview/`；依赖 Linux 版 Godot 路径与 `timeout`，在 macOS 上请用上面的 `scripts/preview-mac.sh`。
