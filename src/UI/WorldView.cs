using System;
using System.Collections.Generic;
using Godot;
using Lattice.Ai.Agents;
using Lattice.Core.Simulation;

namespace GameLatticeExample.UI;

/// <summary>
/// Live top-down map of the simulation: every entity drawn at its world X/Z
/// position, agent paths as polylines, facing ticks, and click-to-select.
/// The framework knows nothing about this view — it is pure host-side rendering,
/// which is exactly how a real game would sit on top of Game Lattice.
/// </summary>
public partial class WorldView : Control
{
    private const float PlayerSpeed = 5f;

    private Vector2 _center;
    private float _scale = 18f;
    private bool _fitted;

    public string? SelectedId { get; private set; }

    public event Action<Entity?>? SelectionChanged;

    public override void _Ready()
    {
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Stop;
        LatticeRuntime.Instance.SessionRebuilt += () =>
        {
            SelectedId = null;
            _fitted = false;
            SelectionChanged?.Invoke(null);
        };
    }

    public override void _Process(double delta)
    {
        MovePlayer(delta);
        QueueRedraw();
    }

    /// <summary>
    /// WASD nudges the entity tagged "player" — the framework has no player
    /// controller (that's the host's job), so this writes Position directly,
    /// the same way a real game's character controller would feed the sim.
    /// </summary>
    private void MovePlayer(double delta)
    {
        var session = LatticeRuntime.Instance?.Session;
        if (session is null || GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit)
        {
            return;
        }

        var direction = Vector2.Zero;
        if (Input.IsPhysicalKeyPressed(Key.W))
        {
            direction.Y -= 1;
        }

        if (Input.IsPhysicalKeyPressed(Key.S))
        {
            direction.Y += 1;
        }

        if (Input.IsPhysicalKeyPressed(Key.A))
        {
            direction.X -= 1;
        }

        if (Input.IsPhysicalKeyPressed(Key.D))
        {
            direction.X += 1;
        }

        if (direction == Vector2.Zero)
        {
            return;
        }

        foreach (var entity in session.World.All)
        {
            if (!entity.Tags.Contains("player"))
            {
                continue;
            }

            var step = direction.Normalized() * PlayerSpeed * (float)delta;
            entity.Position = new System.Numerics.Vector3(
                entity.Position.X + step.X, entity.Position.Y, entity.Position.Z + step.Y);
            break;
        }
    }

    public override void _GuiInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click:
                SelectAt(click.Position);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp }:
                _scale = Mathf.Clamp(_scale * 1.15f, 5f, 60f);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown }:
                _scale = Mathf.Clamp(_scale / 1.15f, 5f, 60f);
                break;
            case InputEventMouseMotion { ButtonMask: MouseButtonMask.Middle or MouseButtonMask.Right } drag:
                _center -= drag.Relative / _scale;
                break;
        }
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("101218"));
        var session = LatticeRuntime.Instance?.Session;
        if (session is null)
        {
            return;
        }

        if (!_fitted)
        {
            FitToEntities(session);
        }

        DrawGrid();

        var font = ThemeDB.FallbackFont;
        foreach (var entity in session.World.All)
        {
            var pos = ToScreen(entity.Position);
            var (color, radius) = Style(entity);

            var agent = entity.GetComponent<AgentComponent>();
            if (agent is { IsMoving: true })
            {
                DrawPath(agent, pos, color);
            }

            if (entity.InstanceId == SelectedId)
            {
                DrawArc(pos, radius + 5f, 0, Mathf.Tau, 32, Ui.Accent, 2f, antialiased: true);
            }

            DrawCircle(pos, radius, color);
            if (agent is not null)
            {
                var facing = new Vector2(agent.Facing.X, agent.Facing.Z);
                if (facing.LengthSquared() > 0.001f)
                {
                    DrawLine(pos, pos + facing.Normalized() * (radius + 6f), color, 2f, antialiased: true);
                }
            }

            var label = entity.Name ?? entity.DefId;
            var width = font.GetStringSize(label, fontSize: 12).X;
            DrawString(font, pos + new Vector2(-width / 2f, radius + 14f), label,
                fontSize: 12, modulate: new Color(1, 1, 1, 0.55f));
        }

        DrawString(font, new Vector2(10, 20),
            $"{session.World.Count} entities — click to inspect (again to cycle a stack), WASD moves the player, wheel zooms, right-drag pans",
            fontSize: 12, modulate: new Color(1, 1, 1, 0.35f));
    }

    private void DrawPath(AgentComponent agent, Vector2 from, Color color)
    {
        var faded = color with { A = 0.35f };
        var previous = from;
        for (var i = agent.PathIndex; i < agent.Path.Count; i++)
        {
            var next = ToScreen(agent.Path[i]);
            DrawLine(previous, next, faded, 1.5f, antialiased: true);
            previous = next;
        }

        if (agent.Path.Count > agent.PathIndex)
        {
            DrawCircle(ToScreen(agent.Path[^1]), 3f, faded);
        }
    }

    private static (Color Color, float Radius) Style(Entity entity)
    {
        if (entity.Tags.Contains("player"))
        {
            return (Ui.Accent, 9f);
        }

        if (entity.Tags.Contains("wolf") || entity.Tags.Contains("hostile") || entity.Tags.Contains("intruder"))
        {
            return (Ui.Error, 8f);
        }

        if (entity.Tags.Contains("boss"))
        {
            return (new Color("ba68c8"), 11f);
        }

        if (entity.GetComponent<AgentComponent>() is not null)
        {
            return (new Color("ffd54f"), 8f);
        }

        // inert props: chests, traps, attack nodes
        return (new Color("78909c"), 5f);
    }

    private void SelectAt(Vector2 screen)
    {
        var session = LatticeRuntime.Instance.Session;
        var hits = new List<(Entity Entity, float Distance)>();
        foreach (var entity in session.World.All)
        {
            var distance = ToScreen(entity.Position).DistanceTo(screen);
            if (distance < 18f)
            {
                hits.Add((entity, distance));
            }
        }

        hits.Sort((a, b) => a.Distance.CompareTo(b.Distance));

        // Entities can stack (the guard chases the player and stands on them);
        // clicking again cycles through everything under the cursor so nothing
        // is ever unselectable.
        Entity? best = null;
        if (hits.Count > 0)
        {
            var current = hits.FindIndex(h => h.Entity.InstanceId == SelectedId);
            best = hits[current >= 0 ? (current + 1) % hits.Count : 0].Entity;
        }

        SelectedId = best?.InstanceId;
        SelectionChanged?.Invoke(best);
    }

    private void DrawGrid()
    {
        var step = _scale;
        var origin = ToScreen(default);
        var faint = new Color(1, 1, 1, 0.04f);
        for (var x = origin.X % step; x < Size.X; x += step)
        {
            DrawLine(new Vector2(x, 0), new Vector2(x, Size.Y), faint);
        }

        for (var y = origin.Y % step; y < Size.Y; y += step)
        {
            DrawLine(new Vector2(0, y), new Vector2(Size.X, y), faint);
        }

        var axis = new Color(1, 1, 1, 0.10f);
        DrawLine(new Vector2(origin.X, 0), new Vector2(origin.X, Size.Y), axis);
        DrawLine(new Vector2(0, origin.Y), new Vector2(Size.X, origin.Y), axis);
    }

    private void FitToEntities(Lattice.Core.Simulation.GameSession session)
    {
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        var any = false;
        foreach (var entity in session.World.All)
        {
            var p = new Vector2(entity.Position.X, entity.Position.Z);
            min = min.Min(p);
            max = max.Max(p);
            any = true;
        }

        if (!any || Size.X < 1)
        {
            return;
        }

        _center = (min + max) / 2f;
        var extent = (max - min) + new Vector2(8, 8);
        _scale = Mathf.Clamp(Mathf.Min(Size.X / extent.X, Size.Y / extent.Y), 6f, 28f);
        _fitted = true;
    }

    private Vector2 ToScreen(System.Numerics.Vector3 world)
        => (new Vector2(world.X, world.Z) - _center) * _scale + Size / 2f;
}
