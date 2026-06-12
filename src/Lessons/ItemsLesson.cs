using System.Linq;
using System.Text.Json;
using Godot;
using GameLatticeExample.UI;

namespace GameLatticeExample.Lessons;

public sealed class ItemsLesson : Lesson
{
    private static readonly JsonDocument PoisonEffect =
        JsonDocument.Parse("""[ { "type": "ApplyStatus", "status": "status_poison" } ]""");

    private RichTextLabel _hud = null!;

    public override string Title => "Items, Effects & Hot Reload";

    public override string Blurb => "Items have no class — behavior is a list of effect primitives. Edit the JSON live.";

    public override void Build(VBoxContainer body)
    {
        body.AddChild(Ui.Para(
            "There is no [code]Item[/code] class hierarchy in Game Lattice. An item is a def whose "
            + "[code]useActions[/code] compose [b]effect primitives[/b] — the closed vocabulary the C# "
            + "interpreter executes. This is the shipped healing potion:"));

        body.AddChild(Ui.CodeBlock(
            """
            { "id": "item_healing_potion", "type": "item", "name": "Healing Potion",
              "tags": ["consumable"], "basePrice": 12, "consumeOnUse": true,
              "useActions": [ { "type": "Heal", "formula": "10" },
                              { "type": "RemoveStatus", "status": "status_poison" } ] }
            """));

        var hudCard = Ui.Card();
        _hud = Ui.Live(16);
        hudCard.AddChild(_hud);
        body.AddChild(hudCard);

        body.AddChild(Ui.Row(
            Ui.ActionButton("Poison yourself", PoisonSelf),
            Ui.ActionButton("Give 3 potions", () => Give("item_healing_potion", 3)),
            Ui.ActionButton("Drink a potion", () => Use("item_healing_potion")),
            Ui.ActionButton("Drink an ale", () => Use("item_ale"))));

        body.AddChild(Ui.Para(
            "Poison is a [code]status[/code] def: a [code]PeriodicEffect[/code] dealing 2 damage per second "
            + "plus a tag while held — watch your HP drain in the bar above and the [code]Stat.Changed[/code] "
            + "events in the console. The potion's [code]RemoveStatus[/code] cures it. "
            + "(Make sure the sim is running — Pause freezes status ticks too.)"));

        body.AddChild(Ui.TryItBox(
            "Now the headline feature. [b]Open [code]content/items.json[/code] in any text editor[/b] "
            + "(button below), find the potion's [code]\"Heal\"[/code] action, and change its formula from "
            + "[code]\"10\"[/code] to [code]\"2d6 + 20\"[/code]. Save the file and watch the console: the "
            + "running session hot-reloads it instantly. Poison yourself, drink — the heal now rolls dice. "
            + "No recompile, no restart. That formula string is evaluated against the live world every use."));

        body.AddChild(Ui.Row(
            Ui.ActionButton("Open content/items.json", () => OpenInEditor("res://content/items.json")),
            Ui.ActionButton("Open content folder", () => OpenInEditor("res://content"))));

        body.AddChild(Ui.Para(
            "[b]Equipment[/b] works the same way: the iron sword's [code]equipEffects[/code] holds a "
            + "[code]FlatModifier[/code] (+1 Str) while equipped. Equip it and check your Str in the "
            + "Inspector — current value highlighted against base."));

        body.AddChild(Ui.Row(
            Ui.ActionButton("Equip the iron sword", EquipSword),
            Ui.ActionButton("Unequip main hand", UnequipSword)));
    }

    public override void Tick()
    {
        var hp = Rpg.Bindings.Resolve("Player.stats.stat_hp") as double? ?? 0;
        var hpMax = Rpg.Bindings.Resolve("Player.stats.stat_hp.max") as double? ?? 0;
        var filled = hpMax > 0 ? Mathf.Clamp((int)(hp / hpMax * 24), 0, 24) : 0;
        var bar = Ui.Colored(new string('|', filled), hp < hpMax * 0.35 ? Ui.Error : Ui.Success)
            + Ui.Dim(new string('.', 24 - filled));
        var potions = Rpg.Bindings.Resolve("Player.inventory.item_healing_potion") as double? ?? 0;
        var poisoned = Player() is { } player
            && (Rpg.GetStatusEffects(player)?.Active.Any(s => s.Def.Id == "status_poison") ?? false);
        _hud.Text = $"HP {bar} {hp:F0}/{hpMax:F0}"
            + (poisoned ? "  " + Ui.Colored("POISONED", Ui.Error) : "")
            + Ui.Dim($"   potions: {potions:F0}")
            + "\n" + Ui.Dim("(these gauges read push-based binding paths: Player.stats.stat_hp, Player.inventory.item_healing_potion)");
    }

    private void PoisonSelf()
    {
        if (Player() is { } player)
        {
            Rpg.RunEffects(PoisonEffect.RootElement.EnumerateArray(), source: player, target: player);
            Session.Events.DispatchPending();
        }
    }

    private void Give(string itemId, int amount)
    {
        if (Player() is { } player)
        {
            Rpg.GiveItem(player, itemId, amount);
            Session.Events.DispatchPending();
        }
    }

    private void Use(string itemId)
    {
        if (Player() is { } player && !Rpg.Inventory.TryUse(player, itemId, player, out var error))
        {
            Log($"use failed: {error}");
        }

        Session.Events.DispatchPending();
    }

    private void EquipSword()
    {
        if (Player() is { } player && !Rpg.Inventory.TryEquip(player, "item_iron_sword", out var error))
        {
            Log($"equip failed: {error}");
        }

        Session.Events.DispatchPending();
    }

    private void UnequipSword()
    {
        if (Player() is { } player && !Rpg.Inventory.TryUnequip(player, "slot_main_hand", out var error))
        {
            Log($"unequip failed: {error}");
        }

        Session.Events.DispatchPending();
    }

    private void Log(string message)
        => Session.Services.Host.Logger.Log(Lattice.Core.Hosting.LogLevel.Warning, message);

    private static void OpenInEditor(string resPath)
        => OS.ShellOpen(ProjectSettings.GlobalizePath(resPath));
}
