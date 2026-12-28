using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game.Ui;

/// <summary>Raderna som har sagts, med namnet i spelarens färg, och fältet att skriva i. Används i lobbyn och i matchen (ChatBox).</summary>
public partial class ChatLog : VBoxContainer
{
    private readonly RichTextLabel _lines = new()
    {
        BbcodeEnabled = true, ScrollFollowing = true, FitContent = false, SizeFlagsVertical = SizeFlags.ExpandFill, SelectionEnabled = true,
        FocusMode = FocusModeEnum.None,
    };
    private Talk _talk = null!;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 6);
        Dress(_lines);
        AddChild(_lines);
        _talk = NetGame.Talk;
        foreach (var line in _talk.Lines) Add(line);
        _talk.Added += Add;
    }

    public override void _ExitTree() => _talk.Added -= Add;

    private void Add(Talk.Line line)
    {
        if (_lines.GetParsedText().Length > 0) _lines.Newline();
        _lines.AppendText(Marked(line));
    }

    /// <summary>Det de andra skriver ska gå att läsa i farten.</summary>
    public const int LineSize = Style.TextSize;

    public static void Dress(RichTextLabel label)
    {
        label.AddThemeFontSizeOverride("normal_font_size", LineSize);
        label.AddThemeFontSizeOverride("bold_font_size", LineSize);
        label.AddThemeColorOverride("default_color", Style.Ink);
        label.AddThemeConstantOverride("line_separation", 2);
    }

    /// <summary>Raden med färger. Det någon har skrivit får inte styra hur det ser ut.</summary>
    public static string Marked(Talk.Line line)
    {
        static string Plain(string text) => text.Replace("[", "[lb]");
        if (line.Name == "") return $"[color=#{Style.Faded.ToHtml(false)}]{Plain(line.Text)}[/color]";
        var color = line.Color >= 0 ? Readable(Paint.Palette[line.Color % Paint.Palette.Length]) : Style.Ink;
        return $"[color=#{color.ToHtml(false)}]{Plain(line.Name)}[/color]{(line.To != "" ? $" [color=#{Style.Faded.ToHtml(false)}]till {line.To}[/color]" : "")}: {Plain(line.Text)}";
    }

    /// <summary>Färgen som text på papper: den gula måste vara mycket mörkare än den röda.</summary>
    private static Color Readable(Color color) => color.Darkened(Mathf.Max(0.12f, (color.Luminance - 0.17f) * 1.35f));

    /// <summary>Fältet att skriva i. Enter skickar och tömmer.</summary>
    public static LineEdit Field(string hint, Action<string> send)
    {
        var field = new LineEdit { PlaceholderText = hint, MaxLength = Hallonkriget.Net.NetCodec.MaxTextLength, CustomMinimumSize = new Vector2(0, 34), KeepEditingOnTextSubmit = true };
        field.TextSubmitted += text =>
        {
            field.Clear();
            send(text);
        };
        return field;
    }
}
