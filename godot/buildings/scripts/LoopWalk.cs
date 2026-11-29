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
    /// <summary>Extra speed scale applied in heavy snow (townsfolk slow more than guards).</summary>
    public float SnowScale { get; set; } = 1f;
    /// <summary>Optional check returning a halt reason (e.g. damaged workplace or closed market); null means free to walk.</summary>
    public System.Func<string> HaltReason { get; set; }
    /// <summary>Whether to take the ready stance while halted (used for guards on alert).</summary>
    public bool HaltReadyStance { get; set; }
    public bool IsHalted { get; private set; }
    public string CurrentStop { get; private set; } = "";
    public List<Point> Points { get; } = new();

    /// <summary>Fires with the stop name when the walker reaches a stop.</summary>
    public event System.Action<LoopWalk, string> Arrived;

    private bool _active = true;
    private int _next;
    private float _wait;
    private float _accel = 1f;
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
            if (!value)
            {
                Unit.PaceScale = 1f;
                Unit.SetWalking(false);
            }
        }
    }

    public override void _Ready()
    {
        if (Unit == null || Points.Count < 2) return;
        Unit.Position = Points[0].At;
        _wait = Points[0].Pause;
        _look = Points[0].Look;
        if (_look is Vector3 look)
        {
            var dir = look - Unit.Position;
            dir.Y = 0f;
            if (dir.LengthSquared() > 1e-6f) Unit.Rotation = new Vector3(0f, Mathf.Atan2(dir.X, dir.Z), 0f);
        }
        _next = 1;
        CurrentStop = Points[0].Stop;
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

        string halt = HaltReason?.Invoke();
        if (!string.IsNullOrEmpty(halt))
        {
            IsHalted = true;
            Doing = halt;
            Unit.PaceScale = 1f;
            Unit.SetWalking(false);
            if (HaltReadyStance) Unit.SetReady(true);
            if (_look is Vector3 haltLook) Unit.FaceTowards(haltLook - Unit.Position, dt, 5f);
            return;
        }
        if (IsHalted)
        {
            IsHalted = false;
            if (HaltReadyStance) Unit.SetReady(false);
            _accel = 0.35f;
            Doing = _wait > 0f && !string.IsNullOrEmpty(CurrentStop) ? $"at {CurrentStop}" : $"walking to {NextStop()}";
        }

        if (_wait > 0f)
        {
            _wait -= dt;
            Unit.PaceScale = 1f;
            if (_look is Vector3 look) Unit.FaceTowards(look - Unit.Position, dt, 5f);
            if (_wait <= 0f)
            {
                CurrentStop = "";
                _accel = 0.35f;
                Doing = $"walking to {NextStop()}";
            }
            return;
        }

        var p = Points[_next];
        var to = p.At - Unit.Position;
        to.Y = 0f;
        float dist = to.Length();

        float snowK = WeatherFx.Current == Weather.Snow ? SnowScale : 1f;
        _accel = Mathf.MoveToward(_accel, 1f, dt * 2.6f);
        float approach = p.Pause > 0f ? Mathf.Clamp(dist / 0.22f, 0.38f, 1f) : 1f;
        Unit.PaceScale = snowK * _accel * approach;

        float step = Unit.MoveSpeed * dt;
        if (dist <= step)
        {
            Unit.Position = p.At;
            _next = (_next + 1) % Points.Count;
            if (p.Pause > 0f)
            {
                float pauseScale = WeatherFx.Current switch { Weather.Snow => 1.35f, Weather.Rain => 1.15f, _ => 1f };
                _wait = p.Pause * pauseScale;
                _look = p.Look;
                CurrentStop = p.Stop;
                Unit.PaceScale = 1f;
                Unit.SetWalking(false);
                Doing = $"at {p.Stop}";
                Arrived?.Invoke(this, p.Stop);
            }
            else
            {
                float rem = step - dist;
                var nextPt = Points[_next];
                var nextTo = nextPt.At - Unit.Position;
                nextTo.Y = 0f;
                if (rem > 1e-4f && nextTo.Length() > 1e-4f)
                {
                    Unit.SetWalking(true);
                    Unit.Position += nextTo.Normalized() * Mathf.Min(rem, nextTo.Length());
                    Unit.FaceTowards(nextTo, dt, 10f);
                }
            }
            return;
        }

        Unit.SetWalking(true);
        Unit.Position += to.Normalized() * step;
        Vector3 faceDir = to;
        if (p.Pause == 0f && dist < 0.16f)
        {
            var nextTo = Points[(_next + 1) % Points.Count].At - p.At;
            nextTo.Y = 0f;
            if (nextTo.LengthSquared() > 1e-5f)
            {
                float blend = 1f - dist / 0.16f;
                faceDir = to.Normalized().Lerp(nextTo.Normalized(), blend * 0.65f);
            }
        }
        Unit.FaceTowards(faceDir, dt, 9f);
    }
}
