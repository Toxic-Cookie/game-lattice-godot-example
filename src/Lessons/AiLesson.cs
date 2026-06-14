using System.Linq;
using Godot;
using Vector3 = System.Numerics.Vector3;
using GameLatticeExample.UI;
using Lattice.Ai.Agents;
using Lattice.Core.Events;

namespace GameLatticeExample.Lessons;

public sealed class AiLesson : Lesson
{
    private OptionButton _agentPicker = null!;
    private RichTextLabel _agentView = null!;

    public override string Title => "AI Brains";

    public override string Blurb => "Five brain tiers, one task vocabulary — watch a schedule-driven NPC decide.";

    public override string Lifecycle => "lifecycle_tavern";

    public override void Build(VBoxContainer body)
    {
        body.AddChild(Ui.Para(
            "You're in [b]The Tavern[/b]: the innkeeper runs prioritized [code]schedule[/code] defs "
            + "(Half-Life style), the patrons run needs-driven [b]behavior trees[/b]. Game Lattice has five "
            + "brain tiers — [code]fsm[/code], [code]schedules[/code], [code]bt[/code], [code]goap[/code], "
            + "[code]htn[/code] — and they all share the same task and condition vocabulary, so content can "
            + "move an NPC between tiers without rewriting it. The rule: pick the cheapest tier that produces "
            + "the behavior. A rat gets a two-state FSM, never a planner."));

        body.AddChild(Ui.Para(
            "An [code]agent[/code] def binds entities to sensors, a condition catalog (32-bit budget), and one "
            + "brain. World state reaches the brain only through data bridges: sensors set condition bits, "
            + "[code]flagConditions[/code] mirror global flags like [code]is_night[/code], and "
            + "[i]meta-sensors[/i] turn patterns of [b]your[/b] behavior on the event bus into conditions."));

        var pickerRow = Ui.Row(new Label { Text = "Watch agent:" });
        _agentPicker = new OptionButton();
        pickerRow.AddChild(_agentPicker);
        pickerRow.AddChild(Ui.ActionButton("Refresh list", RefreshAgentList));
        body.AddChild(pickerRow);

        var card = Ui.Card(new Color("12141a"));
        _agentView = Ui.Live(13);
        card.AddChild(_agentView);
        body.AddChild(card);

        body.AddChild(Ui.Row(
            Ui.ActionButton("Look away from the innkeeper", LookAway),
            Ui.ActionButton("Make a noise at the door", Noise),
            Ui.ActionButton("Wolf in the tavern!", () => Session.World.Spawn("entity_wolf", new Vector3(3, 0, 3)))));

        body.AddChild(Ui.TryItBox(
            "Pick the [b]innkeeper[/b] above and set speed to [b]8x[/b]. Watch the trace: schedules win by "
            + "priority among those whose conditions hold ([code]tend_bar[/code] by day, [code]bed[/code] when "
            + "[code]IS_NIGHT[/code]). Now [b]spawn the wolf[/b]: [code]CAN_SEE_ENEMY[/code] lights up, the "
            + "schedule's [code]interrupt[/code] list fires, and the routine yields to threat handling. "
            + "Then [b]look away from the innkeeper twice[/b] (within 30s) — the [i]meta-sensor[/i] "
            + "[code]metasensor_lookaway[/code] watches your [code]Player.LookedAway[/code] events, sets the "
            + "[code]ANNOYED[/code] condition bit, and [code]schedule_innkeeper_scold[/code] outranks tending "
            + "the bar so she breaks off and snaps at you."));

        body.AddChild(Ui.Para(
            "[b]Make a noise[/b] sends a [code]Stimulus.Sound[/code] event — auditory sensors in range hear it "
            + "(rain halves their range: one number in the weather def). For tactical brains, switch the "
            + "playground to the dungeon: edit this lesson's [code]Lifecycle[/code] to "
            + "[code]\"lifecycle_dungeon\"[/code] in [code]src/Lessons/AiLesson.cs[/code] and watch three GOAP "
            + "soldiers flank by reserving exclusive attack nodes — the F.E.A.R. result, reproduced in data."));

        RefreshAgentList();
    }

    public override void Tick()
    {
        var entity = SelectedAgentEntity();
        if (entity is null)
        {
            _agentView.Text = Ui.Dim("no agent selected");
            return;
        }

        var agent = entity.GetComponent<AgentComponent>();
        if (agent is null)
        {
            _agentView.Text = Ui.Dim("entity has no agent component");
            return;
        }

        var conditions = string.Join(", ", agent.Conditions.SetNames(agent.Catalog).DefaultIfEmpty("-"));
        var trace = string.Join("\n", agent.Trace.TakeLast(8).Select(l => Ui.Dim(Ui.EscapeBb($"  {l}"))));
        var beliefs = string.Join("\n", agent.Beliefs.Facts.OrderBy(f => f.Key)
            .Take(8).Select(f => Ui.Dim(Ui.EscapeBb($"  {f.Key} = {f.Value}"))));
        _agentView.Text =
            $"[b]{entity.Name ?? entity.DefId}[/b] {Ui.Dim(entity.InstanceId)}  "
            + $"profile {Ui.Colored(agent.Profile.Id, Ui.Accent)}  meta {Ui.Colored(agent.Meta.ToString(), Ui.TryIt)}\n"
            + $"brain: {Ui.EscapeBb(agent.Brain.Describe())}\n"
            + $"conditions: {Ui.Colored(conditions, Ui.Success)}\n"
            + $"moving: {(agent.IsMoving ? $"yes ({agent.Path.Count - agent.PathIndex} waypoints left)" : "no")}\n"
            + $"[b]decision trace[/b]\n{trace}\n[b]beliefs[/b]\n{beliefs}";
    }

    private Lattice.Core.Simulation.Entity? SelectedAgentEntity()
    {
        if (_agentPicker.Selected < 0)
        {
            return null;
        }

        var id = _agentPicker.GetItemText(_agentPicker.Selected);
        return Session.World.TryGet(id, out var entity) ? entity : null;
    }

    private void RefreshAgentList()
    {
        var previous = _agentPicker.Selected >= 0 ? _agentPicker.GetItemText(_agentPicker.Selected) : null;
        _agentPicker.Clear();
        foreach (var entity in Session.World.All.OrderBy(e => e.InstanceId))
        {
            if (entity.GetComponent<AgentComponent>() is not null)
            {
                _agentPicker.AddItem(entity.InstanceId);
                if (entity.InstanceId == previous)
                {
                    _agentPicker.Selected = _agentPicker.ItemCount - 1;
                }
            }
        }

        if (_agentPicker.Selected < 0 && _agentPicker.ItemCount > 0)
        {
            _agentPicker.Selected = 0;
        }
    }

    // Each click is one Player.LookedAway; metasensor_lookaway sets ANNOYED on the
    // innkeeper at threshold 2 within its 30s window — so it takes two clicks, exactly
    // the pattern the meta-sensor (and schedule_innkeeper_scold) is authored to catch.
    private void LookAway()
    {
        if (FirstOf("entity_innkeeper") is { } innkeeper)
        {
            Session.Events.Publish("Player.LookedAway", EventPayload.Of(("agentId", innkeeper.InstanceId)));
            Session.Events.DispatchPending();
        }
    }

    private void Noise()
    {
        Session.Events.Publish("Stimulus.Sound", EventPayload.Of(
            ("x", 0.0), ("y", 0.0), ("z", 0.0), ("loudness", 1.0)));
        Session.Events.DispatchPending();
    }
}
