using Godot;

namespace SecondCrownShell;

/// <summary>Soft snowfall drawn behind the panels in Night mode. Seeded, so check screenshots match run to run.</summary>
public partial class SnowLayer : Control
{
    private struct Flake { public Vector2 P; public float R, Speed, Sway, Phase; }

    private const int Count = 150;
    private readonly Flake[] _flakes = new Flake[Count];
    private float _time;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var rng = new RandomNumberGenerator { Seed = 2026 };
        for (int i = 0; i < Count; i++)
            _flakes[i] = new Flake
            {
                P = new Vector2(rng.Randf(), rng.Randf()),
                R = rng.RandfRange(1.0f, 3.0f),
                Speed = rng.RandfRange(0.025f, 0.07f),
                Sway = rng.RandfRange(4f, 14f),
                Phase = rng.Randf() * Mathf.Tau,
            };
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        _time += (float)delta;
        for (int i = 0; i < Count; i++)
        {
            ref var f = ref _flakes[i];
            f.P.Y += f.Speed * (0.6f + f.R * 0.25f) * (float)delta;
            if (f.P.Y > 1.02f) f.P.Y -= 1.04f;
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        var size = Size;
        foreach (var f in _flakes)
        {
            float x = f.P.X * size.X + Mathf.Sin(_time * 0.7f + f.Phase) * f.Sway;
            DrawCircle(new Vector2(x, f.P.Y * size.Y), f.R, new Color(0.93f, 0.96f, 1f, 0.30f + f.R * 0.15f));
        }
    }
}
