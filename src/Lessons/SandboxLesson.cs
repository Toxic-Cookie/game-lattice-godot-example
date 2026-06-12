using Godot;
using Vector3 = System.Numerics.Vector3;
using GameLatticeExample.UI;
using Lattice.Core.Content;

namespace GameLatticeExample.Lessons;

public sealed class SandboxLesson : Lesson
{
    private RichTextLabel _report = null!;
    private LineEdit _itemId = null!;

    public override string Title => "Modding Sandbox";

    public override string Blurb => "Author your own def in sandbox.json and watch it hot-load — errors and all.";

    public override void Build(VBoxContainer body)
    {
        body.AddChild(Ui.Para(
            "Time to author content yourself. [code]content/playground/sandbox.json[/code] is an empty defs "
            + "file reserved for you; the session re-reads it on every save. This is the exact workflow mods "
            + "(and LLMs — the repo ships [code]docs/llm-guide.md[/code] for pasting into a model) use: write "
            + "JSON, save, it's live. Your goal — the frost bomb from the guide:"));

        body.AddChild(Ui.CodeBlock(
            """
            { "$schema": "../../schemas/lattice.schema.json",
              "defs": [
                { "id": "item_frost_bomb", "type": "item", "name": "Frost Bomb",
                  "basePrice": 30, "consumeOnUse": true,
                  "useActions": [ { "type": "AreaDamage", "formula": "3d6 + 4", "radius": 4 },
                                  { "type": "SetFlag", "flag": "frost_used", "value": true } ] }
              ] }
            """));

        body.AddChild(Ui.Row(
            Ui.ActionButton("Open sandbox.json", () => OS.ShellOpen(ProjectSettings.GlobalizePath("res://content/playground/sandbox.json"))),
            Ui.ActionButton("Spawn a target dummy", () => Session.World.Spawn("entity_dummy", new Vector3(4, 0, 0)))));

        var reportCard = Ui.Card();
        var reportBox = new VBoxContainer();
        reportBox.AddChild(Ui.Heading("Last content load", 14, Ui.TextDim));
        _report = Ui.Live();
        _report.Text = Ui.Dim("save a content file to see a reload report here");
        reportBox.AddChild(_report);
        reportCard.AddChild(reportBox);
        body.AddChild(reportCard);

        _itemId = new LineEdit { Text = "item_frost_bomb", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        body.AddChild(Ui.Row(
            _itemId,
            Ui.ActionButton("Give it to me", GiveItem),
            Ui.ActionButton("Use it on the dummy", UseOnDummy)));

        body.AddChild(Ui.TryItBox(
            "1. [b]Open sandbox.json[/b] and paste the frost bomb def above into it (replace the whole file). "
            + "Save — the report panel should show the def count tick up with zero errors.\n"
            + "2. [b]Spawn a target dummy[/b], then [b]Give it to me[/b] and [b]Use it on the dummy[/b]: "
            + "[code]AreaDamage[/code] rolls [code]3d6 + 4[/code] against everything within 4 units, and "
            + "[code]SetFlag[/code] leaves [code]frost_used[/code] on the blackboard (check the console, or "
            + "evaluate [code]frost_used[/code] in the Formulas lesson).\n"
            + "3. Now [b]break it on purpose[/b]: change the effect type to [code]\"Freeze\"[/code] and save. "
            + "The interpreter has no such primitive — the load report tells you exactly that, and the session "
            + "keeps running on the last good content.\n"
            + "4. Go further: give your bomb an [code]ApplyStatus[/code], or author a quest that completes "
            + "when [code]frost_used[/code] is true. Every shape you need is one directory up in content/."));

        body.AddChild(Ui.Para(Ui.Dim(
            "Bigger mods are directories with a pack.json that overlay base content by priority — same defs, "
            + "same hot reload. The lattice CLI (dotnet tool install -g GameLattice.Tooling) validates a "
            + "content tree offline with link and AI-reachability checks: lattice validate content.")));

        LatticeRuntime.Instance.ContentReloaded += OnReload;
    }

    public override void Tick()
    {
    }

    private void OnReload(ContentLoadReport report)
    {
        if (!GodotObject.IsInstanceValid(_report))
        {
            LatticeRuntime.Instance.ContentReloaded -= OnReload;
            return;
        }

        var status = report.Ok
            ? Ui.Colored($"OK — {report.DefsLoaded} def(s) live", Ui.Success)
            : Ui.Colored($"{report.Errors.Count} error(s) — session kept the last good content", Ui.Error);
        var details = "";
        foreach (var error in report.Errors)
        {
            details += "\n" + Ui.Colored(Ui.EscapeBb(error), Ui.Error);
        }

        foreach (var warning in report.Warnings)
        {
            details += "\n" + Ui.Colored(Ui.EscapeBb(warning), Ui.TryIt);
        }

        _report.Text = status + details;
    }

    private void GiveItem()
    {
        var id = _itemId.Text.Trim();
        if (!Session.Defs.TryGet<Lattice.Rpg.Defs.ItemDef>(id, out _))
        {
            _report.Text = Ui.Colored($"no item def '{Ui.EscapeBb(id)}' is loaded — did the reload report show an error?", Ui.Error);
            return;
        }

        if (Player() is { } player)
        {
            Rpg.GiveItem(player, id, 1);
            Session.Events.DispatchPending();
        }
    }

    private void UseOnDummy()
    {
        var player = Player();
        var dummy = FirstOf("entity_dummy");
        if (player is null || dummy is null)
        {
            _report.Text = Ui.Colored("spawn a target dummy first", Ui.TryIt);
            return;
        }

        if (!Rpg.Inventory.TryUse(player, _itemId.Text.Trim(), dummy, out var error))
        {
            _report.Text = Ui.Colored($"use failed: {Ui.EscapeBb(error ?? "?")}", Ui.Error);
        }

        Session.Events.DispatchPending();
    }
}
