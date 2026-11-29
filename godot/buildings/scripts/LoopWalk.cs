using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Walks an ambient unit around a closed loop of waypoints (living board). A waypoint with a stop name and a pause is
/// a place the walker lingers at, turning to face its <c>Look</c> point; the rest are lane corners it walks through.
/// No randomness: the loop, pauses and speeds are fixed, so it plays the same way every run (only weather speed
/// changes the pace, like every other unit). <see cref="Arrived"/> fires at each stop (Main uses it to set off
/// building activity, e.g. the woodcutter's delivery makes the Sawmill busy).
/// </summary>
public partial class LoopWalk : Node
{
    public readonly record struct Point(Vector3 At, string Stop = "", float Pause = 0f, Vector3? Look = null);

    public Unit Unit { get; set; }
    /// <summary>Short route name for the selection panel ("Well ↔ Farm ↔ market stall").</summary>
    public string Route { get; set; } = "";
    public List<Point> Points { get; } = new();

    /// <summary>Fires with the stop name when the walker reaches a stop.</summary>
    public event System.Action<LoopWalk, string> Arrived;

    private bool _active = true;
    private int _next;
    private float _wait;
    private Vector3? _look;

    /// <summary>What the walker is doing right now ("at the Well", "walking to the Farm").</summary>
    public string Doing { get; private set; } = "";

    /// <summary>Off: the walker is hidden and stands still where it is; on again, it carries on from there.</summary>
    public bool Active
    {
        get => _active;
        set
        {
            _active = value;
            if (Unit == null) return;
            Unit.Visible = value;
            if (!value) Unit.SetWalking(false);
        }
    }

    public override void _Ready()
    {
        if (Unit == null || Points.Count < 2) return;
        Unit.Position = Points[0].At;
        _wait = Points[0].Pause;
        _look = Points[0].Look;
        _next = 1;
        Doing = string.IsNullOrEmpty(Points[0].Stop) ? $"walking to {NextStop()}" : $"at {Points[0].Stop}";
    }

    private string NextStop()
    {
        for (int i = 0; i < Points.Count; i++)
        {
            var p = Points[(_next + i) % Points.Count];
            if (!string.IsNullOrEmpty(p.Stop)) return p.Stop;
        }
        return "?";
    }

    public override void _Process(double delta)
    {
        if (!_active || Unit == null || Points.Count < 2) return;
        float dt = (float)delta;
        if (_wait > 0f)
        {
            _wait -= dt;
            if (_look is Vector3 look) Unit.FaceTowards(look - Unit.Position, dt, 5f);
            if (_wait <= 0f) Doing = $"walking to {NextStop()}";
            return;
        }

        var p = Points[_next];
        var to = p.At - Unit.Position;
        to.Y = 0f;
        float step = Unit.MoveSpeed * dt;
        if (to.Length() <= step)
        {
            Unit.Position = p.At;
            _next = (_next + 1) % Points.Count;
            if (p.Pause > 0f)
            {
                _wait = p.Pause;
                _look = p.Look;
                Unit.SetWalking(false);
                Doing = $"at {p.Stop}";
                Arrived?.Invoke(this, p.Stop);
            }
            return;
        }
        Unit.SetWalking(true);
        Unit.Position += to.Normalized() * step;
        Unit.FaceTowards(to, dt);
    }
}
