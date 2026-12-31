using Godot;
using OneStyle;
using System;

public partial class Preview : Node
{
    ClassWindow? _window;
    int _frames;

    public override void _Ready()
    {
        // 游戏内为中文环境；独立预览显式设为 zh_CN，保证文案与游戏内一致
        TranslationServer.SetLocale("zh_CN");
        Localize.SetLocale("zh_CN");
        CallDeferred(nameof(OpenWindow));
    }

    void OpenWindow()
    {
        try
        {
            string modDir = ProjectSettings.GlobalizePath("../../Mods/OneStyle");
            // 与 OneStyleMod.OnLoad 相同的只读数据初始化，确保下拉框/精英/词缀等与游戏内一致
            Elites.LoadInfo(modDir);
            Tuning.Dir = modDir;
            Tuning.Load();
            RareItems.Dir = modDir;
            _window = new ClassWindow(GetTree());
            _window.Show();
            GD.Print("OneStyle window created");
        }
        catch (Exception e)
        {
            GD.PrintErr(e);
        }
    }

    public override void _Process(double delta)
    {
        if (_window == null) return;
        _frames++;
        if (_frames == 5)
        {
            GetViewport().GetTexture().GetImage().SavePng("res://preview-class.png");
            _window.ShowPage(true);
        }
        else if (_frames == 10)
        {
            GetViewport().GetTexture().GetImage().SavePng("res://preview-elites.png");
            _window.ShowSettings();
        }
        else if (_frames == 15)
        {
            GetViewport().GetTexture().GetImage().SavePng("res://preview-settings.png");
            _window.Show();
        }
    }
}
