using System;
using Godot;
using Lattice.Ai;
using Lattice.Core.Content;
using Lattice.Core.Hosting;
using Lattice.Core.Hosting.Standalone;
using Lattice.Core.Simulation;
using Lattice.Narrative;
using Lattice.Rpg;
using Lattice.World;

namespace GameLatticeExample;

/// <summary>
/// The bridge between Godot and Game Lattice: builds the <see cref="GameSession"/>
/// from the five hosting seams, loads <c>res://content</c>, and advances the
/// simulation on a fixed 30 Hz step from Godot's frame loop. Everything UI-side
/// reads the session through this node.
/// </summary>
public partial class LatticeRuntime : Node
{
    public const float TickSeconds = 1f / 30f;
    private const int MaxStepsPerFrame = 8;
    private const int RandomSeed = 12345;

    private float _accumulator;
    private TimedStubAnimationService _animation = null!;
    private IContentSource _content = null!;

    public static LatticeRuntime Instance { get; private set; } = null!;

    public GameSession Session { get; private set; } = null!;

    public RpgRuntime Rpg { get; private set; } = null!;

    public NarrativeRuntime Narrative { get; private set; } = null!;

    public AiRuntime Ai { get; private set; } = null!;

    public WorldRuntime World { get; private set; } = null!;

    /// <summary>The lifecycle def currently booted (a lifecycle is a bootable scene).</summary>
    public string LifecycleId { get; private set; } = "lifecycle_default";

    /// <summary>Simulation speed multiplier; 0 pauses, 60 fast-forwards a game day in seconds.</summary>
    public float TimeScale { get; set; } = 1f;

    /// <summary>Raised for every framework log line (also mirrored to the Godot output).</summary>
    public event Action<LogLevel, string>? LogEmitted;

    /// <summary>Raised after every content (re)load — including hot reloads — with the report.</summary>
    public event Action<ContentLoadReport>? ContentReloaded;

    /// <summary>Raised after the session is rebuilt (boot or scene switch). UI must re-resolve entities.</summary>
    public event Action? SessionRebuilt;

    public override void _Ready()
    {
        Instance = this;
        BuildSession(LifecycleId);
    }

    public override void _Process(double delta)
    {
        _accumulator += (float)delta * TimeScale;
        var steps = 0;
        while (_accumulator >= TickSeconds && steps < MaxStepsPerFrame)
        {
            Step();
            _accumulator -= TickSeconds;
            steps++;
        }

        // Never let a slow frame snowball into a spiral of catch-up ticks.
        if (steps == MaxStepsPerFrame)
        {
            _accumulator = 0f;
        }
    }

    public override void _ExitTree()
    {
        _content.Dispose();
    }

    /// <summary>Advance exactly one 30 Hz simulation tick.</summary>
    public void Step()
    {
        Session.AdvanceTick(TickSeconds);
        _animation.Advance(TickSeconds);
    }

    /// <summary>Tear the session down and boot a different lifecycle (demo scene).</summary>
    public void Reboot(string lifecycleId)
    {
        _content.Dispose();
        BuildSession(lifecycleId);
        SessionRebuilt?.Invoke();
    }

    private void BuildSession(string lifecycleId)
    {
        LifecycleId = lifecycleId;
        _accumulator = 0f;

        // The five hosting seams. Standalone implementations ship in the box;
        // only logging is wired into Godot here. A production game would also
        // swap in NavigationServer paths, AnimationPlayer, and raycast queries.
        var logger = new GodotLatticeLogger(this);
        var host = new StandaloneHost(RandomSeed, logger);
        var contentRoot = ProjectSettings.GlobalizePath("res://content");
        _content = new DirectoryContentSource(contentRoot);
        _animation = new TimedStubAnimationService();
        var services = new HostServices
        {
            Host = host,
            Content = _content,
            Navigation = new Lattice.World.Navigation.GridNavigationService(),
            Animation = _animation,
            Physics = new PermissivePhysicsQueryService(),
        };

        // Modules attach in dependency order, then content loads once.
        Session = GameSession.Create(services, LatticeWorld.AddDefTypes(LatticeAi.CreateDefTypes()));
        Rpg = LatticeRpg.Attach(Session);
        Narrative = LatticeNarrative.Attach(Session, Rpg);
        Ai = LatticeAi.Attach(Session, Rpg, Narrative);
        World = LatticeWorld.Attach(Session, Rpg);

        Session.ContentLoaded += report => ContentReloaded?.Invoke(report);
        var loadReport = Session.LoadContent();
        foreach (var error in loadReport.Errors)
        {
            logger.Log(LogLevel.Error, error);
        }

        logger.Log(LogLevel.Info, $"Content loaded: {loadReport.DefsLoaded} def(s), {loadReport.Errors.Count} error(s).");
        Session.EnableHotReload();

        if (!Session.Boot(lifecycleId))
        {
            logger.Log(LogLevel.Error, $"Boot failed: no lifecycle def '{lifecycleId}'.");
        }

        Session.Events.DispatchPending();
    }

    private void EmitLog(LogLevel level, string message) => LogEmitted?.Invoke(level, message);

    /// <summary>Forwards framework logs to Godot's output and to the in-game console.</summary>
    private sealed class GodotLatticeLogger(LatticeRuntime owner) : ILatticeLogger
    {
        public void Log(LogLevel level, string message)
        {
            switch (level)
            {
                case LogLevel.Error:
                    GD.PushError($"[lattice] {message}");
                    break;
                case LogLevel.Warning:
                    GD.PushWarning($"[lattice] {message}");
                    break;
                default:
                    GD.Print($"[lattice] {message}");
                    break;
            }

            owner.EmitLog(level, message);
        }
    }
}
