# Game Lattice Playground (Godot example)

A live, interactive tour of [**Game Lattice**](https://github.com/Toxic-Cookie/game-lattice) —
the engine-agnostic, JSON-driven RPG framework — running inside **Godot 4 (.NET)**.

Nine hands-on lessons walk you from "what is a def?" to authoring your own hot-reloaded
content, with a real simulation ticking the whole time: a live top-down map of every
entity, an entity inspector, and a console showing the event bus — the only way systems
talk to each other in Game Lattice.

![The playground: lesson panel, live world map, inspector, and event console](media/playground.png)

## Run it

Requirements: **Godot 4.7 (.NET edition)** and the **.NET 8 SDK** (or newer).

1. Open the project in Godot and press **F5** — or from a terminal:

   ```bash
   godot --path .        # the editor binary; main scene is res://Main.tscn
   ```

2. Take the lessons in the sidebar in order. Every lesson has an amber **TRY IT** box
   that asks *you* to do something — spawn a wolf next to a nervous patron, hot-edit a
   healing formula, run a quest end-to-end, break the content on purpose.

The framework itself comes from NuGet (the
[`GameLattice`](https://www.nuget.org/packages/GameLattice) package in the `.csproj`) —
this project contains **zero framework code**, only a host and UI, which is the point:
the same `content/` tree runs identically under the framework repo's headless console
demo and CI tests.

## The lessons

| # | Lesson | You will |
|---|---|---|
| 1 | Welcome | See what one `lifecycle` def booted; browse every loaded def |
| 2 | The Living World | Spawn blueprint-composed entities and trigger an NPC's sensors |
| 3 | Items, Effects & Hot Reload | Poison yourself, then live-edit the cure's heal formula |
| 4 | Formulas & Dice | Evaluate `2d6 + Str` against the running world |
| 5 | Dialogue & Quests | Run `quest_wolves` end-to-end through Yarn dialogue and the event bus |
| 6 | AI Brains | Watch a schedule brain decide, interrupt it, annoy it via meta-sensors |
| 7 | Time, Phases & Weather | Fast-forward to dusk, send the innkeeper to bed, wait for rain |
| 8 | Modding Sandbox | Author your own item def in `content/playground/sandbox.json` |
| 9 | Save & Load | Prove that saves are deltas and defs stay the source of truth |

## How the host works

Game Lattice never references an engine. This project implements the host side in three
small pieces (all under `src/`):

- **`LatticeRuntime.cs`** — builds `HostServices` from the five hosting seams (only the
  logger is Godot-specific; the standalone content source, grid A*, stub animation, and
  permissive physics ship in the box), attaches the five modules, loads `res://content`,
  enables hot reload, and advances the simulation on a fixed 30 Hz step from `_Process`.
- **`src/UI/`** — the world map, inspector, and event console are pure host-side
  rendering over `Session.World`, `Rpg.Bindings`, and `Session.Events`.
- **`src/Lessons/`** — each lesson is one class: explanation, buttons that call the same
  APIs a real game would, and a per-frame refresh of its live readouts.

`content/` is a copy of the
[framework repo's shipped content](https://github.com/Toxic-Cookie/game-lattice/tree/main/content)
(the three demo scenes: tavern, dungeon, quest-giver) plus `content/playground/` for your
experiments. `schemas/` gives JSON editors autocomplete for every def kind.

A headless self-test cycles every lesson (including the lifecycle reboots) and quits:

```bash
godot --headless -- --smoke-test
```

## Notes

- Hot reload uses a file watcher over the project directory, so it works when running
  from the editor. An exported build packs files into a `.pck`; shipping a game this way
  would swap `DirectoryContentSource` for a `res://`-backed content source.
- The simulation is deterministic under its fixed seed (12345) — same clicks, same dice.

## Where to go next

Everything deeper lives in the [Game Lattice repo](https://github.com/Toxic-Cookie/game-lattice):

- [`docs/llm-guide.md`](https://github.com/Toxic-Cookie/game-lattice/blob/main/docs/llm-guide.md) —
  the condensed authoring guide, written to be pasted into an LLM's context
- [`docs/manifest.md`](https://github.com/Toxic-Cookie/game-lattice/blob/main/docs/manifest.md) —
  the generated dictionary of every def kind and primitive vocabulary
- [`docs/architecture.md`](https://github.com/Toxic-Cookie/game-lattice/blob/main/docs/architecture.md) —
  layers, hosting seams, and extension walkthroughs
- [`samples/Lattice.Demo`](https://github.com/Toxic-Cookie/game-lattice/tree/main/samples/Lattice.Demo) —
  the headless console workbench with deep AI introspection commands

## License

[Apache-2.0](https://github.com/Toxic-Cookie/game-lattice/blob/main/LICENSE), same as the framework.
