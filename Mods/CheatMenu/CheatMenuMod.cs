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
        GuaranteedSuccess.Tick();       // keeps the 必定成功 checks pinned to 100% while those toggles are on

        // Notice a character being opened (or closed) a few times per second.
        if (++_frame % 20 == 0)
        {
            Game? game = GameAccess.CurrentGame;
            if (game is { IsSaveLoaded: true })
            {
                Engine.Bind(game);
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
        _menu ??= new Menu(_ctx.Tree);
        _menu.Show(game);
    }
}
