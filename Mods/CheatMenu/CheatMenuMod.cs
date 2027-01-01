using GamesByMalcs.Melvor2;
using Godot;
using MelvorModLoader;

namespace CheatMenu;

/// <summary>
/// F8 (or the loader's Mods menu) opens a menu of cheats and tuning options for the open character.
/// Values are remembered per character (settings.json) and never written into the save file.
/// </summary>
public class CheatMenuMod : IMod
{
    public static CheatMenuMod? Instance { get; private set; }

    ModContext _ctx = null!;
    Menu? _menu;
    int _frame;

    public Menu? Menu => _menu;
    internal WindowKey Key { get; private set; } = null!;
    /// <summary>For tests: the key shown for the menu ("F8", or "" when switched off).</summary>
    public string KeyLabel => Key.Label;

    public void OnLoad(ModContext ctx)
    {
        Instance = this;
        _ctx = ctx;
        Settings.Dir = ctx.Directory;
        Lang.Dir = ctx.Directory;
        PickListText.T = Lang.T;
        Engine.Log = ctx.Log;
        Crops.Log = ctx.Log;
        Key = new WindowKey(ctx, "Cheat Menu", ToggleMenu, Godot.Key.F8);
        ctx.Frame += Tick;
        // A character is opened: the game adds its screen, then works out the time it was closed, on its own
        // thread. Bind right here, so the settings (infinite ammo, say) count for that time as well.
        ctx.Tree.NodeAdded += node =>
        {
            if (node is not GamesByMalcs.Melvor2.GameMenus.GameView) return;
            try
            {
                if (GameAccess.CurrentGame is { IsSaveLoaded: true } game) Engine.Bind(game);
            }
            catch (System.Exception e) { ctx.Log("无法提前应用设置：" + e.Message); }
        };
        GameSpeed.Tree = ctx.Tree;
        ctx.Tree.PhysicsFrame += GameSpeed.OnPhysicsFrame;
        ctx.Log($"已就绪。打开角色后按 {Key.Spoken} 打开修改器菜单。");
    }

    void Tick()
    {
        if (_ctx.Tree.Paused) return;   // the game is computing offline progress on its own thread: hands off
        Engine.Guard();                 // costs nothing unless the game changed an action time

        // Notice a character being opened (or closed) a few times per second.
        if (++_frame % 20 == 0)
        {
            Game? game = GameAccess.CurrentGame;
            if (game is { IsSaveLoaded: true })
            {
                Engine.Bind(game);
                SlayerLength.Check(game);
                Settings.Flush();                               // writes settings.json only if something changed
                if (_frame % 60 == 0) AutoSell.RunOnce(game);   // about once a second
            }
            else if (game == null && _menu is { Visible: true }) _menu.Hide();
        }

        Key.Poll();
    }

    public void ToggleMenu()
    {
        if (_menu is { Visible: true }) { _menu.Hide(); return; }
        Game? game = GameAccess.CurrentGame;
        if (game is not { IsSaveLoaded: true })
        {
            _ctx.Log("修改器菜单：请先打开一个角色（主菜单中无法使用）。");
            return;
        }
        Engine.Bind(game);
        // (the window is fixed to Simplified Chinese; this guard is kept for any old menu built before a rebuild)
        if (_menu != null && _menu.BuiltIn != Lang.Active) { _menu.Dispose(); _menu = null; }
        _menu ??= NewMenu();
        _menu.Show(game);
    }

    Menu NewMenu()
    {
        var menu = new Menu(_ctx.Tree);
        menu.LanguageChosen += SetLanguage;
        return menu;
    }

    /// <summary>Kept for compatibility: the window always stays in Simplified Chinese.</summary>
    public void SetLanguage(string code)
    {
        Lang.Set(code);
        if (_menu == null) return;
        bool open = _menu.Visible;
        int page = _menu.CurrentPage;
        _menu.Dispose();
        _menu = NewMenu();
        if (open && GameAccess.CurrentGame is { IsSaveLoaded: true } game)
        {
            _menu.Show(game);
            _menu.ShowPage(page);
        }
        _ctx.Log($"界面语言固定为简体中文（已忽略语言切换请求：{code}）。");
    }
}
