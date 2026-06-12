using Godot;
using Vector3 = System.Numerics.Vector3;
using GameLatticeExample.UI;

namespace GameLatticeExample.Lessons;

public sealed class LivingWorldLesson : Lesson
{
    private RichTextLabel _live = null!;

    public override string Title => "The Living World";

    public override string Blurb => "Entities spawn from JSON templates; blueprints make variants a diff, not a copy.";

    public override void Build(VBoxContainer body)
    {
        body.AddChild(Ui.Para(
            "Every dot on the map is an [b]entity[/b] — spawned from an [code]entity[/code] def that "
            + "declares its name, tags, stats, and starting items. No C# class per creature exists; "
            + "a wolf is data:"));

        body.AddChild(Ui.CodeBlock(
            """
            { "id": "entity_wolf", "type": "entity", "name": "Wolf",
              "tags": ["wolf", "beast"], "stats": { "stat_con": 1, "stat_str": 3 },
              "items": { "item_wolf_fang": 1 }, "lootTable": "loot_wolf" }
            """));

        body.AddChild(Ui.Para(
            "[b]Blueprints[/b] compose templates: [code]\"inherits\"[/code] deep-merges the parent, scalars "
            + "override, and arrays take [code]$append[/code]/[code]$remove[/code] patches. The alpha wolf "
            + "is just the wolf, plus a diff — that's the whole modding story:"));

        body.AddChild(Ui.CodeBlock(
            """
            { "id": "entity_wolf_alpha", "type": "entity", "inherits": "entity_wolf",
              "name": "Alpha Wolf", "stats": { "stat_con": 3 },
              "tags": { "$append": ["alpha"] } }
            """));

        body.AddChild(Ui.Row(
            Ui.ActionButton("Spawn a wolf near the patron", () => Spawn("entity_wolf", new Vector3(3, 0, 2))),
            Ui.ActionButton("Spawn an alpha", () => Spawn("entity_wolf_alpha", new Vector3(4, 0, 3))),
            Ui.ActionButton("Spawn a rat", () => Spawn("entity_rat", new Vector3(-2, 0, -2)))));

        var liveCard = Ui.Card();
        _live = Ui.Live();
        liveCard.AddChild(_live);
        body.AddChild(liveCard);

        body.AddChild(Ui.TryItBox(
            "[b]Spawn a wolf[/b] with the button above, make sure the sim is running (1x or 8x), and click the "
            + "[b]Patron[/b] on the map. Its inspector will light up with [code]CAN_SEE_ENEMY[/code] the moment "
            + "the wolf enters its visual sensor, and its behavior tree switches to dealing with the threat. "
            + "Nothing in this app told it to; the patron's agent def declares "
            + "[code]\"hostileTags\": [\"wolf\"][/code] and the brain does the rest. "
            + "(The Guard won't care — its def says [code]\"hostileTags\": [\"player\"][/code]. Try standing next to it...)"));

        body.AddChild(Ui.Para(
            "Then compare the wolf and the alpha in the Inspector: the alpha kept the wolf's tags and loot "
            + "table but overrode its stats. Open [code]content/entities/wolf.json[/code] to see both defs — "
            + "the file is the single source of truth, and it hot-reloads while this is running."));
    }

    public override void Tick()
    {
        _live.Text = $"Live entities: [b]{Session.World.Count}[/b]   "
            + Ui.Dim("(spawns publish Entity.Spawned on the bus — watch the console)");
    }

    private void Spawn(string defId, Vector3 position)
    {
        var spawned = Session.World.Spawn(defId, position);
        Session.Events.DispatchPending();
        LatticeRuntime.Instance.Session.Services.Host.Logger.Log(
            Lattice.Core.Hosting.LogLevel.Info, $"spawned {spawned.InstanceId} at ({position.X}, {position.Z})");
    }
}
