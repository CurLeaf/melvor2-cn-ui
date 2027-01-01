# 梅尔沃放置2（Melvor Idle 2）模组加载器与模组 · 本地中文/UI 沙盒

本仓库是 [TheHalfPotato/MelvorModLoader](https://github.com/TheHalfPotato/MelvorModLoader) 的本地修改副本，
用于在**不碰 Steam 游戏本体**的前提下，对模组界面、中文文本做沙盒修改、编译并部署到 Linux 游戏目录。

> ⚠️ 上游授权（见 [LICENSE](LICENSE)）：仅供**个人使用 / 修改 / 本地编译**，禁止公开上传、再分发或被修改版本（含翻译版）对外发布。
> 因此本仓库仅用于本地开发与学习；不要公开推送或发布。

## 目录

| 路径 | 内容 |
|---|---|
| `Loader/` | 加载器本体，安装到游戏目录的 `data_MelvorModLoader_linuxbsd_x86_64/` |
| `Mods/` | 各模组源码（ActionQueue、OneStyle、CheatMenu、BulkSell、Multitask、Merchant、PhoneScreen、CombatAdvisor、DebugMenu、Facelift、SaveBackup、Adventurers、Shared） |
| `docs/` | 上游文档（英文） |
| `ModdersKit/` | 模组开发指南与示例 |
| `Dev/` | 测试与数据工具 |

**当前启用的模组组合**：手机端（PhoneScreen）+ 修改器菜单（CheatMenu）+ 动作队列（ActionQueue）+ 存档备份（SaveBackup）。其余模组（OneStyle、BulkSell、Multitask、Facelift、DebugMenu 等）源码仍保留在 `Mods/`，但预览壳不再加载；真实游戏目录的部署范围由实际放入 `mods/` 的 DLL 决定。

## 前置条件

- .NET 10 SDK（本机：`~/.dotnet/dotnet`，加入 PATH 后用 `dotnet`）
- 游戏目录（Linux）：
  - 便携版：`~/WorkSpace/mi2linux`（已安装模组，热键 F1/F8/F6/F5/F7/F2/F9）
  - Steam 目录：`~/.steam/debian-installation/steamapps/common/Melvor Idle 2`

`Directory.Build.props` 默认把游戏数据目录指向 `~/WorkSpace/mi2linux/data_GamesByMalcs.Melvor2_linuxbsd_x86_64`（不要求本仓库与 `mi2linux` 同级），
也可用 `-p:MelvorGameData=/path/to/data_...` 覆盖。构建产物统一输出到 `Mods/<Mod>/bin/Release/net10.0/<Mod>.dll`。

## 沙盒修改流程

1. **改源码**：界面集中在各模组 `*Window.cs` / `Page.cs`，中文文本在各模组 `Lang.cs`、`Localize.cs`、`lang/zh-CN.json`。
2. **编译**（在 build.slice 上）：
   ```bash
   export PATH="$HOME/.dotnet:$PATH"
   cd ~/Project/melvor2-cn-ui
   dotnet build Mods/OneStyle/OneStyle.csproj -c Release
   dotnet build Mods/CheatMenu/CheatMenu.csproj -c Release
   # 其他模组同理：dotnet build Mods/<Mod>/<Mod>.csproj -c Release
   ```
   产物在 `Mods/<Mod>/bin/Release/net10.0/linux-x64/<Mod>.dll`（Loader 在 `Loader/bin/Release/net10.0/linux-x64/`）。
3. **部署**：
   ```bash
   bash scripts/deploy.sh <Mod>        # 复制单个模组 DLL 到 mi2linux/mods/<Mod>/
   bash scripts/deploy.sh loader        # 复制加载器
   ```
4. **重启游戏验证**：关闭游戏后从 Steam 启动，看 `~/WorkSpace/mi2linux/MelvorModLoader.log`。
   建议先用测试角色；模组会改动真实存档，`SaveBackup` 模组会在 `~/.local/share/Games By Malcs/Melvor Idle 2/mod_save_backups/` 留备份。


## 离线界面预览（不启动游戏本体）

### macOS（一键预览环境）

前置：
- .NET 10 SDK：`~/.dotnet/dotnet`（或 `DOTNET=/path/to/dotnet`）
- Godot 4.8 mono（macOS arm64）：`~/WorkSpace/tools/Godot_mono.app/Contents/MacOS/Godot`（或 `GODOT=/path/to/Godot`）
- 游戏脚本 DLL：Steam 安装目录里的 `Melvor2.app/Contents/Resources/data_GamesByMalcs.Melvor2_macos_arm64/`；`Directory.Build.props` 默认取这个路径，换了位置可用 `-p:MelvorGameData=/path/to/data_...` 覆盖

```bash
bash scripts/preview-mac.sh                       # 编译 Loader + 相关模组 + 预览壳，然后打开交互预览
bash scripts/preview-mac.sh --window=ActionQueue  # 直接显示指定窗口（ActionQueue/CheatMenu/Mods）
bash scripts/preview-mac.sh --shots               # 依次截图 3 个可见窗口到 tools/onestyle-preview/shots/ 后自动退出
bash scripts/preview-mac.sh --no-build            # 未改代码时跳过编译直接启动
```

#### 程序坞一键入口

```bash
bash scripts/install-preview-app-mac.sh              # 封装「模组界面预览.app」到 ~/Applications，并加入程序坞
bash scripts/install-preview-app-mac.sh --no-dock    # 只安装/更新应用，不修改程序坞
```

点击程序坞里的「模组界面预览」即可使用：它会先增量编译 Loader、相关模组和预览壳，再启动内嵌的 Godot 4.8 mono 打开交互预览。启动日志在 `~/Library/Logs/MelvorModPreview/preview.log`。应用包内嵌一份 Godot 运行时（约 210 MB），并记录当前仓库与 dotnet 路径；移动仓库或更换 dotnet 安装位置后，重新运行安装脚本即可。重复安装只更新应用包，不会重复添加程序坞项；修改前的 Dock 配置备份在 `~/Library/Application Support/MelvorModPreview/`。

窗口打开后：`Tab` / `←` `→` 切换，`1`–`3` 直达，`F12` 保存当前窗口截图到 `tools/onestyle-preview/shots/`，`H` 显示/隐藏顶部切换栏。交互窗口会自动收敛到屏幕可用区域；`--shots` 固定输出 1300x1000 的干净截图（不含预览工具条）。
预览只加载当前启用组合里可见的窗口类（ActionQueue、CheatMenu 和 Loader 的 Mods 主面板；手机端是浏览器页面、存档备份没有窗口），不启动 Melvor 游戏逻辑、不读存档；Mods 总览只注册手机端 F2、动作队列 F6、修改器菜单 F8 和此菜单 F1。改完 `Mods/<Mod>/*.cs` 重新运行脚本即可看到改动。
注：ActionQueue 窗口原生最小宽度约 2325px，在 1300 宽的预览里会等比缩小到完整可见（不再被裁切）；需要 1:1 看，可用 `RESOLUTION=2400x1400 bash scripts/preview-mac.sh --window=ActionQueue` 或直接拖大窗口。

### Linux（旧脚本）

```bash
bash scripts/preview-onestyle.sh
```

脚本会编译当前启用的四个模组与预览壳，用 Godot 4.8 mono 以 `--shots` 模式运行已经裁剪为 3 个可见窗口的预览，
不启动 Melvor 主流程、不读存档；截图由预览写到 `tools/onestyle-preview/shots/preview-{actionqueue,cheatmenu,mods}.png`，再复制到 `docs/preview/`。macOS 上请直接用上面的 `scripts/preview-mac.sh`。详见 [tools/onestyle-preview/README.md](tools/onestyle-preview/README.md)。

## 回滚

- 源码：`git checkout -- <文件>` 或 `git reset --hard <提交>`。
- 游戏侧：`~/WorkSpace/melvor2_mods/linux-port/install-linux.sh uninstall` 会移除加载器与 `mods/`、`override.cfg`（游戏本体不动）。
- 存档：从 `mod_save_backups/时间戳/` 复制 `.sav` 回去。

## 热键

当前启用组合的热键：F1 Mods 总览 · F6 Action Queue · F8 Cheat Menu · F2 Phone Screen（存档备份无热键）。
未启用的旧模组（Multitask F5、Bulk Sell F7、Debug F9 等）源码保留，但不在当前启用组合与预览中。
