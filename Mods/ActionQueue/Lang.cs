using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ActionQueue;

/// <summary>
/// The queue's words, always Simplified Chinese. Every text in the code has a stable id, for example
/// <c>Lang.T("state.paused")</c>; the Chinese text lives in <c>lang/zh-CN.json</c> next to the mod. There is no
/// English fallback: a missing entry is reported once in the log and shown as a neutral placeholder instead. The
/// game's own names (items, skills, monsters) stay as the game writes them.
///
/// Texts with numbers or names in them are whole sentences with named places: <c>"until {amount:N0} {item} in the bank"</c>,
/// so the Chinese text can put the words in its own order.
///
/// The lookup never calls Godot, so the queue's offline thread can use it too.
/// </summary>
public static class Lang
{
    public const string Code = "zh-CN";
    public const string MissingText = "（缺少文案）";

    static readonly CultureInfo Culture = CreateCulture();
    static readonly Dictionary<string, string> s_text = new(StringComparer.Ordinal);
    static readonly ConcurrentDictionary<string, bool> s_told = new(StringComparer.Ordinal);

    /// <summary>The mod's folder (set when the mod loads).</summary>
    public static string Dir = "";

    static CultureInfo CreateCulture()
    {
        try { return CultureInfo.GetCultureInfo(Code); }
        catch (Exception) { return CultureInfo.InvariantCulture; }
    }

    // ---------------------------------------------------------------- lookups

    /// <summary>The Chinese text for an id, or a neutral placeholder when the entry is missing.</summary>
    public static string T(string id)
    {
        if (s_text.TryGetValue(id, out string? text) && text.Length > 0) return text;
        Tell($"\"{id}\": 缺少文案");
        return MissingText;
    }

    /// <summary>A text with named places filled: <c>F("goal.item", ("amount", 50), ("item", "Oak Logs"))</c>.</summary>
    public static string F(string id, params (string Name, object? Value)[] args)
    {
        string text = T(id);
        if (ReferenceEquals(text, MissingText)) return text;
        try { return Fill(text, args); }
        catch (FormatException)
        {
            Tell($"\"{id}\": 占位符格式无法填充");
            return MissingText;
        }
    }

    /// <summary>The Chinese text for a sentence whose wording used to depend on a number. Chinese has one form.</summary>
    public static string P(string id, double count, params (string Name, object? Value)[] args)
    {
        string text = T(id);
        if (ReferenceEquals(text, MissingText)) return text;
        var all = new (string Name, object? Value)[args.Length + 1];
        all[0] = ("count", count);
        Array.Copy(args, 0, all, 1, args.Length);
        try { return Fill(text, all); }
        catch (FormatException)
        {
            Tell($"\"{id}\": 占位符格式无法填充");
            return MissingText;
        }
    }

    /// <summary>A number in the Chinese locale ("1,234"); "N0" unless another format is given.</summary>
    public static string N(double value, string format = "N0") => value.ToString(format, Culture);

    static readonly Regex Place = new(@"\{([A-Za-z_][A-Za-z0-9_]*|\d+)(:[^{}]*)?\}", RegexOptions.CultureInvariant);

    static string Fill(string text, (string Name, object? Value)[] args)
    {
        if (args.Length == 0 || text.IndexOf('{') < 0) return text;
        return Place.Replace(text, m =>
        {
            string name = m.Groups[1].Value;
            foreach ((string Name, object? Value) a in args)
            {
                if (a.Name != name) continue;
                string format = m.Groups[2].Success ? m.Groups[2].Value[1..] : "";
                return a.Value switch
                {
                    null => "",
                    double d when format == "" => d.ToString(d == Math.Floor(d) ? "N0" : "0.#", Culture),
                    IFormattable f => f.ToString(format == "" ? null : format, Culture),
                    _ => a.Value.ToString() ?? "",
                };
            }
            return m.Value;
        });
    }

    static void Tell(string what)
    {
        if (!s_told.TryAdd(what, true)) return;
        try { Queue.Log?.Invoke("动作队列文案：" + what); } catch { }
    }

    // ---------------------------------------------------------------- loading

    /// <summary>Loads the fixed Simplified Chinese pack from lang/zh-CN.json next to the mod.</summary>
    public static void Load()
    {
        s_text.Clear();
        s_told.Clear();
        string file = Path.Combine(Dir, "lang", Code + ".json");
        if (!File.Exists(file)) { Tell($"{Code}.json 不存在，界面不会显示英文回退文本"); return; }
        try
        {
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(file, Encoding.UTF8),
                new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                Tell($"{Code}.json 不是对象格式");
                return;
            }
            foreach (JsonProperty entry in doc.RootElement.EnumerateObject())
            {
                if (entry.Name.StartsWith('_')) continue;
                if (entry.Value.ValueKind == JsonValueKind.String)
                {
                    if (entry.Value.GetString() is { Length: > 0 } text) s_text[entry.Name] = text;
                }
                else if (entry.Value.ValueKind == JsonValueKind.Object)
                {
                    // Chinese has a single plural form; the translator files use "other".
                    if (entry.Value.TryGetProperty("other", out JsonElement other) && other.ValueKind == JsonValueKind.String
                        && other.GetString() is { Length: > 0 } text) s_text[entry.Name] = text;
                }
            }
        }
        catch (Exception e)
        {
            Tell($"{Code}.json 无法读取：{(e is JsonException ? "不是有效的 JSON：" + e.Message : e.Message)}");
        }
    }

    /// <summary>Adds CJK fallback fonts to the queue's theme.</summary>
    public static Godot.Theme ThemeFor(Godot.Theme theme)
    {
        try
        {
            string[] fonts = { "Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Noto Sans SC", "WenQuanYi Micro Hei", "Source Han Sans SC", "SimHei" };
            Godot.Font? game = Godot.ThemeDB.GetProjectTheme()?.DefaultFont ?? Godot.ThemeDB.FallbackFont;
            var system = new Godot.SystemFont { FontNames = fonts };
            var font = new Godot.FontVariation { BaseFont = game, Fallbacks = new Godot.Collections.Array<Godot.Font> { system } };
            var copy = (Godot.Theme)theme.Duplicate();
            copy.DefaultFont = font;
            return copy;
        }
        catch { return theme; }
    }
}
