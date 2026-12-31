using Godot;
using OneStyle;

public partial class Preview : Node
{
    ClassWindow? _window;
    int _frames;

    public override void _Ready()
    {
        CallDeferred(nameof(OpenWindow));
    }

    void OpenWindow()
    {
        try
        {
            _window = new ClassWindow(GetTree());
            _window.Show();
            GD.Print("OneStyle window created");
        }
        catch (System.Exception e)
        {
            GD.PrintErr(e);
            GetTree().Quit(1);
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
            // 常驻显示：程序坞入口打开后不自动退出；关闭窗口由用户操作
            _window.Show();
        }
    }
}
