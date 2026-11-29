using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Short construction state for a building placed in build mode (A). Sits on the same tile as the building:
/// a dirt pad, a timber pile and stone blocks appear, scaffolding (poles, ledgers, braces) rises around the footprint,
/// the building grows up out of the pad inside it with dust puffs, then the scaffolding drops away with a gold pop and
/// the clean building is left. While it runs the building's lights stay off and its smoke does not emit.
/// Prototype feedback only: no costs, no build queue, nothing the sim knows about.
/// </summary>
public partial class ConstructionSite : Node3D
{
    /// <summary>The building being raised (a sibling on the same tile).</summary>
    public Node3D Building { get; set; }

    /// <summary>The building's local bounds at full size (sizes the pad and scaffolding).</summary>
    public Aabb Bounds { get; set; }

    /// <summary>Seconds from placement to the clean building.</summary>
    public float Duration { get; set; } = 3.4f;

    /// <summary>0 when placed, 1 when finished.</summary>
    public float Progress => Mathf.Clamp(_t / Duration, 0f, 1f);

    /// <summary>What the panel shows for the current step.</summary>
    public string Step => Progress < 0.14f ? "laying out the site"
        : Progress < 0.86f ? "raising the walls"
        : "striking the scaffolding";

    /// <summary>Raised once, when the scaffolding is gone and the building is at full size.</summary>
    public event System.Action<ConstructionSite> Finished;

    private float _t;
    private Node3D _scaffold, _pad;
    private float _nextDust = 0.35f;
    private int _dustCorner;
    private readonly List<(CpuParticles3D Fx, bool Was)> _particles = new();
    private readonly List<(Light3D Light, bool Was)> _lights = new();
    private Vector3[] _corners = System.Array.Empty<Vector3>();

    public override void _Ready()
    {
        SetMeta("fx", true);
        Mute(Building);
        Building.Scale = new Vector3(1f, 0.02f, 1f);

        // Footprint of the building, padded a little, kept inside the tile.
        const float pad = 0.07f, lim = 0.9f;
        float x0 = Mathf.Max(Bounds.Position.X - pad, -lim), x1 = Mathf.Min(Bounds.End.X + pad, lim);
        float z0 = Mathf.Max(Bounds.Position.Z - pad, -lim), z1 = Mathf.Min(Bounds.End.Z + pad, lim);
        float h = Mathf.Clamp(Bounds.End.Y * 0.8f + 0.06f, 0.36f, 1.25f);
        _corners = new[] { new Vector3(x0, 0f, z0), new Vector3(x1, 0f, z0), new Vector3(x0, 0f, z1), new Vector3(x1, 0f, z1) };

        BuildPad(x0, x1, z0, z1);
        BuildScaffold(x0, x1, z0, z1, h);
        Effects.Clash(GlobalPosition + new Vector3(0f, 0.04f, 0f), 1.1f, sparks: false);
    }

    public override void _Process(double delta)
    {
        if (Building == null || !IsInstanceValid(Building)) { QueueFree(); return; }
        float dt = (float)delta;
        _t += dt;
        float p = Progress;

        // Scaffolding goes up first, the building grows inside it, then the scaffolding drops away.
        float up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(p / 0.14f, 0f, 1f));
        float down = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((p - 0.86f) / 0.14f, 0f, 1f));
        _scaffold.Scale = new Vector3(1f, Mathf.Max(0.001f, up * (1f - down)), 1f);
        _pad.Scale = Vector3.One * Mathf.Max(0.001f, Mathf.Min(1f, p / 0.08f) * (1f - down * 0.9f));

        float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((p - 0.1f) / 0.74f, 0f, 1f));
        // A small hammer-blow judder on the way up, settling as it nears full height.
        float judder = 0.025f * (1f - grow) * Mathf.Abs(Mathf.Sin(_t * 15f));
        Building.Scale = new Vector3(1f, Mathf.Max(0.02f, grow - judder), 1f);

        // Dust kicks up at each corner in turn while the walls rise.
        _nextDust -= dt;
        if (_nextDust <= 0f && p > 0.1f && p < 0.86f && _corners.Length > 0)
        {
            _nextDust = 0.42f;
            var c = _corners[_dustCorner++ % _corners.Length];
            Effects.Clash(ToGlobal(c * 0.85f) + new Vector3(0f, 0.03f, 0f), 0.55f, sparks: false);
        }

        if (_t >= Duration) Finish();
    }

    private void Finish()
    {
        Building.Scale = Vector3.One;
        foreach (var (fx, was) in _particles) if (IsInstanceValid(fx)) fx.Emitting = was;
        foreach (var (light, was) in _lights) if (IsInstanceValid(light)) light.Visible = was;
        FxStyle.Pop(GetParent<Node3D>(), new Vector3(0f, 0.06f, 0f), new Color(1f, 0.85f, 0.4f), 2.4f);
        Effects.Clash(GlobalPosition + new Vector3(0f, 0.04f, 0f), 1.2f, sparks: false);
        Finished?.Invoke(this);
        Finished = null;
        SetProcess(false);
        QueueFree();
    }

    /// <summary>Lights off and smoke stopped while the building is going up (restored as they were on Finish).</summary>
    private void Mute(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is CpuParticles3D fx) { _particles.Add((fx, fx.Emitting)); fx.Emitting = false; }
            else if (child is Light3D light) { _lights.Add((light, light.Visible)); light.Visible = false; }
            Mute(child);
        }
    }

    private void BuildPad(float x0, float x1, float z0, float z1)
    {
        _pad = new Node3D { Name = "Pad" };
        AddChild(_pad);
        // Bare earth under the footprint, a timber pile and a few dressed stones by the front corner.
        Parts.Box(_pad, "Earth", new Vector3(x1 - x0, 0.012f, z1 - z0), new Vector3((x0 + x1) * 0.5f, 0.006f, (z0 + z1) * 0.5f), "dirt");
        var pile = Parts.Group(_pad, "Timber", new Vector3(Mathf.Min(x1 + 0.02f, 0.86f) - 0.14f, 0f, Mathf.Min(z1 + 0.06f, 0.9f) - 0.04f));
        for (int i = 0; i < 3; i++)
            Parts.Box(pile, $"Plank{i}", new Vector3(0.26f, 0.022f, 0.05f), new Vector3(0f, 0.012f + i * 0.022f, (i % 2) * 0.012f - 0.02f + i * 0.004f), "plank_new", new Vector3(0f, i * 4f, 0f));
        var stones = Parts.Group(_pad, "Stones", new Vector3(Mathf.Max(x0 - 0.02f, -0.86f) + 0.1f, 0f, Mathf.Min(z1 + 0.06f, 0.9f) - 0.04f));
        Parts.Box(stones, "Block0", new Vector3(0.07f, 0.05f, 0.06f), new Vector3(0f, 0.025f, 0f), "quarry_block");
        Parts.Box(stones, "Block1", new Vector3(0.07f, 0.05f, 0.06f), new Vector3(0.075f, 0.025f, 0.01f), "quarry_block", new Vector3(0f, 12f, 0f));
        Parts.Box(stones, "Block2", new Vector3(0.07f, 0.045f, 0.06f), new Vector3(0.035f, 0.07f, 0.005f), "quarry_block", new Vector3(0f, -8f, 0f));
        foreach (var m in _pad.FindChildren("*", "MeshInstance3D", true, false))
            ((MeshInstance3D)m).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    private void BuildScaffold(float x0, float x1, float z0, float z1, float h)
    {
        _scaffold = new Node3D { Name = "Scaffold" };
        AddChild(_scaffold);

        // Poles at the corners, plus one in the middle of any long side.
        var poles = new List<Vector2> { new(x0, z0), new(x1, z0), new(x0, z1), new(x1, z1) };
        if (x1 - x0 > 1.0f) { poles.Add(new((x0 + x1) * 0.5f, z0)); poles.Add(new((x0 + x1) * 0.5f, z1)); }
        if (z1 - z0 > 1.0f) { poles.Add(new(x0, (z0 + z1) * 0.5f)); poles.Add(new(x1, (z0 + z1) * 0.5f)); }
        int n = 0;
        foreach (var p in poles)
            Parts.Cyl(_scaffold, $"Pole{n++}", 0.016f, 0.018f, h + 0.06f, new Vector3(p.X, (h + 0.06f) * 0.5f, p.Y), "lumber_post", 6);

        // Ledgers round all four sides at three heights, a walk board on the top level.
        float w = x1 - x0, d = z1 - z0, cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
        for (int i = 1; i <= 3; i++)
        {
            float y = h * i / 3f;
            Parts.Box(_scaffold, $"LedgerN{i}", new Vector3(w, 0.022f, 0.026f), new Vector3(cx, y, z0), "plank_new");
            Parts.Box(_scaffold, $"LedgerS{i}", new Vector3(w, 0.022f, 0.026f), new Vector3(cx, y, z1), "plank_new");
            Parts.Box(_scaffold, $"LedgerW{i}", new Vector3(0.026f, 0.022f, d), new Vector3(x0, y, cz), "plank_new");
            Parts.Box(_scaffold, $"LedgerE{i}", new Vector3(0.026f, 0.022f, d), new Vector3(x1, y, cz), "plank_new");
        }
        Parts.Box(_scaffold, "WalkS", new Vector3(w, 0.014f, 0.09f), new Vector3(cx, h * 2f / 3f + 0.018f, z1 + 0.035f), "lumber_wood");
        Parts.Box(_scaffold, "WalkE", new Vector3(0.09f, 0.014f, d), new Vector3(x1 + 0.035f, h * 2f / 3f + 0.018f, cz), "lumber_wood");

        // Cross braces on the two sides that face the default camera (south and east).
        float spanS = Mathf.Sqrt(w * w + h * h), spanE = Mathf.Sqrt(d * d + h * h);
        Parts.Box(_scaffold, "BraceS", new Vector3(spanS, 0.016f, 0.016f), new Vector3(cx, h * 0.5f, z1 + 0.012f), "lumber_post",
            new Vector3(0f, 0f, Mathf.RadToDeg(Mathf.Atan2(h, w))));
        Parts.Box(_scaffold, "BraceE", new Vector3(0.016f, 0.016f, spanE), new Vector3(x1 + 0.012f, h * 0.5f, cz), "lumber_post",
            new Vector3(Mathf.RadToDeg(Mathf.Atan2(h, d)), 0f, 0f));

        // A ladder up the front.
        var ladder = Parts.Group(_scaffold, "Ladder", new Vector3(x0 + Mathf.Min(0.18f, w * 0.25f), 0f, z1 + 0.05f), new Vector3(-8f, 0f, 0f));
        Parts.Box(ladder, "RailL", new Vector3(0.012f, h * 0.7f, 0.012f), new Vector3(-0.035f, h * 0.35f, 0f), "lumber_post");
        Parts.Box(ladder, "RailR", new Vector3(0.012f, h * 0.7f, 0.012f), new Vector3(0.035f, h * 0.35f, 0f), "lumber_post");
        for (int i = 0; i < 4; i++)
            Parts.Box(ladder, $"Rung{i}", new Vector3(0.07f, 0.008f, 0.008f), new Vector3(0f, h * 0.7f * (i + 0.6f) / 4.6f, 0f), "lumber_post");
    }
}
