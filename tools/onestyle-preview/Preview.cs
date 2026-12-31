using System;
using System.Collections.Generic;
using Godot;
using OneStyle;
using ActionQueue;
using BulkSell;
using CheatMenu;
using Multitask;
using MelvorModLoader;

public partial class Preview : Node
{
    readonly string[] _names = { "OneStyle", "ActionQueue", "BulkSell", "CheatMenu", "Multitask", "Mods", "Facelift" };
    readonly List<CanvasLayer> _layers = new();
    int _index;
    int _frames;

    public override void _Ready()
    {
        TranslationServer.SetLocale("zh_CN");
        Localize.SetLocale("zh_CN");
        CallDeferred(nameof(OpenWindows));
    }

    void OpenWindows()
    {
        try
        {
            string modDir = ProjectSettings.GlobalizePath("../../Mods/OneStyle");
            Elites.LoadInfo(modDir);
            Tuning.Dir = modDir;
            Tuning.Load();

            var one = new ClassWindow(GetTree());
            one.Show();
            _layers.Add(GetTree().Root.GetNode<CanvasLayer>("OneStyle"));
            var q = new QueueWindow(GetTree());
            var qLayer = GetTree().Root.GetNode<CanvasLayer>("ActionQueue");
            _layers.Add(qLayer);
            // ActionQueue 的 Place() 依赖根视口尺寸：手动居中
            qLayer.Visible = true;

            CallDeferred(nameof(CenterQueue));
            var b = new BulkSell.Window(GetTree());
            _layers.Add(GetTree().Root.GetNode<CanvasLayer>("BulkSell"));
            var c = new Menu(GetTree());
            _layers.Add(GetTree().Root.GetNode<CanvasLayer>("CheatMenu"));
            var m = new SlotWindow(GetTree());
            _layers.Add(GetTree().Root.GetNode<CanvasLayer>("Multitask"));
            _layers.Add(GetTree().Root.GetNodeOrNull<CanvasLayer>("MelvorModLoaderMods") ?? new CanvasLayer());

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
                    add.Invoke(null, new object[] { "ActionQueue", "Action Queue", (Action)(() => { }), Kc(Godot.Key.F6) });
                    add.Invoke(null, new object[] { "CheatMenu", "Cheat Menu", (Action)(() => { }), Kc(Godot.Key.F8) });
                    add.Invoke(null, new object[] { "Multitask", "Multitask", (Action)(() => { }), Kc(Godot.Key.F5) });
                    add.Invoke(null, new object[] { "BulkSell", "Bulk Sell", (Action)(() => { }), Kc(Godot.Key.F7) });
                    add.Invoke(null, new object[] { "PhoneScreen", "Phone Screen", (Action)(() => { }), Kc(Godot.Key.F2) });
                }
                Hotkeys.ToggleMenu();
                GD.Print("menu opened");
            }
            catch (Exception ex) { GD.PrintErr("menu: " + ex); }

            // Facelift 开关窗口（internal，用反射实例化）
            try
            {
                var fac = typeof(OneStyle.ClassWindow).Assembly; // unrelated; use loaded assembly
                var flAsm = System.Reflection.Assembly.Load("Facelift");
                var facMod = flAsm.GetType("Facelift.FaceliftMod")!;
                var flMod = System.Activator.CreateInstance(facMod)!;
                // 不调用 Set：Save() 依赖 _settingsPath（游戏上下文）；直接显示默认设置窗口
                _ = facMod.GetProperty("Settings")!.GetValue(flMod);
                var restylerType = flAsm.GetType("Facelift.Restyler")!;
                var restyler = System.Activator.CreateInstance(restylerType, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, new object[] { (Action<string>)(_ => { }) }, null)!;
                facMod.GetField("_look", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(flMod, restyler);
                var swType = flAsm.GetType("Facelift.SettingsWindow")!;
                var sw = System.Activator.CreateInstance(swType, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, new object[] { flMod }, null)!;
                var toggle = swType.GetMethod("Toggle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)!;
                toggle.Invoke(sw, new object[] { GetTree() });
                var flLayer = GetTree().Root.GetNodeOrNull<CanvasLayer>("Facelift");
                if (flLayer != null) _layers.Add(flLayer);
                GD.Print("facelift window opened");
            }
            catch (Exception ex) { GD.PrintErr("facelift: " + ex); }

            // 顶部切换栏：点击或按 Tab 切换窗口
            var bar = new CanvasLayer { Layer = 300 };
            GetTree().Root.AddChild(bar);
            var hb = new HBoxContainer();
            hb.Position = new Vector2(12, 8);
            bar.AddChild(hb);
            for (int i = 0; i < _names.Length; i++)
            {
                int idx = i;
                var btn = new Button { Text = _names[i] };
                btn.Pressed += () => ShowWindow(idx);
                hb.AddChild(btn);
            }
            CallDeferred(nameof(AddMenuLayer));
            ShowWindow(0);
            GD.Print("windows created");
        }
        catch (Exception e) { GD.PrintErr(e); }
    }

    void AddMenuLayer()
    {
        var menuLayer = GetTree().Root.GetNodeOrNull<CanvasLayer>("MelvorModLoaderMods");
        if (menuLayer != null && _layers.Count == 6 && _layers[5] != menuLayer) { _layers[5] = menuLayer; }
    }

    void CenterQueue()
    {
        // ActionQueue 面板在空数据时最小宽度较大，按视口缩放并居中
        var layer = _layers[1];
        foreach (Node n in layer.GetChildren())
        {
            if (n is not Control host) continue;
            foreach (Node c in host.GetChildren())
            {
                if (c is Control panel)
                {
                    Vector2 sz = panel.Size;
                    float scale = Math.Min(1f, 1250f / Math.Max(1f, sz.X));
                    layer.Scale = new Vector2(scale, scale);
                    panel.PivotOffset = Vector2.Zero;
                    panel.Scale = Vector2.One;
                    panel.Position = new Vector2(25 / scale, 50 / scale);
                    return;
                }
            }
        }
    }

    void HideModsMenu()
    {
        if (_layers.Count > 5 && _layers[5] != null) _layers[5].Visible = false;
    }

    void ShowWindow(int idx)
    {
        _index = Math.Clamp(idx, 0, _layers.Count - 1);
        for (int i = 0; i < _layers.Count; i++) _layers[i].Visible = i == _index;
    }

    public override void _Process(double delta)
    {
        _frames++;
        if (_frames == 5) GetViewport().GetTexture().GetImage().SavePng("res://preview-class.png");
        if (_frames == 10) { ShowWindow(1); CenterQueue(); }
        if (_frames == 15) { CenterQueue(); GetViewport().GetTexture().GetImage().SavePng("res://preview-actionqueue.png"); }
        if (_frames == 20) { ShowWindow(2); }
        if (_frames == 25) GetViewport().GetTexture().GetImage().SavePng("res://preview-bulksell.png");
        if (_frames == 30) { ShowWindow(3); }
        if (_frames == 35) GetViewport().GetTexture().GetImage().SavePng("res://preview-cheatmenu.png");
        if (_frames == 40) { ShowWindow(4); }
        if (_frames == 45) GetViewport().GetTexture().GetImage().SavePng("res://preview-multitask.png");
        if (_frames == 50) { ShowWindow(5); }
        if (_frames == 55) GetViewport().GetTexture().GetImage().SavePng("res://preview-mods.png");
        if (_frames == 60) { ShowWindow(6); HideModsMenu(); }
        if (_frames == 65) GetViewport().GetTexture().GetImage().SavePng("res://preview-facelift.png");
        if (_frames == 70) ShowWindow(0);
    }
}
