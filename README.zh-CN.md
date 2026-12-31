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

```bash
bash scripts/preview-onestyle.sh
```

用 Godot 4.8 mono 独立加载真实的 `OneStyle.ClassWindow` C# 类并截图，
不启动 Melvor 主流程、不读存档；截图输出到 `docs/preview/preview-{class,elites,settings}.png`。
改完 `Mods/OneStyle/*.cs` 后重跑这条命令即可看到真实界面。详见 [tools/onestyle-preview/README.md](tools/onestyle-preview/README.md)。

## 回滚

- 源码：`git checkout -- <文件>` 或 `git reset --hard <提交>`。
- 游戏侧：`~/WorkSpace/melvor2_mods/linux-port/install-linux.sh uninstall` 会移除加载器与 `mods/`、`override.cfg`（游戏本体不动）。
- 存档：从 `mod_save_backups/时间戳/` 复制 `.sav` 回去。

## 热键

F1 Mods 菜单 · F8 Cheat Menu · F6 Action Queue · F5 Multitask · F7 Bulk Sell · F2 Phone Screen · F9 Debug
