# OneStyle 窗口独立预览（不启动游戏本体）

用 Godot 4.8 mono 独立加载真实的 `OneStyle.ClassWindow` C# 类并截图，
不启动 Melvor 主流程、不读存档、不修改游戏状态。

## 一键运行

```bash
bash scripts/preview-onestyle.sh
```

它做三件事：
1. `dotnet build Mods/OneStyle/OneStyle.csproj -c Release`（编译真实模组）
2. `dotnet build tools/onestyle-preview/Preview.csproj -c Debug`（编译预览壳）
3. 用 Godot 4.8 mono 运行 `Preview.tscn`，调用真实 `OneStyle.ClassWindow` 的
   `Show()` / `ShowPage(true)` / `ShowSettings()` 并截图到 `docs/preview/preview-{class,elites,settings}.png`

## 修改界面后重跑

改 `Mods/OneStyle/*.cs`（主要集中在 `ClassWindow.cs`、`Localize.cs`）后重新执行上面的命令即可看到真实界面。

> 依赖：Godot 4.8 mono（默认 `$HOME/WorkSpace/tools/Godot_v4.8-stable_mono_linux_x86_64/`，可用 `GODOT=...` 覆盖）、
> `.NET 10`（`$HOME/.dotnet`）。`Preview.csproj` 通过相对路径引用仓库编译出的 DLL 与 `~/WorkSpace/mi2linux` 的游戏 DLL。
