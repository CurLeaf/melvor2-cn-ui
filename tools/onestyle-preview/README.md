# 模组窗口独立预览（不启动游戏本体）

用 Godot 4.8 mono 直接加载真实 C# 窗口类并截图，不启动 Melvor 主流程、不读存档。

## 窗口

顶部切换栏：OneStyle / ActionQueue（运行队列）/ BulkSell / CheatMenu / Multitask / Mods（模组管理主面板）/ Facelift（开关）

## 一键运行

```bash
bash scripts/preview-onestyle.sh
```

它做三件事：
1. 编译仓库里的模组 DLL
2. 编译预览壳 `tools/onestyle-preview/Preview.csproj`
3. 用 Godot 4.8 mono 运行 `Preview.tscn`，依次截图 `preview-{class,elites,settings,actionqueue,bulksell,cheatmenu,multitask,mods,facelift}.png` 到 `docs/preview/`

## 注意
- 独立预览不启动游戏逻辑，窗口内数据为空（不会读存档），适合看布局/文案/配色。
- ActionQueue 在无游戏数据时最小宽度较大，预览里会缩放显示。
- Loader 的 Mods 主面板由预览壳用反射初始化 `Hotkeys` 后打开；真实游戏中由模组 `OnLoad` 注册。
