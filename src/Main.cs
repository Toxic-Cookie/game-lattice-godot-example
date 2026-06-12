using System;
using System.Globalization;
using System.Linq;
using Godot;
using GameLatticeExample.Lessons;
using GameLatticeExample.UI;
using Lattice.Ai.Agents;
using Lattice.Core.Simulation;

namespace GameLatticeExample;

/// <summary>
/// The playground shell: a sidebar of lessons, the active lesson panel, the live
/// world map with an entity inspector, and the event-bus console. All UI is built
/// in code so the whole example reads top-to-bottom as C#.
/// </summary>
public partial class Main : Control
{
    private Lesson[] _lessons = null!;
    private Lesson? _active;
    private int _smokeFrames = -1;
    private int _smokeIndex;
    private VBoxContainer _lessonBody = null!;
    private ScrollContainer _lessonScroll = null!;
    private VBoxContainer _sidebarButtons = null!;
    private Label _status = null!;
    private WorldView _worldView = null!;
    private RichTextLabel _inspector = null!;

    public override void _Ready()
    {
        // The runtime must exist before any panel touches LatticeRuntime.Instance.
        var runtime = new LatticeRuntime { Name = "LatticeRuntime" };
        AddChild(runtime);

        SetAnchorsPreset(LayoutPreset.FullRect);
        var background = new ColorRect { Color = Ui.Bg };
        background.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(background);

        _lessons = CreateLessons();
        BuildLayout();
        runtime.SessionRebuilt += () => RefreshInspector(null);
        EnterLesson(_lessons[0]);

        // `godot --headless -- --smoke-test` cycles every lesson and quits; used by CI-style checks.
        if (System.Array.Exists(OS.GetCmdlineUserArgs(), a => a == "--smoke-test"))
        {
            _smokeFrames = 0;
        }
    }

    public override void _Process(double delta)
    {
        _active?.Tick();
        RefreshStatus();
        RefreshInspector(SelectedEntity());
        if (_smokeFrames >= 0)
        {
            SmokeTestStep();
        }
    }

    /// <summary>Headless self-test: hold each lesson for 45 frames, then move on.</summary>
    private void SmokeTestStep()
    {
        _smokeFrames++;
        if (_smokeFrames % 45 != 0)
        {
            return;
        }

        _smokeIndex++;
        if (_smokeIndex >= _lessons.Length)
        {
            GD.Print("[smoke] all lessons entered and ticked OK");
            GetTree().Quit();
            return;
        }

        GD.Print($"[smoke] entering lesson {_smokeIndex + 1}: {_lessons[_smokeIndex].Title}");
        EnterLesson(_lessons[_smokeIndex]);
    }

    private static Lesson[] CreateLessons() =>
    [
        new WelcomeLesson(),
        new LivingWorldLesson(),
        new ItemsLesson(),
        new FormulasLesson(),
        new QuestLesson(),
        new AiLesson(),
        new TimeWeatherLesson(),
        new SandboxLesson(),
        new SaveLoadLesson(),
    ];

    private void BuildLayout()
    {
        var rootBox = new VBoxContainer();
        rootBox.SetAnchorsPreset(LayoutPreset.FullRect);
        rootBox.AddThemeConstantOverride("separation", 0);
        AddChild(rootBox);

        rootBox.AddChild(BuildHeader());

        var split = new HSplitContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        rootBox.AddChild(split);

        split.AddChild(BuildSidebar());

        var right = new VSplitContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SplitOffsets = [520] };
        split.AddChild(right);

        var middle = new HSplitContainer { SizeFlagsVertical = SizeFlags.ExpandFill, SplitOffsets = [660] };
        right.AddChild(middle);

        _lessonScroll = new ScrollContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(480, 0),
        };
        _lessonBody = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _lessonBody.AddThemeConstantOverride("separation", 10);
        var lessonMargin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        lessonMargin.AddThemeConstantOverride("margin_left", 16);
        lessonMargin.AddThemeConstantOverride("margin_right", 16);
        lessonMargin.AddThemeConstantOverride("margin_top", 12);
        lessonMargin.AddThemeConstantOverride("margin_bottom", 16);
        lessonMargin.AddChild(_lessonBody);
        _lessonScroll.AddChild(lessonMargin);
        middle.AddChild(_lessonScroll);

        middle.AddChild(BuildWorldColumn());

        var console = new ConsolePanel
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, 120),
        };
        var consoleMargin = new MarginContainer();
        consoleMargin.AddThemeConstantOverride("margin_left", 8);
        consoleMargin.AddThemeConstantOverride("margin_right", 8);
        consoleMargin.AddThemeConstantOverride("margin_bottom", 8);
        consoleMargin.AddChild(console);
        right.AddChild(consoleMargin);
    }

    private Control BuildHeader()
    {
        var bar = Ui.Card(Ui.Panel);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        bar.AddChild(row);

        row.AddChild(Ui.Heading("Game Lattice Playground", 20, Ui.Accent));
        _status = new Label { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _status.AddThemeColorOverride("font_color", Ui.TextDim);
        _status.AddThemeFontSizeOverride("font_size", 14);
        row.AddChild(_status);

        row.AddChild(new Label { Text = "Speed:" });
        foreach (var (label, scale) in new (string, float)[] { ("Pause", 0f), ("1x", 1f), ("8x", 8f), ("60x", 60f) })
        {
            row.AddChild(Ui.ActionButton(label, () => LatticeRuntime.Instance.TimeScale = scale));
        }

        return bar;
    }

    private Control BuildSidebar()
    {
        var panel = Ui.Card(Ui.Panel);
        panel.CustomMinimumSize = new Vector2(250, 0);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        panel.AddChild(box);

        box.AddChild(Ui.Heading("Lessons", 14, Ui.TextDim));
        _sidebarButtons = new VBoxContainer();
        _sidebarButtons.AddThemeConstantOverride("separation", 4);
        box.AddChild(_sidebarButtons);

        for (var i = 0; i < _lessons.Length; i++)
        {
            var lesson = _lessons[i];
            var button = new Button
            {
                Text = $"{i + 1}.  {lesson.Title}",
                Alignment = HorizontalAlignment.Left,
                TooltipText = lesson.Blurb,
                ToggleMode = true,
            };
            button.Pressed += () => EnterLesson(lesson);
            _sidebarButtons.AddChild(button);
        }

        box.AddChild(Ui.Spacer(8));
        var hint = Ui.Para(Ui.Dim("Lessons boot their own scene, so each one starts fresh. "
            + "The map and console stay live the whole time — keep an eye on them."), 13);
        box.AddChild(hint);
        return panel;
    }

    private Control BuildWorldColumn()
    {
        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 8);
        column.CustomMinimumSize = new Vector2(320, 0);

        _worldView = new WorldView
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, 200),
        };
        column.AddChild(_worldView);

        var inspectorCard = Ui.Card();
        inspectorCard.CustomMinimumSize = new Vector2(0, 170);
        var inspectorBox = new VBoxContainer();
        inspectorBox.AddChild(Ui.Heading("Inspector", 14, Ui.TextDim));
        _inspector = Ui.Para(Ui.Dim("Click an entity on the map."), 13);
        var inspectorScroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        var inspectorInner = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        inspectorInner.AddChild(_inspector);
        inspectorScroll.AddChild(inspectorInner);
        inspectorBox.AddChild(inspectorScroll);
        inspectorCard.AddChild(inspectorBox);
        column.AddChild(inspectorCard);
        return column;
    }

    private void EnterLesson(Lesson lesson)
    {
        var runtime = LatticeRuntime.Instance;
        if (runtime.LifecycleId != lesson.Lifecycle)
        {
            runtime.Reboot(lesson.Lifecycle);
        }

        _active = lesson;
        foreach (var child in _lessonBody.GetChildren())
        {
            child.QueueFree();
        }

        var index = Array.IndexOf(_lessons, lesson);
        for (var i = 0; i < _sidebarButtons.GetChildCount(); i++)
        {
            if (_sidebarButtons.GetChild(i) is Button button)
            {
                button.ButtonPressed = i == index;
            }
        }

        _lessonBody.AddChild(Ui.Heading(lesson.Title, 26));
        _lessonBody.AddChild(Ui.Para(Ui.Dim(lesson.Blurb)));
        _lessonBody.AddChild(new HSeparator());
        lesson.Build(_lessonBody);
        _lessonScroll.ScrollVertical = 0;
    }

    private Entity? SelectedEntity()
    {
        if (_worldView.SelectedId is not { } id)
        {
            return null;
        }

        return LatticeRuntime.Instance.Session.World.TryGet(id, out var entity) ? entity : null;
    }

    private void RefreshStatus()
    {
        var runtime = LatticeRuntime.Instance;
        var session = runtime.Session;
        var world = runtime.World;
        _status.Text = $"{runtime.LifecycleId}   tick {session.Tick}   "
            + $"day {world.Day} {(int)world.Hour:00}:{(int)(world.Hour % 1 * 60):00} {world.PhaseName ?? "-"}   "
            + $"{world.WeatherId?.Replace("weather_", "") ?? "-"}   "
            + $"speed {runtime.TimeScale:0.#}x";
    }

    private void RefreshInspector(Entity? entity)
    {
        if (entity is null)
        {
            _inspector.Text = Ui.Dim("Click an entity on the map.");
            return;
        }

        var runtime = LatticeRuntime.Instance;
        var text = $"[b]{entity.Name ?? entity.DefId}[/b]  {Ui.Dim(entity.InstanceId)}\n"
            + Ui.Dim($"def {entity.DefId} — pos ({entity.Position.X:F1}, {entity.Position.Z:F1})"
                + $" — tags: {(entity.Tags.Count > 0 ? string.Join(", ", entity.Tags) : "-")}") + "\n";

        var sheet = runtime.Rpg.GetSheet(entity);
        var stats = entity.Stats.OrderBy(s => s.Key, StringComparer.Ordinal).Select(stat =>
        {
            var current = sheet?.Current(stat.Key) ?? stat.Value;
            var marker = current.Equals(stat.Value)
                ? current.ToString(CultureInfo.InvariantCulture)
                : Ui.Colored(current.ToString(CultureInfo.InvariantCulture), Ui.TryIt)
                  + Ui.Dim($" (base {stat.Value.ToString(CultureInfo.InvariantCulture)})");
            return $"{stat.Key.Replace("stat_", "")} {marker}";
        });
        text += string.Join("   ", stats) + "\n";

        foreach (var status in runtime.Rpg.GetStatusEffects(entity)?.Active ?? [])
        {
            text += Ui.Colored($"status: {status.Def.Id} x{status.Stacks} ({status.Remaining:F1}s left)", Ui.Error) + "\n";
        }

        var inventory = runtime.Rpg.GetInventory(entity);
        if (inventory is not null && (inventory.Bag.Count > 0 || inventory.Equipped.Count > 0))
        {
            var bag = inventory.Bag.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => $"{p.Key} x{p.Value}");
            var equipped = inventory.Equipped.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => $"{p.Value} [{p.Key}]");
            text += Ui.Dim("bag: ") + string.Join(", ", bag) + "\n";
            if (inventory.Equipped.Count > 0)
            {
                text += Ui.Dim("equipped: ") + Ui.EscapeBb(string.Join(", ", equipped)) + "\n";
            }
        }

        if (entity.GetComponent<AgentComponent>() is { } agent)
        {
            text += Ui.Colored($"agent {agent.Profile.Id} — {agent.Meta}", Ui.Success) + "\n";
            text += Ui.Dim("conditions: ") + string.Join(", ", agent.Conditions.SetNames(agent.Catalog).DefaultIfEmpty("-")) + "\n";
            foreach (var line in agent.Trace.TakeLast(3))
            {
                text += Ui.Dim(Ui.EscapeBb($"  {line}")) + "\n";
            }
        }

        _inspector.Text = text;
    }
}
