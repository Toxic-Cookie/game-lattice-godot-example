using System;
using Godot;

namespace GameLatticeExample.UI;

/// <summary>Shared palette and small factory helpers so lesson panels stay declarative.</summary>
public static class Ui
{
    public static readonly Color Bg = new("16181d");
    public static readonly Color Panel = new("1d2026");
    public static readonly Color PanelLight = new("262a32");
    public static readonly Color Accent = new("4fc3f7");
    public static readonly Color TryIt = new("ffb74d");
    public static readonly Color Success = new("81c784");
    public static readonly Color Error = new("e57373");
    public static readonly Color TextDim = new("9aa3ad");

    public static Label Heading(string text, int size = 24, Color? color = null)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        if (color is { } c)
        {
            label.AddThemeColorOverride("font_color", c);
        }

        return label;
    }

    /// <summary>Wrapping rich-text paragraph; BBCode enabled ([b], [code], [color=...]).</summary>
    public static RichTextLabel Para(string bbcode, int size = 15)
    {
        var label = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            Text = bbcode,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SelectionEnabled = true,
        };
        label.AddThemeFontSizeOverride("normal_font_size", size);
        label.AddThemeFontSizeOverride("bold_font_size", size);
        label.AddThemeFontSizeOverride("italics_font_size", size);
        label.AddThemeFontSizeOverride("mono_font_size", size - 1);
        return label;
    }

    /// <summary>A live value readout the lesson refreshes every frame.</summary>
    public static RichTextLabel Live(int size = 15) => Para("", size);

    /// <summary>Rounded panel with content margins; the building block of every card.</summary>
    public static PanelContainer Card(Color? bg = null)
    {
        var style = new StyleBoxFlat { BgColor = bg ?? Panel };
        style.SetCornerRadiusAll(8);
        style.SetContentMarginAll(12);
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", style);
        return panel;
    }

    /// <summary>Amber hands-on callout: every lesson tells the user to *do* something.</summary>
    public static PanelContainer TryItBox(string bbcode)
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color("2b2419"),
            BorderColor = TryIt,
            BorderWidthLeft = 3,
        };
        style.SetCornerRadiusAll(8);
        style.SetContentMarginAll(12);
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", style);
        var box = new VBoxContainer();
        box.AddChild(Heading("TRY IT", 13, TryIt));
        box.AddChild(Para(bbcode));
        panel.AddChild(box);
        return panel;
    }

    /// <summary>Monospace block for JSON / formula snippets.</summary>
    public static PanelContainer CodeBlock(string code)
    {
        var panel = Card(new Color("12141a"));
        panel.AddChild(Para($"[code]{EscapeBb(code)}[/code]", 14));
        return panel;
    }

    /// <summary>Escape '[' so literal JSON arrays survive BBCode parsing.</summary>
    public static string EscapeBb(string text) => text.Replace("[", "[lb]");

    public static Button ActionButton(string text, Action onPressed)
    {
        var button = new Button { Text = text };
        button.Pressed += () => onPressed();
        return button;
    }

    public static HBoxContainer Row(params Control[] children)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        foreach (var child in children)
        {
            row.AddChild(child);
        }

        return row;
    }

    public static Control Spacer(int height = 4) => new() { CustomMinimumSize = new Vector2(0, height) };

    public static string Colored(string text, Color color) => $"[color=#{color.ToHtml(false)}]{text}[/color]";

    public static string Dim(string text) => Colored(text, TextDim);
}
