using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ActionQueue;
using CheatMenu;
using MelvorModLoader;

public partial class Preview : Node
{
    // 当前启用的模组组合：手机端(PhoneScreen) + 修改器菜单(CheatMenu) + 动作队列(ActionQueue) + 存档备份(SaveBackup)。
    // 手机端是浏览器页面、存档备份没有窗口，因此预览里可见的窗口只有下面三个；存档备份仍保留在游戏 mods 目录中。
    const int QueueIndex = 0;
    const int CheatIndex = 1;
    const int ModsIndex = 2;
    // Index order is also the top-bar button order.
    readonly string[] _names = { "ActionQueue", "CheatMenu", "Mods" };
    readonly string[] _nodeNames = { "ActionQueue", "CheatMenu", "MelvorModLoaderMods" };
    readonly string[] _shotFiles = { "preview-actionqueue.png", "preview-cheatmenu.png", "preview-mods.png" };
    readonly CanvasLayer?[] _layers = new CanvasLayer?[3];
    QueueWindow? _queue;
    Control? _queueHolder;
    CanvasLayer? _bar;
    readonly List<Button> _tabs = new();
    int _index;
    int _frames;
    bool _shots;
    string? _wanted;
    int _wantedIndex = -1;
    int[] _shotOrder = Array.Empty<int>();
    // ActionQueue 预览夹具参数（仅影响预览壳，不写模组目录/真实存档）：
    //   --aq-state=empty|single|list|long|plan|saved|edit（默认 list；edit 未实现，回退到 list）
    //   --aq-options=open|closed（默认 closed；open 时把 ActionQueue 的队列选项展开）
    //   --lang=zh|en（默认 zh；en 时重新按英语载入 Lang，窗口与示例按钮文案随之切换）
    //   --aq-out=<后缀> / --shots-out=<后缀>（仅 ActionQueue 截图改名为 preview-actionqueue-<后缀>.png）
    string _aqState = "list";
    bool _aqOptionsOpen;
    string _lang = "zh";
    string? _aqOut;
    int _layerRetries;
    System.Reflection.MethodInfo? _hotkeysFrame;

    public override void _Ready()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--shots") _shots = true;
            else if (arg == "--help" || arg == "-h") { PrintHelp(); GetTree().Quit(); return; }
            else if (arg.StartsWith("--window=", StringComparison.OrdinalIgnoreCase)) _wanted = arg["--window=".Length..];
            else if (arg.StartsWith("--aq-state=", StringComparison.OrdinalIgnoreCase)) _aqState = arg["--aq-state=".Length..].Trim().ToLowerInvariant();
            else if (arg.StartsWith("--aq-options=", StringComparison.OrdinalIgnoreCase)) SetAqOptionsArg(arg["--aq-options=".Length..]);
            else if (arg.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase)) SetLanguageArg(arg["--lang=".Length..]);
            else if (arg.StartsWith("--aq-out=", StringComparison.OrdinalIgnoreCase)) SetAqOutArg("--aq-out", arg["--aq-out=".Length..]);
            else if (arg.StartsWith("--shots-out=", StringComparison.OrdinalIgnoreCase)) SetAqOutArg("--shots-out", arg["--shots-out=".Length..]);
            else GD.Print("preview: ignoring unknown argument " + arg);
        }
        if (_aqState == "edit")
        {
            // 编辑一步需要角色已加载的技能列表（_skills）；独立预览没有游戏数据，EditSelected 只会提示先选择一步。
            // 因此不硬编码编辑态 UI，明确回退到默认列表。
            GD.PrintErr("--aq-state=edit is not implemented in the preview (it needs the game's skill list); using --aq-state=list");
            _aqState = "list";
        }
        else if (Array.IndexOf(new[] { "empty", "single", "list", "long", "plan", "saved" }, _aqState) < 0)
        {
            GD.PrintErr("unknown --aq-state: " + _aqState + " (use empty|single|list|long|plan|saved); using list");
            _aqState = "list";
        }
        // 解析一次 --window：非法值报错；合法时 --shots 只截该窗口（默认仍依次截 3 个窗口）。
        if (_wanted != null)
        {
            _wantedIndex = Array.FindIndex(_names, n => string.Equals(n, _wanted, StringComparison.OrdinalIgnoreCase));
            if (_wantedIndex < 0) GD.PrintErr("unknown --window: " + _wanted + " (use " + string.Join(", ", _names) + ")");
        }
        _shotOrder = _wantedIndex >= 0 ? new[] { _wantedIndex } : Enumerable.Range(0, _names.Length).ToArray();
        if (!_shots) FitWindowToScreen();
        bool zh = _lang != "en";
        TranslationServer.SetLocale(zh ? "zh_CN" : "en");
        // 预览壳不经过模组 OnLoad：手动指向模组的语言目录，按 --lang 构建窗口和示例按钮。
        ActionQueue.Lang.Dir = ProjectSettings.GlobalizePath("res://../../Mods/ActionQueue");
        LoadModLanguage(_lang);
        ActionQueue.Targets.Say = ActionQueue.Lang.F;
        GD.Print($"preview fixture: window={_wanted ?? "(all)"} aq-state={_aqState} aq-options={(_aqOptionsOpen ? "open" : "closed")} lang={_lang} aq-out={_aqOut ?? "(default)"}");
        CallDeferred(nameof(OpenWindows));
    }

    static void PrintHelp()
    {
        GD.Print(
            "ActionQueue preview fixtures (arguments after `--`, forwarded by scripts/preview-mac.sh):\n" +
            "  --shots                                  capture the default 3 windows, or only --window when given\n" +
            "  --window=<ActionQueue|CheatMenu|Mods>    initial window; with --shots only that window is captured\n" +
            "  --aq-state=empty|single|list|long|plan|saved|edit  (default list)\n" +
            "  --aq-options=open|closed                  open the queue's folded options (default closed)\n" +
            "      empty   no sample steps\n" +
            "      single  one sample step\n" +
            "      list    3 sample steps (default)\n" +
            "      long    5 long sample steps/stops for overflow checks\n" +
            "      saved   opens Saved queues with sample queues made through Queue.SavePreset\n" +
            "      plan    opens the Plan an item page (computed plan rows need game data: table stays empty in preview)\n" +
            "      edit    NOT IMPLEMENTED (needs the game's skill list); falls back to list\n" +
            "  --lang=zh|en                             window and sample wording (default zh)\n" +
            "  --aq-out=<suffix>, --shots-out=<suffix>  save ActionQueue shot as preview-actionqueue-<suffix>.png\n" +
            "  --help                                   this help");
    }

    void SetLanguageArg(string value)
    {
        string v = value.Trim().ToLowerInvariant();
        if (v == "zh" || v.StartsWith("zh-", StringComparison.Ordinal) || v.StartsWith("zh_", StringComparison.Ordinal)) _lang = "zh";
        else if (v == "en" || v.StartsWith("en-", StringComparison.Ordinal) || v.StartsWith("en_", StringComparison.Ordinal)) _lang = "en";
        else GD.PrintErr("unknown --lang: " + value + " (use zh or en); using zh");
    }

    void SetAqOptionsArg(string value)
    {
        string v = value.Trim().ToLowerInvariant();
        if (v == "open" || v == "1" || v == "true" || v == "yes") _aqOptionsOpen = true;
        else if (v == "closed" || v == "0" || v == "false" || v == "no") _aqOptionsOpen = false;
        else GD.PrintErr("unknown --aq-options: " + value + " (use open or closed); using closed");
    }

    void SetAqOutArg(string name, string value)
    {
        string suffix = value.Trim();
        if (suffix.Length == 0) { GD.PrintErr(name + " needs a non-empty suffix"); return; }
        if (suffix.IndexOfAny(new[] { '/', '\\' }) >= 0 || suffix.Contains("..") || suffix.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
        {
            GD.PrintErr(name + ": suffix must not contain path separators or invalid characters: " + suffix);
            return;
        }
        _aqOut = suffix;
    }

    // 只切内存里的语言包，不调用 Lang.Choose（它会写 language.txt 到 Mods/ActionQueue）。
    static void LoadModLanguage(string lang)
    {
        string code = lang == "en" ? ActionQueue.Lang.English : "zh-CN";
        var use = typeof(ActionQueue.Lang).GetMethod("Use", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        bool ok = false;
        if (use != null)
        {
            try { ok = use.Invoke(null, new object?[] { code, "" }) is true; }
            catch (Exception e) { GD.PrintErr("language: " + e); }
        }
        if (!ok)
        {
            ActionQueue.Lang.Load();
            GD.PrintErr("language: could not switch directly to " + code + "; loaded " + ActionQueue.Lang.Code);
        }
        GD.Print("language: " + ActionQueue.Lang.Code);
        if (lang == "en" && !ActionQueue.Lang.IsEnglish) GD.PrintErr("language: --lang=en requested but loaded " + ActionQueue.Lang.Code);
    }

    void OpenWindows()
    {
        try
        {
            _queue = new QueueWindow(GetTree());
            ApplyQueueFixture(_queue);
            _ = new CheatMenu.Menu(GetTree());
            if (_shots) ShowSampleBadge();

            // Loader 主面板（模组管理）
            try
            {
                var bt = typeof(Hotkeys).Assembly.GetType("MelvorModLoader.Bootstrap");
                bt?.GetField("ModsDir")?.SetValue(null, "");
                var start = typeof(Hotkeys).GetMethod("Start", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                start?.Invoke(null, null);
                // 注入窗口条目到主面板（预览用；真实游戏由各模组 OnLoad 注册）
                var add = typeof(Hotkeys).GetMethod("Add", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                if (add != null)
                {
                    object Kc(Godot.Key k) => System.Activator.CreateInstance(add.GetParameters()[3].ParameterType, k, false, false, false)!;
                    // 只注册当前启用的模组；存档备份没有窗口和快捷键，因此不出现在列表里。
                    // 手机端是浏览器页面，预览里没有对应窗口，F2/“打开”只关闭菜单。
                    add.Invoke(null, new object[] { "PhoneScreen", "Phone Screen", (Action)(() => { }), Kc(Godot.Key.F2) });
                    add.Invoke(null, new object[] { "ActionQueue", "Action Queue", (Action)(() => ShowWindow(QueueIndex)), Kc(Godot.Key.F6) });
                    add.Invoke(null, new object[] { "CheatMenu", "Cheat Menu", (Action)(() => ShowWindow(CheatIndex)), Kc(Godot.Key.F8) });
                }
                _hotkeysFrame = typeof(Hotkeys).GetMethod("OnFrame", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                Hotkeys.ToggleMenu();
                GD.Print("menu opened");
            }
            catch (Exception ex) { GD.PrintErr("menu: " + ex); }

            // 顶部切换栏：点击、按 Tab/←→ 或数字键 1-3 切换窗口；F12 保存当前窗口截图
            var bar = new CanvasLayer { Layer = 300 };
            _bar = bar;
            bar.Visible = !_shots;   // 截图为干净的 1:1 画面，不含预览工具条
            GetTree().Root.AddChild(bar);
            var barPanel = new PanelContainer();
            bar.AddChild(barPanel);
            barPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
            var barStyle = new StyleBoxFlat
            {
                BgColor = new Color(0.075f, 0.082f, 0.102f, 0.96f),
                BorderColor = new Color(0.165f, 0.176f, 0.204f),
                BorderWidthBottom = 1,
                ContentMarginLeft = 12,
                ContentMarginRight = 12,
                ContentMarginTop = 6,
                ContentMarginBottom = 6,
            };
            barPanel.AddThemeStyleboxOverride("panel", barStyle);
            bool zh = _lang != "en";
            var hb = new HBoxContainer();
            hb.AddThemeConstantOverride("separation", 6);
            barPanel.AddChild(hb);
            var brand = new Label { Text = zh ? "模组界面预览" : "Mod UI Preview" };
            brand.AddThemeColorOverride("font_color", new Color(0.78f, 0.61f, 0.25f));
            brand.AddThemeConstantOverride("outline_size", 0);
            hb.AddChild(brand);
            for (int i = 0; i < _names.Length; i++)
            {
                int idx = i;
                var btn = new Button { Text = _names[i], FocusMode = Control.FocusModeEnum.None, TooltipText = zh ? $"快捷键 {i + 1}" : $"Hotkey {i + 1}" };
                StyleButton(btn);
                btn.Pressed += () => ShowWindow(idx);
                hb.AddChild(btn);
                _tabs.Add(btn);
            }
            var spacer = new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            hb.AddChild(spacer);
            var hint = new Label
            {
                Text = zh
                    ? $"示例数据 · Tab / ←→ 切换 · 1-{_names.Length} 直达 · F12 截图 · H 隐藏栏"
                    : $"Sample data · Tab / ←→ switch · 1-{_names.Length} jump · F12 screenshot · H hide bar",
            };
            hint.AddThemeColorOverride("font_color", new Color(0.55f, 0.57f, 0.62f));
            hb.AddChild(hint);

            CollectLayers();
            // 默认首屏显示「模组管理」总览弹窗（Mods 页），与游戏里点开 Mods / F1 看到的界面一致。
            int initial = _wantedIndex >= 0 ? _wantedIndex : Array.IndexOf(_names, "Mods");
            ShowWindow(initial);
            GD.Print("windows created");
        }
        catch (Exception e) { GD.PrintErr(e); }
    }

    void CollectLayers()
    {
        for (int i = 0; i < _nodeNames.Length; i++)
        {
            if (_layers[i] != null && GodotObject.IsInstanceValid(_layers[i])) continue;
            _layers[i] = GetTree().Root.GetNodeOrNull<CanvasLayer>(_nodeNames[i]);
        }
        if (_layers.Any(l => l == null) && _layerRetries++ < 10) CallDeferred(nameof(CollectLayers));
    }

    // 仅预览：按 --aq-state 给动作队列注入示例步骤，方便反复截图验收不同状态；不写入真实存档或 queue.json。
    // 预览不绑定角色（Queue.s_character 为空），Queue.Save()/SavePreset() 都不会落盘；先 Queue.Clear() 清掉可能残留的旧步骤。
    void ApplyQueueFixture(QueueWindow window)
    {
        bool zh = _lang != "en";
        Queue.Clear();
        SeedSampleSkills(window, zh);
        switch (_aqState)
        {
            case "empty":
                break;
            case "single":
                Queue.Add(ListSampleSteps(zh).First());
                break;
            case "long":
                foreach (Step step in LongSampleSteps(zh)) Queue.Add(step);
                break;
            case "plan":
                // 计划页可打开，但计算计划行需要真实 Game 数据（_game == null 时 Replan 直接返回），表格保持为空。
                foreach (Step step in ListSampleSteps(zh)) Queue.Add(step);
                window.ShowPage(1);
                break;
            case "saved":
                {
                    string last = SeedSavedPresets(zh);
                    window.ShowPage(2);
                    if (last != "") window.SelectSaved(last);
                    break;
                }
            default:
                foreach (Step step in ListSampleSteps(zh)) Queue.Add(step);
                break;
        }
        if (_aqOptionsOpen) window.ShowQueueOptions(true);
        GD.Print($"aq fixture: state={_aqState} steps={Queue.Steps.Count} presets={Queue.PresetNames.Count} lang={ActionQueue.Lang.Code}");
    }

    static IEnumerable<Step> ListSampleSteps(bool zh)
    {
        yield return MakeStep(zh, "MelvorBase:Woodcutting", "Oak Tree", "砍伐：橡树", "Woodcutting: Oak Tree", Until.Item, 100, "Oak Logs", "橡木原木", "Oak Logs");
        yield return MakeStep(zh, "MelvorBase:Firemaking", "Oak Logs", "生火：橡木原木", "Firemaking: Oak Logs", Until.Level, 10, "Firemaking", "生火", "Firemaking");
        yield return MakeStep(zh, "MelvorBase:Smithing", "Bronze Bar", "锻造：青铜锭", "Smithing: Bronze Bar", Until.Times, 5);
    }

    static IEnumerable<Step> LongSampleSteps(bool zh)
    {
        yield return MakeStep(zh, "MelvorBase:Woodcutting", "Redwood Tree",
            "砍伐：红杉神木（超长步骤名称用于验证列表与按钮溢出）",
            "Woodcutting: Redwood Tree (very long step name for list overflow)",
            Until.Item, 100000, "Redwood Logs",
            "红杉原木（超长停止条件用于验证列宽与省略）",
            "Redwood Logs (long stop condition to check column width and ellipsis)");
        yield return MakeStep(zh, "MelvorBase:Firemaking", "Redwood Logs",
            "生火：红杉原木", "Firemaking: Redwood Logs",
            Until.Level, 99, "Firemaking", "生火", "Firemaking");
        var smith = MakeStep(zh, "MelvorBase:Smithing", "Mithril Platebody",
            "锻造：秘银板甲（超长步骤名称用于验证列表与按钮溢出）",
            "Smithing: Mithril Platebody (very long step name for list overflow)",
            Until.Spent, 500, "Mithril Platebody",
            "秘银板甲（超长停止条件用于验证列宽与省略）",
            "Mithril Platebody (long stop condition to check column width and ellipsis)");
        smith.SetOthers(new[]
        {
            new Goal
            {
                Until = Until.Made, Amount = 25, Subject = "Mithril Bar",
                SubjectName = zh ? "秘银锭（第二个停止条件用于验证超长目标文案）" : "Mithril Bar (second stop condition for very long goal text)",
            },
        });
        yield return smith;
        var fletch = MakeStep(zh, "MelvorBase:Fletching", "Redwood Shortbow",
            "制弓：红杉短弓（超长步骤名称用于验证列表与按钮溢出）",
            "Fletching: Redwood Shortbow (very long step name for list overflow)",
            Until.Made, 200, "Redwood Shortbow",
            "红杉短弓（超长停止条件用于验证列宽与省略）",
            "Redwood Shortbow (long stop condition to check column width and ellipsis)");
        fletch.If = new Goal
        {
            Until = Until.Item, Amount = 5000, Subject = "Redwood Logs",
            SubjectName = zh ? "红杉原木（仅在库存足够时执行）" : "Redwood Logs (only when the bank holds enough)",
        };
        yield return fletch;
        yield return MakeStep(zh, "MelvorBase:Runecrafting", "Air Rune",
            "符文制作：空气符文（超长步骤名称用于验证列表与按钮溢出）",
            "Runecrafting: Air Rune (very long step name for list overflow)",
            Until.Item, 100000, "Air Rune",
            "空气符文（超长停止条件用于验证列宽与滚动）",
            "Air Rune (long stop condition to check column width and scrolling)");
    }

    static string SeedSavedPresets(bool zh)
    {
        string last = "";
        void Save(string name, params Step[] steps)
        {
            Queue.Clear();
            foreach (Step step in steps) Queue.Add(step);
            if (Queue.SavePreset(name, out string message)) last = name;
            else GD.PrintErr("preview saved fixture: " + message);
        }
        Save(zh ? "伐木与生火（示例）" : "Woodcutting and Firemaking (sample)",
            MakeStep(zh, "MelvorBase:Woodcutting", "Oak Tree", "砍伐：橡树", "Woodcutting: Oak Tree", Until.Item, 100, "Oak Logs", "橡木原木", "Oak Logs"),
            MakeStep(zh, "MelvorBase:Firemaking", "Oak Logs", "生火：橡木原木", "Firemaking: Oak Logs", Until.Level, 10, "Firemaking", "生火", "Firemaking"),
            MakeStep(zh, "MelvorBase:Woodcutting", "Willow Tree", "砍伐：柳树", "Woodcutting: Willow Tree", Until.Item, 500, "Willow Logs", "柳木原木", "Willow Logs"));
        Save(zh ? "锻造青铜工具（示例）" : "Smithing Bronze Bars (sample)",
            MakeStep(zh, "MelvorBase:Smithing", "Bronze Bar", "锻造：青铜锭", "Smithing: Bronze Bar", Until.Times, 50, "Bronze Bar", "青铜锭", "Bronze Bar"),
            MakeStep(zh, "MelvorBase:Smithing", "Bronze Dagger", "锻造：青铜匕首", "Smithing: Bronze Dagger", Until.Made, 20, "Bronze Dagger", "青铜匕首", "Bronze Dagger"));
        Save(zh ? "钓鱼与烹饪（示例）" : "Fishing and Cooking (sample)",
            MakeStep(zh, "MelvorBase:Fishing", "Shrimp", "钓鱼：虾", "Fishing: Shrimp", Until.Item, 200, "Raw Shrimp", "生虾", "Raw Shrimp"),
            MakeStep(zh, "MelvorBase:Cooking", "Raw Shrimp", "烹饪：生虾", "Cooking: Raw Shrimp", Until.Spent, 200, "Raw Shrimp", "生虾", "Raw Shrimp"));
        return last;
    }

    static Step MakeStep(bool zh, string entity, string targetId, string nameZh, string nameEn, Until until, double amount,
        string subject = "", string subjectZh = "", string subjectEn = "")
    {
        return new Step
        {
            Entity = entity,
            TargetId = targetId,
            Name = zh ? nameZh : nameEn,
            Until = until,
            Amount = amount,
            Subject = subject,
            SubjectName = subject == "" ? "" : zh ? subjectZh : subjectEn,
        };
    }

    static void SeedSampleSkills(QueueWindow window, bool zh)
    {
        // 预览没有游戏数据，技能下拉默认是空的；放几个示例技能让表单看起来完整（随 --lang 切换）。
        var pickField = typeof(QueueWindow).GetField("_skillPick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (pickField?.GetValue(window) is OptionButton pick)
        {
            pick.Clear();
            foreach (string n in zh ? new[] { "砍伐", "生火", "锻造" } : new[] { "Woodcutting", "Firemaking", "Smithing" }) pick.AddItem(n);
            pick.Select(0);
        }
    }

    // 截图不带顶部工具条，所以在画面右上角常驻一个「示例数据」标记，避免把预览假数据当成真实存档。
    void ShowSampleBadge()
    {
        var layer = new CanvasLayer { Layer = 299 };
        GetTree().Root.AddChild(layer);
        var badge = new Label
        {
            Text = _lang == "en" ? "Sample data · preview only" : "示例数据 · 仅预览",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        badge.AddThemeColorOverride("font_color", new Color(0.78f, 0.61f, 0.25f));
        badge.AddThemeFontSizeOverride("font_size", 12);
        layer.AddChild(badge);
        badge.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        badge.OffsetLeft = -200;
        badge.OffsetRight = -24;
        badge.OffsetTop = 16;
        badge.OffsetBottom = 36;
    }

    string ShotName(int idx)
    {
        if (idx == QueueIndex && _aqOut != null) return $"preview-actionqueue-{_aqOut}.png";
        return _shotFiles[idx];
    }

    void SaveShot(int idx)
    {
        if (idx < 0 || idx >= _shotFiles.Length) return;
        Image? img = GetViewport().GetTexture().GetImage();
        if (img == null) return;
        string dir = ProjectSettings.GlobalizePath("res://shots");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        string path = dir + "/" + ShotName(idx);
        Error err = img.SavePng(path);
        if (err != Error.Ok) GD.PrintErr("screenshot failed: " + path + " (" + err + ")");
        else GD.Print("saved " + path);
    }

    static void FitWindowToScreen()
    {
        // 交互运行时把窗口按 1300x1000 设计稿等比放大到屏幕可用区域并居中；
        // project.godot 的 canvas_items + keep 让整张画布随窗口等比缩放（窗口、字号、顶部栏一起放大），
        // 手动拖动窗口大小也会保持该比例。--shots 走独立分支不缩放，保证截图固定 1300x1000。
        int screen = DisplayServer.WindowGetCurrentScreen();
        Rect2I usable = DisplayServer.ScreenGetUsableRect(screen);
        if (usable.Size.X <= 0 || usable.Size.Y <= 0) return;
        const int baseW = 1300, baseH = 1000;
        float hidpi = DisplayServer.ScreenGetScale(screen);
        if (hidpi <= 0) hidpi = 1f;
        int sideMargin = (int)(12 * hidpi);
        // 预留 macOS 标题栏（约 32pt）和上下边距。
        int chrome = (int)((32 + 16) * hidpi);
        int availW = usable.Size.X - sideMargin * 2;
        int availH = usable.Size.Y - chrome;
        float scale = Math.Min(availW / (float)baseW, availH / (float)baseH);
        if (scale <= 0) return;
        // 上限 2 倍物理像素（Retina 上即 100% 逻辑尺寸），避免大屏上字号被过度放大。
        scale = Math.Min(scale, 2f);
        Vector2I size = new((int)(baseW * scale), (int)(baseH * scale));
        DisplayServer.WindowSetSize(size);
        DisplayServer.WindowSetPosition(usable.Position + (usable.Size - size) / 2);
    }

    void FitQueue()
    {
        var layer = _layers[QueueIndex];
        if (layer == null || _queue == null || !GodotObject.IsInstanceValid(_queue.Panel)) return;
        _queueHolder ??= _queue.Panel.GetParent<Control>();
        if (_queueHolder == null || !GodotObject.IsInstanceValid(_queueHolder)) return;
        Vector2 area = GetViewport().GetVisibleRect().Size;
        Vector2 size = _queue.Panel.Size;
        if (size.X <= 0 || size.Y <= 0) return;
        const float padX = 24f, padTop = 48f, padBottom = 20f;
        float scale = Math.Min(1f, Math.Min((area.X - padX * 2) / size.X, (area.Y - padTop - padBottom) / size.Y));
        if (scale <= 0) return;
        // Scale only the holder (panel + grips), never the layer: its full-screen shade must stay full-screen.
        // The mod's own Place() keeps working in unscaled holder coordinates; we only move the holder frame.
        _queueHolder.Scale = new Vector2(scale, scale);
        Vector2 shown = size * scale;
        Vector2 target = new(Math.Max(padX, (area.X - shown.X) / 2f), padTop + Math.Max(0, (area.Y - padTop - padBottom - shown.Y) / 2f));
        _queueHolder.Position = target - _queue.Panel.Position * scale;
    }

    void ResetQueueFrame()
    {
        if (_queueHolder == null || !GodotObject.IsInstanceValid(_queueHolder)) return;
        _queueHolder.Scale = Vector2.One;
        _queueHolder.Position = Vector2.Zero;
    }

    static void StyleButton(Button btn)
    {
        StyleBoxFlat Make(Color bg, Color border)
        {
            return new StyleBoxFlat
            {
                BgColor = bg,
                BorderColor = border,
                BorderWidthLeft = 1,
                BorderWidthTop = 1,
                BorderWidthRight = 1,
                BorderWidthBottom = 1,
                CornerRadiusTopLeft = 5,
                CornerRadiusTopRight = 5,
                CornerRadiusBottomLeft = 5,
                CornerRadiusBottomRight = 5,
                ContentMarginLeft = 11,
                ContentMarginRight = 11,
                ContentMarginTop = 5,
                ContentMarginBottom = 5,
            };
        }
        var idle = Make(new Color(0.106f, 0.118f, 0.141f), new Color(0.165f, 0.176f, 0.204f));
        var hover = Make(new Color(0.137f, 0.153f, 0.184f), new Color(0.30f, 0.32f, 0.36f));
        var pressed = Make(new Color(0.169f, 0.135f, 0.078f), new Color(0.78f, 0.61f, 0.25f));
        btn.AddThemeStyleboxOverride("normal", idle);
        btn.AddThemeStyleboxOverride("hover", hover);
        btn.AddThemeStyleboxOverride("pressed", pressed);
        btn.AddThemeStyleboxOverride("hover_pressed", pressed);
        btn.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        btn.AddThemeColorOverride("font_color", new Color(0.78f, 0.80f, 0.83f));
        btn.AddThemeColorOverride("font_hover_color", new Color(0.93f, 0.94f, 0.95f));
        btn.AddThemeColorOverride("font_pressed_color", new Color(0.91f, 0.72f, 0.35f));
        btn.AddThemeColorOverride("font_hover_pressed_color", new Color(0.91f, 0.72f, 0.35f));
    }

    void ShowWindow(int idx)
    {
        int previous = _index;
        _index = Math.Clamp(idx, 0, _layers.Length - 1);
        if (previous == QueueIndex && _index != QueueIndex) ResetQueueFrame();
        for (int i = 0; i < _layers.Length; i++)
        {
            CanvasLayer? layer = _layers[i];
            if (layer != null && GodotObject.IsInstanceValid(layer)) layer.Visible = i == _index;
        }
        for (int i = 0; i < _tabs.Count; i++) _tabs[i].ButtonPressed = i == _index;
        if (_index == QueueIndex) FitQueue();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey key || !key.Pressed || key.Echo) return;
        // 模组管理正在等待新快捷键时，按键归菜单（与游戏里一致），不切换预览标签。
        if (Hotkeys.Capturing != null) return;
        int next = -1;
        if (key.Keycode == Key.Tab || key.Keycode == Key.Right)
            next = (_index + 1) % _names.Length;
        else if (key.Keycode == Key.Left)
            next = (_index - 1 + _names.Length) % _names.Length;
        else if (key.Keycode >= Key.Key1 && key.Keycode <= Key.Key9)
        {
            int wanted = (int)(key.Keycode - Key.Key1);
            if (wanted < _names.Length) next = wanted;
        }
        else if (key.Keycode == Key.F12)
        {
            SaveShot(_index);
            return;
        }
        else if (key.Keycode == Key.H && _bar != null)
        {
            _bar.Visible = !_bar.Visible;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (next >= 0)
        {
            ShowWindow(next);
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        _frames++;
        _hotkeysFrame?.Invoke(null, new object[] { GetTree() });
        if (_layers.Any(l => l == null) && _layerRetries <= 10) CollectLayers();
        if (_index == QueueIndex && _layers[QueueIndex] != null && _layers[QueueIndex]!.Visible) FitQueue();

        if (_shots)
        {
            // 8 frames to lay out after a switch, then grab the viewport; 12 frames per window.
            int slot = _frames - 8;
            if (slot >= 0 && slot % 12 == 0)
            {
                int step = slot / 12;
                if (step < _shotOrder.Length) ShowWindow(_shotOrder[step]);
                else if (step == _shotOrder.Length) GetTree().Quit();
            }
            else if (slot > 0 && slot % 12 == 4)
            {
                int step = slot / 12;
                if (step < _shotOrder.Length)
                {
                    int window = _shotOrder[step];
                    if (window == QueueIndex) FitQueue();
                    SaveShot(window);
                }
            }
        }
    }
}
