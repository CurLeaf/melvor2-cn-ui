using Godot;

namespace DebugMenuMod;

/// <summary>
/// Translates the user-visible texts of the game's hidden DebugPopup while Chinese is active. Only exact texts
/// from the scene are changed (see Lang.Zh); Godot node names, item/entity names and data stay untouched.
/// </summary>
static class DebugPopupText
{
    public static void Apply(Window menu)
    {
        if (!Lang.IsChinese) return;
        try
        {
            menu.Theme = Lang.ThemeFor(menu.Theme);
            ApplyNode(menu);
        }
        catch { }
    }

    static void ApplyNode(Node node)
    {
        switch (node)
        {
            case Label label:
                label.Text = Lang.T(label.Text);
                break;
            case OptionButton option:
                for (int i = 0; i < option.ItemCount; i++)
                {
                    string itemText = option.GetItemText(i);
                    string translated = Lang.T(itemText);
                    if (!ReferenceEquals(itemText, translated) && itemText != translated)
                        option.SetItemText(i, translated);
                }
                break;
            case Button button:
                button.Text = Lang.T(button.Text);
                break;
            case LineEdit edit:
                edit.PlaceholderText = Lang.T(edit.PlaceholderText);
                break;
            case TextEdit edit:
                edit.PlaceholderText = Lang.T(edit.PlaceholderText);
                break;
        }
        foreach (Node child in node.GetChildren())
            ApplyNode(child);
    }
}
