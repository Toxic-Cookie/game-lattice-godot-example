using System;
using System.Linq;
using Godot;
using GameLatticeExample.UI;

namespace GameLatticeExample.Lessons;

public sealed class WelcomeLesson : Lesson
{
    private RichTextLabel _stats = null!;
    private RichTextLabel _defList = null!;
    private LineEdit _filter = null!;

    public override string Title => "Welcome";

    public override string Blurb => "What Game Lattice is, and what just got loaded around you.";

    public override void Build(VBoxContainer body)
    {
        body.AddChild(Ui.Para(
            "Game Lattice is an [b]engine-agnostic, data-driven RPG framework[/b]: "
            + "C# provides the engine, JSON provides the soul. The C# core is a fixed interpreter "
            + "over a closed vocabulary of effect, condition, and task primitives — every gameplay "
            + "noun (items, spells, quests, NPC brains, weather) is a JSON [i]def[/i] that hot-loads "
            + "into this running session without recompiling."));

        body.AddChild(Ui.Para(
            "This whole window is a Godot host sitting on top of that framework. When it started, it:\n"
            + "  1. built [code]HostServices[/code] from five small interfaces (log, content, nav, animation, physics),\n"
            + "  2. attached the five modules — Core, Rpg, Narrative, Ai, World — in dependency order,\n"
            + "  3. loaded every JSON file under [code]res://content[/code],\n"
            + "  4. booted [code]lifecycle_default[/code] — a lifecycle def is a bootable scene.\n"
            + "Everything you see on the map to the right was spawned by that one JSON file."));

        var statsCard = Ui.Card();
        _stats = Ui.Live();
        statsCard.AddChild(_stats);
        body.AddChild(statsCard);

        body.AddChild(Ui.TryItBox(
            "The map on the right is the live simulation. [b]Click the Guard[/b] (yellow dot) and look at "
            + "the Inspector below the map: stats, tags, and an AI brain are all running for it right now. "
            + "The guard's profile lists [code]player[/code] under [code]hostileTags[/code], so it will hunt "
            + "you down — [b]WASD[/b] moves you, and if it catches you, clicking the pile again cycles "
            + "through whoever is stacked there. "
            + "Then watch the Console at the bottom — that's the event bus, the only way systems talk to "
            + "each other in Game Lattice. Press [b]8x[/b] in the header and watch events flow."));

        body.AddChild(Ui.Heading("Def browser", 18));
        body.AddChild(Ui.Para(Ui.Dim("Every def loaded from content/, by id. Filter to explore — these ids are what "
            + "every cross-reference in the JSON points at.")));
        _filter = new LineEdit { PlaceholderText = "filter, e.g. item_ / quest / wolf ..." };
        _filter.TextChanged += _ => RefreshDefs();
        body.AddChild(_filter);
        var listCard = Ui.Card(new Color("12141a"));
        _defList = Ui.Live(13);
        listCard.AddChild(_defList);
        body.AddChild(listCard);
        RefreshDefs();

        body.AddChild(Ui.Para(Ui.Dim("Each lesson in the sidebar is hands-on. Take them in order — "
            + "by the end you will have hot-reloaded content, run a quest, and authored your own def.")));
    }

    public override void Tick()
    {
        var byKind = Session.Defs.AllDefs
            .GroupBy(d => d.GetType().Name.Replace("Def", ""))
            .OrderByDescending(g => g.Count())
            .Select(g => $"{g.Key} {Ui.Colored(g.Count().ToString(), Ui.Accent)}");
        _stats.Text = $"[b]{Session.Defs.Count}[/b] defs loaded — " + string.Join("  ", byKind)
            + "\n" + Ui.Dim($"{Session.World.Count} live entities, tick {Session.Tick}");
    }

    private void RefreshDefs()
    {
        var filter = _filter.Text.Trim();
        var matches = Session.Defs.AllDefs
            .Where(d => filter.Length == 0 || d.Id.Contains(filter, StringComparison.OrdinalIgnoreCase))
            .OrderBy(d => d.Id, StringComparer.Ordinal)
            .ToList();
        var shown = matches.Take(30)
            .Select(d => $"{d.Id}  {Ui.Dim($"({d.GetType().Name}, {d.SourceFile})")}");
        _defList.Text = string.Join("\n", shown)
            + (matches.Count > 30 ? "\n" + Ui.Dim($"... and {matches.Count - 30} more — narrow the filter") : "");
    }
}
