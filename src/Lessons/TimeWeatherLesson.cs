using System.Linq;
using Godot;
using GameLatticeExample.UI;

namespace GameLatticeExample.Lessons;

public sealed class TimeWeatherLesson : Lesson
{
    private RichTextLabel _clock = null!;

    public override string Title => "Time, Phases & Weather";

    public override string Blurb => "A persisted game clock, day phases, and Markov weather that NPCs feel.";

    public override string Lifecycle => "lifecycle_tavern";

    public override void Build(VBoxContainer body)
    {
        body.AddChild(Ui.Para(
            "The World module advances a persisted game clock from a [code]time[/code] def — here a full game "
            + "day every 12 real minutes — publishing [code]Time.*[/code] events and writing [code]Hour[/code], "
            + "[code]Day[/code], [code]Season[/code] and [code]is_<phase>[/code] flags that everything else "
            + "reads. [b]Weather is a Markov chain[/b] rolled on the hour: each [code]weather[/code] def lists "
            + "transition weights, and while a state is active its flags simply [i]exist[/i] — rain halving "
            + "NPC hearing is one number in data:"));

        body.AddChild(Ui.CodeBlock(
            """
            { "id": "weather_rain", "type": "weather",
              "flags": { "sense_auditory_mult": 0.5, "sense_visual_mult": 0.8 },
              "transitions": { "weather_clear": 6, "weather_rain": 4 },
              "minHours": 1, "maxHours": 3 }
            """));

        var clockCard = Ui.Card();
        _clock = Ui.Live(17);
        clockCard.AddChild(_clock);
        body.AddChild(clockCard);

        body.AddChild(Ui.Row(
            Ui.ActionButton("Advance 1 game hour", () => Advance(1f)),
            Ui.ActionButton("Advance 6 game hours", () => Advance(6f)),
            Ui.ActionButton("Jump a full day", () => Advance(24f))));

        body.AddChild(Ui.TryItBox(
            "[b]Advance hours until dusk[/b] (20:00) and watch the map: the innkeeper's "
            + "[code]IS_NIGHT[/code]-gated schedule outranks tending the bar, and she walks to bed — the "
            + "[code]Time.PhaseChanged[/code] event and the flag flip are in the console. Keep advancing until "
            + "the weather rolls to [b]rain[/b] ([code]Weather.Changed[/code]): a patron will comment on it "
            + "(weather → narrative coupling), and every auditory sensor in the tavern is now at half range. "
            + "Try the [b]Make a noise[/b] button back in the AI lesson during rain."));

        body.AddChild(Ui.Para(
            "[b]Seasons[/b] bias the weather chain and overlay the def registry itself: winter redirects "
            + "[code]loot_wolf[/code] to [code]loot_wolf_winter[/code] at lookup time, so wolves drop winter "
            + "pelts with zero code — overlays as data. Two game days per season here; jump days and watch "
            + "the season flip in the header."));
    }

    public override void Tick()
    {
        var flags = string.Join("  ", Session.Flags.Keys
            .Where(k => k.StartsWith("is_") || k.StartsWith("sense_"))
            .OrderBy(k => k)
            .Select(k => Ui.Dim($"{k}={Session.Flags.Read(k)}")));
        _clock.Text =
            $"Day [b]{World.Day}[/b]   {(int)World.Hour:00}:{(int)(World.Hour % 1 * 60):00}   "
            + $"phase {Ui.Colored(World.PhaseName ?? "-", Ui.Accent)} (light {World.AmbientLight:F2})   "
            + $"season {Ui.Colored(World.SeasonId ?? "-", Ui.TryIt)}   "
            + $"weather {Ui.Colored(World.WeatherId ?? "-", Ui.Success)}\n" + flags;
    }

    /// <summary>Run the simulation forward by game-hours in a tight headless burst.</summary>
    private void Advance(float hours)
    {
        // minutesPerGameDay: 12 -> one game hour = 30 real seconds = 900 ticks at 30 Hz.
        var ticks = (int)(hours * 12f * 60f / 24f / LatticeRuntime.TickSeconds);
        for (var i = 0; i < ticks; i++)
        {
            Runtime.Step();
        }
    }
}
