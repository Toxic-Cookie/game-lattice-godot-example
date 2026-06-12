using System.IO;
using System.Linq;
using Godot;
using GameLatticeExample.UI;
using Lattice.Core.Persistence;

namespace GameLatticeExample.Lessons;

public sealed class SaveLoadLesson : Lesson
{
    private RichTextLabel _status = null!;

    private static string SavePath => ProjectSettings.GlobalizePath("user://playground-save.json");

    public override string Title => "Save & Load";

    public override string Blurb => "Saves capture the delta against defs — content stays the single source of truth.";

    public override void Build(VBoxContainer body)
    {
        body.AddChild(Ui.Para(
            "A Game Lattice save is [b]not[/b] a snapshot of everything: it captures the [i]delta[/i] against "
            + "the defs — spawned/despawned/changed entities, global flags, and one section per module "
            + "([code]rpg[/code], [code]narrative[/code], [code]world[/code]). Load replays that delta over "
            + "freshly-interpreted content, so editing a def changes past saves too. Agent brain state is "
            + "deliberately [b]not[/b] saved — NPCs re-perceive and re-decide after load, exactly like they "
            + "do every tick."));

        var statusCard = Ui.Card();
        _status = Ui.Live();
        _status.Text = Ui.Dim(File.Exists(SavePath) ? "a previous save exists" : "no save yet");
        statusCard.AddChild(_status);
        body.AddChild(statusCard);

        body.AddChild(Ui.Row(
            Ui.ActionButton("Save", Save),
            Ui.ActionButton("Load", Load),
            Ui.ActionButton("Open save JSON", () => OS.ShellOpen(SavePath)),
            Ui.ActionButton("Spawn 3 wolves", SpawnWolves)));

        body.AddChild(Ui.TryItBox(
            "Prove the delta to yourself:\n"
            + "  1. [b]Spawn 3 wolves[/b], poison yourself in the Items lesson, then [b]Save[/b].\n"
            + "  2. [b]Open the save JSON[/b] — it's tiny and readable: the wolves, your HP, the poison "
            + "status with its remaining seconds, the clock. Not one item or stat definition in sight.\n"
            + "  3. Let the poison tick a while, click some wolves away with despawn... then [b]Load[/b]. "
            + "Wolves back, poison resumed mid-tick, same RNG stream.\n"
            + "  4. The cruel one: while saved, edit the potion's heal formula in items.json, load, and "
            + "drink — the [b]old save uses the new content[/b], because defs were never in the save."));

        body.AddChild(Ui.Para(Ui.Dim(
            "Mid-quest saves work the same way — the Quest-Giver demo in the repo's CI saves after the second "
            + "wolf and finishes the quest after restore. Start quest_wolves in lesson 5, save here, and check "
            + "the narrative section in the JSON.")));
    }

    private void Save()
    {
        File.WriteAllText(SavePath, SaveManager.Capture(Session));
        var size = new FileInfo(SavePath).Length;
        _status.Text = Ui.Colored($"saved tick {Session.Tick}", Ui.Success)
            + Ui.Dim($" — {size:N0} bytes at {SavePath}");
    }

    private void Load()
    {
        if (!File.Exists(SavePath))
        {
            _status.Text = Ui.Colored("no save file yet — press Save first", Ui.TryIt);
            return;
        }

        var report = SaveManager.Restore(Session, File.ReadAllText(SavePath));
        _status.Text = report.Ok
            ? Ui.Colored($"restored tick {Session.Tick}", Ui.Success)
              + Ui.Dim($" — {Session.World.Count} entities, {Session.Flags.Keys.Count()} flags")
            : Ui.Colored(string.Join("\n", report.Errors.Select(Ui.EscapeBb)), Ui.Error);
        Session.Events.DispatchPending();
    }

    private void SpawnWolves()
    {
        for (var i = 0; i < 3; i++)
        {
            Session.World.Spawn("entity_wolf", new System.Numerics.Vector3(10 + i, 0, 4));
        }

        Session.Events.DispatchPending();
    }
}
