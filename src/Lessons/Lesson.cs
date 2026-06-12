using Godot;
using Lattice.Ai;
using Lattice.Core.Simulation;
using Lattice.Narrative;
using Lattice.Rpg;
using Lattice.World;

namespace GameLatticeExample.Lessons;

/// <summary>
/// One interactive station in the playground. A lesson builds a static panel of
/// explanation + controls once per entry, then gets <see cref="Tick"/> every frame
/// to refresh its live readouts from the running session.
/// </summary>
public abstract class Lesson
{
    public abstract string Title { get; }

    /// <summary>One-line teaser shown under the title in the sidebar tooltip.</summary>
    public abstract string Blurb { get; }

    /// <summary>
    /// Lifecycle def this lesson boots on entry (a lifecycle is a bootable scene).
    /// Entering a lesson always reboots into it so every lesson starts deterministic.
    /// </summary>
    public virtual string Lifecycle => "lifecycle_default";

    protected LatticeRuntime Runtime => LatticeRuntime.Instance;

    protected GameSession Session => Runtime.Session;

    protected RpgRuntime Rpg => Runtime.Rpg;

    protected NarrativeRuntime Narrative => Runtime.Narrative;

    protected AiRuntime Ai => Runtime.Ai;

    protected WorldRuntime World => Runtime.World;

    /// <summary>Build the lesson panel into <paramref name="body"/>. Called fresh on every entry.</summary>
    public abstract void Build(VBoxContainer body);

    /// <summary>Per-frame refresh while the lesson is visible.</summary>
    public virtual void Tick()
    {
    }

    /// <summary>First entity tagged "player" in the booted scene, if any.</summary>
    protected Entity? Player()
    {
        foreach (var entity in Session.World.All)
        {
            if (entity.Tags.Contains("player"))
            {
                return entity;
            }
        }

        return null;
    }

    /// <summary>First live entity spawned from <paramref name="defId"/>, if any.</summary>
    protected Entity? FirstOf(string defId)
    {
        foreach (var entity in Session.World.All)
        {
            if (entity.DefId == defId)
            {
                return entity;
            }
        }

        return null;
    }
}
