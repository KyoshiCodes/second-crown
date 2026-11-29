using Godot;

namespace SecondCrownBuildings;

/// <summary>Walks a unit back and forth between two points with a pause at each end.</summary>
public partial class Patrol : Node
{
    public Unit Unit { get; set; }
    public Vector3 A { get; set; }
    public Vector3 B { get; set; }
    public float Pause { get; set; } = 1.6f;

    private bool _towardB = true;
    private float _wait;

    public override void _Process(double delta)
    {
        if (Unit == null) return;
        float dt = (float)delta;
        if (_wait > 0f)
        {
            _wait -= dt;
            if (_wait <= 0f) Unit.SetWalking(true);
            return;
        }

        var target = _towardB ? B : A;
        var to = target - Unit.Position;
        float step = Unit.MoveSpeed * dt;
        if (to.Length() <= step)
        {
            Unit.Position = target;
            _towardB = !_towardB;
            _wait = Pause;
            Unit.SetWalking(false);
            return;
        }
        Unit.SetWalking(true);
        Unit.Position += to.Normalized() * step;
        Unit.FaceTowards(to, dt);
    }
}
