using System.Linq;
using Godot;
using GameLatticeExample.UI;
using Lattice.Narrative;
using Lattice.Narrative.Defs;

namespace GameLatticeExample.Lessons;

public sealed class QuestLesson : Lesson
{
    private RichTextLabel _dialogue = null!;
    private HFlowContainer _choices = null!;
    private RichTextLabel _questLog = null!;
    private string _dialogueSnapshot = "";

    public override string Title => "Dialogue & Quests";

    public override string Blurb => "Run quest_wolves end-to-end: accept in Yarn dialogue, hunt, report, get paid.";

    public override string Lifecycle => "lifecycle_quest";

    public override void Build(VBoxContainer body)
    {
        body.AddChild(Ui.Para(
            "This lesson booted [code]lifecycle_quest[/code]: you, the innkeeper, and three wolves. "
            + "Dialogue is written in [b]Yarn[/b] ([code]content/dialogue/innkeeper.yarn[/code]); quests are "
            + "JSON defs whose counters listen to the [b]event bus[/b]. Nothing polls anything — a wolf dying "
            + "publishes [code]Entity.Died[/code], the quest counter increments, the completion formula "
            + "[code]wolves_killed >= 3[/code] flips the step."));

        body.AddChild(Ui.CodeBlock(
            """
            { "id": "cull", "description": "Cull 3 wolves",
              "count": { "counter": "wolves_killed", "on": "Entity.Died",
                         "where": { "defId": "entity_wolf" } },
              "complete": { "type": "FormulaTrue", "formula": "wolves_killed >= 3" } }
            """));

        var dialogueCard = Ui.Card();
        var dialogueBox = new VBoxContainer();
        dialogueBox.AddThemeConstantOverride("separation", 8);
        dialogueBox.AddChild(Ui.Heading("Conversation", 14, Ui.TextDim));
        _dialogue = Ui.Live(16);
        _dialogue.Text = Ui.Dim("Walk up to the bar...");
        dialogueBox.AddChild(_dialogue);
        _choices = new HFlowContainer();
        _choices.AddThemeConstantOverride("h_separation", 6);
        _choices.AddThemeConstantOverride("v_separation", 6);
        dialogueBox.AddChild(_choices);
        dialogueCard.AddChild(dialogueBox);
        body.AddChild(dialogueCard);

        body.AddChild(Ui.Row(
            Ui.ActionButton("Talk to the innkeeper", TalkToInnkeeper),
            Ui.ActionButton("Attack the nearest wolf", AttackWolf)));

        var questCard = Ui.Card();
        var questBox = new VBoxContainer();
        questBox.AddChild(Ui.Heading("Quest log", 14, Ui.TextDim));
        _questLog = Ui.Live();
        questBox.AddChild(_questLog);
        questCard.AddChild(questBox);
        body.AddChild(questCard);

        body.AddChild(Ui.TryItBox(
            "Run the whole chain yourself:\n"
            + "  1. [b]Talk to the innkeeper[/b] → \"Heard you have a wolf problem.\" → \"I'll do it.\" "
            + "Watch [code]Quest.Started[/code] hit the console.\n"
            + "  2. [b]Attack the nearest wolf[/b] until three are down — each swing is "
            + "[code]TryUse(item_iron_sword)[/code], damage formula [code]Str * 2 + 4[/code]. "
            + "Watch [code]Entity.Died[/code] → [code]Loot.Dropped[/code] → the counter tick up.\n"
            + "  3. Talk to the innkeeper again to report — the Yarn script checks "
            + "[code]flag_number(\"wolves_killed\") >= 3[/code], sets the report flag, and the quest's "
            + "[code]onComplete[/code] pays out 25 gold. Check your bag in the Inspector."));

        body.AddChild(Ui.Para(Ui.Dim(
            "The same dialogue runner also plays JSON dialogue trees (the guard has one), and quests survive "
            + "save/load mid-step — lesson 9 lets you prove it.")));
    }

    public override void Tick()
    {
        RefreshDialogue();
        RefreshQuests();
    }

    private void TalkToInnkeeper()
    {
        if (!Narrative.Dialogue.StartYarn("Innkeeper", out var error))
        {
            Session.Services.Host.Logger.Log(Lattice.Core.Hosting.LogLevel.Warning, $"dialogue: {error}");
        }

        Session.Events.DispatchPending();
    }

    private void AttackWolf()
    {
        var player = Player();
        var wolf = FirstOf("entity_wolf");
        if (player is null || wolf is null)
        {
            Session.Services.Host.Logger.Log(Lattice.Core.Hosting.LogLevel.Info, "no wolves left to hunt");
            return;
        }

        Rpg.Inventory.TryUse(player, "item_iron_sword", wolf, out _);
        Session.Events.DispatchPending();
    }

    private void RefreshDialogue()
    {
        var dialogue = Narrative.Dialogue;

        // Only rebuild the buttons when the dialogue actually moved — rebuilding
        // every frame would free a button between its press and release.
        var snapshot = $"{dialogue.State}|{dialogue.Line}|{string.Join(";", dialogue.Options.Select(o => o.Id))}";
        if (snapshot == _dialogueSnapshot)
        {
            return;
        }

        _dialogueSnapshot = snapshot;
        foreach (var child in _choices.GetChildren())
        {
            child.QueueFree();
        }

        switch (dialogue.State)
        {
            case DialogueState.Line:
                var speaker = dialogue.Speaker is { } s ? Ui.Colored($"{s}: ", Ui.Accent) : "";
                _dialogue.Text = speaker + Ui.EscapeBb(dialogue.Line ?? "");
                _choices.AddChild(Ui.ActionButton("Continue", () =>
                {
                    dialogue.Advance();
                    Session.Events.DispatchPending();
                }));
                break;

            case DialogueState.Options:
                _dialogue.Text = Ui.Dim("choose:");
                foreach (var option in dialogue.Options)
                {
                    var id = option.Id;
                    _choices.AddChild(Ui.ActionButton(option.Text, () =>
                    {
                        dialogue.Choose(id);
                        Session.Events.DispatchPending();
                    }));
                }

                break;

            case DialogueState.Ended:
                _dialogue.Text = Ui.Dim("(conversation ended — talk again any time)");
                break;

            case DialogueState.Idle:
                break;
        }
    }

    private void RefreshQuests()
    {
        var wolvesKilled = Session.Flags.Read("wolves_killed") ?? 0;
        var wolvesAlive = Session.World.All.Count(e => e.DefId == "entity_wolf");
        var lines = Narrative.Quests.All.Select(q =>
        {
            var def = Session.Defs.Get<QuestDef>(q.QuestId);
            var step = q.Status == QuestStatus.Active && q.StepIndex < def.Steps.Count
                ? Ui.Dim($" — step {q.StepIndex + 1}/{def.Steps.Count}: {def.Steps[q.StepIndex].Description}")
                : "";
            var color = q.Status == QuestStatus.Completed ? Ui.Success : Ui.TryIt;
            return $"[b]{def.Name}[/b] {Ui.Colored(q.Status.ToString(), color)}{step}";
        }).DefaultIfEmpty(Ui.Dim("no quests yet — go ask about the wolf problem"));

        _questLog.Text = string.Join("\n", lines)
            + "\n" + Ui.Dim($"wolves_killed flag: {wolvesKilled}   wolves alive: {wolvesAlive}");
    }
}
