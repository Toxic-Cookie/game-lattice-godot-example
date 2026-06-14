using System;
using Godot;
using GameLatticeExample.UI;
using Lattice.Core.Formulas;

namespace GameLatticeExample.Lessons;

public sealed class FormulasLesson : Lesson
{
    private LineEdit _input = null!;
    private RichTextLabel _result = null!;

    public override string Title => "Formulas & Dice";

    public override string Blurb => "Every number in content can be a string evaluated against the live world.";

    public override void Build(VBoxContainer body)
    {
        body.AddChild(Ui.Para(
            "Wherever content wants a number, it can write a [b]formula string[/b] instead: "
            + "[code]\"Str * 2 + 4\"[/code] for sword damage, [code]\"2d6 + 4\"[/code] for dice, "
            + "[code]\"BasePrice * (2.0 - Charisma * 0.01)\"[/code] for shop prices. Identifiers resolve "
            + "through a context chain at evaluation time:\n"
            + "  • entity [b]stat keys[/b] — [code]Str[/code], [code]Con[/code], [code]Charisma[/code], [code]HP[/code], [code]Carry[/code]\n"
            + "  • [b]global flags[/b] — [code]wolves_killed[/code], [code]is_night[/code] (truthy flags read as 1/0)\n"
            + "  • the [b]clock[/b] — [code]Hour[/code], [code]Day[/code], [code]Season[/code]\n"
            + "  • inside an agent brain, [b]condition names[/b] — [code]CAN_SEE_ENEMY * 50[/code] scores a GOAP goal\n"
            + "Dice route through the session's seeded RNG, so a replay with the same seed rolls the same numbers."));

        body.AddChild(Ui.Para(Ui.Dim("This evaluator runs the player entity as context — the same engine "
            + "every item, stat, quest, and shop formula goes through.")));

        _input = new LineEdit { PlaceholderText = "type a formula and press Enter, e.g. 2d6 + Str" };
        _input.TextSubmitted += _ => Evaluate();
        body.AddChild(Ui.Row(_input, Ui.ActionButton("Evaluate", Evaluate)));
        _input.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        var resultCard = Ui.Card(new Color("12141a"));
        _result = Ui.Live(16);
        _result.Text = Ui.Dim("result appears here");
        resultCard.AddChild(_result);
        body.AddChild(resultCard);

        var presets = new HFlowContainer();
        presets.AddThemeConstantOverride("h_separation", 6);
        presets.AddThemeConstantOverride("v_separation", 6);
        foreach (var preset in new[]
                 {
                     "2d6 + 4", "Str * 2 + 4", "HP", "Con * 5 + 10", "Hour", "Day",
                     "wolves_killed >= 3", "Charisma * 0.01",
                 })
        {
            presets.AddChild(Ui.ActionButton(preset, () =>
            {
                _input.Text = preset;
                Evaluate();
            }));
        }

        body.AddChild(presets);

        body.AddChild(Ui.TryItBox(
            "Evaluate [code]2d6 + 4[/code] a few times — different rolls, same seeded RNG stream the whole "
            + "simulation shares. Then try [code]Hour[/code], press [b]60x[/b] in the header, wait a moment, "
            + "and evaluate it again: formulas read the [i]live[/i] world. Finally, invent an identifier like "
            + "[code]Sneakiness[/code] and see what an authoring error looks like."));

        body.AddChild(Ui.Para(
            "This is the glue of the whole framework: the items lesson's heal amount, the quest lesson's "
            + "completion check ([code]wolves_killed >= 3[/code]) and the AI lesson's goal scoring are all "
            + "this one engine reading different contexts."));
    }

    private void Evaluate()
    {
        var formula = _input.Text.Trim();
        if (formula.Length == 0)
        {
            return;
        }

        try
        {
            // The context chain the blurb promises: entity stat keys first, then
            // global flags + clock (Hour/Day/Season, wolves_killed, is_night live
            // in Session.Flags, not on the entity). First context to resolve wins.
            var flags = new BlackboardFormulaContext(Session.Flags);
            IFormulaContext context = Player() is { } player
                ? new CompositeFormulaContext(player, flags)
                : flags;
            var value = Session.Formulas.Evaluate(formula, context);
            _result.Text = $"[code]{Ui.EscapeBb(formula)}[/code]  =  "
                + Ui.Colored($"[b]{value}[/b]", Ui.Accent);
        }
        catch (Exception ex) when (ex is FormulaException or InvalidOperationException or ArgumentException)
        {
            _result.Text = $"[code]{Ui.EscapeBb(formula)}[/code]  →  "
                + Ui.Colored(Ui.EscapeBb(ex.Message), Ui.Error);
        }
    }
}
