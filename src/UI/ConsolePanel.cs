using System;
using System.Linq;
using Godot;
using Lattice.Core.Events;
using Lattice.Core.Hosting;

namespace GameLatticeExample.UI;

/// <summary>
/// The playground's window into the event bus and framework log. Events are the
/// only cross-system fan-out in Game Lattice (death → loot, weather → senses),
/// so watching this feed *is* watching the architecture work.
/// </summary>
public partial class ConsolePanel : VBoxContainer
{
    private const int MaxLines = 400;

    private RichTextLabel _output = null!;
    private CheckBox _showEvents = null!;
    private CheckBox _showDebug = null!;
    private IDisposable? _subscription;
    private int _lineCount;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 4);

        _showEvents = new CheckBox { Text = "Event bus", ButtonPressed = true };
        _showDebug = new CheckBox { Text = "Debug logs", ButtonPressed = false };
        var clear = Ui.ActionButton("Clear", () =>
        {
            _output.Clear();
            _lineCount = 0;
        });
        var header = Ui.Row(Ui.Heading("Console", 14, Ui.TextDim), _showEvents, _showDebug, clear);
        AddChild(header);

        _output = new RichTextLabel
        {
            BbcodeEnabled = true,
            ScrollFollowing = true,
            SelectionEnabled = true,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        _output.AddThemeFontSizeOverride("normal_font_size", 13);
        _output.AddThemeFontSizeOverride("mono_font_size", 13);
        var panel = Ui.Card(new Color("12141a"));
        panel.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        panel.AddChild(_output);
        AddChild(panel);

        var runtime = LatticeRuntime.Instance;
        runtime.LogEmitted += OnLog;
        runtime.SessionRebuilt += Resubscribe;
        Resubscribe();
    }

    private void Resubscribe()
    {
        _subscription?.Dispose();
        _subscription = LatticeRuntime.Instance.Session.Events.Subscribe("*", OnEvent);
    }

    private void OnLog(LogLevel level, string message)
    {
        if (level == LogLevel.Error)
        {
            Append(Ui.Colored($"ERROR {Ui.EscapeBb(message)}", Ui.Error));
        }
        else if (level == LogLevel.Warning)
        {
            Append(Ui.Colored($"WARN  {Ui.EscapeBb(message)}", Ui.TryIt));
        }
        else if (level >= LogLevel.Info || _showDebug.ButtonPressed)
        {
            Append(Ui.Dim(Ui.EscapeBb(message)));
        }
    }

    private void OnEvent(GameEvent evt)
    {
        if (!_showEvents.ButtonPressed)
        {
            return;
        }

        // MinuteTick fires twice a real second and would bury everything else
        // (hot reloads, quest steps); treat it as debug-tier noise.
        if (evt.Topic == "Time.MinuteTick" && !_showDebug.ButtonPressed)
        {
            return;
        }

        var payload = string.Join(", ", evt.Payload.Select(p => $"{p.Key}={p.Value}"));
        Append($"{Ui.Dim($"[{evt.Tick}]")} {Ui.Colored(evt.Topic, Ui.Success)} {Ui.Dim(Ui.EscapeBb($"{{{payload}}}"))}");
    }

    private void Append(string bbcode)
    {
        if (_lineCount >= MaxLines)
        {
            _output.Clear();
            _lineCount = 0;
        }

        _output.AppendText(bbcode + "\n");
        _lineCount++;
    }
}
