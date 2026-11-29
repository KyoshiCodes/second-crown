using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Short training state for a unit placed in train mode (I). Sits on the unit's spot:
/// a column of gold light comes down, the unit rises out of it with a gold sheen (mustering), stands to in the ready
/// stance while a ring of eight drill stakes lights up one by one (drilling), then the sheen fades, the stance drops
/// back and a gold pop marks the finished unit (reporting).
/// Prototype feedback only: no costs, no training queue, nothing the sim knows about.
/// </summary>
public partial class TrainingSite : Node3D
{
    /// <summary>The unit being trained (already on the board, a sibling under Units).</summary>
    public Unit Unit { get; set; }

    /// <summary>Seconds from placement to the normal unit.</summary>
    public float Duration { get; set; } = 2.8f;

    /// <summary>0 when placed, 1 when finished.</summary>
    public float Progress => Mathf.Clamp(_t / Duration, 0f, 1f);

    /// <summary>What the panel shows for the current step.</summary>
    public string Step => Progress < MusterEnd ? "Mustering" : Progress < DrillEnd ? "Drilling" : "Reporting";

    /// <summary>Raised once, when the unit is at full size with its normal look.</summary>
    public event System.Action<TrainingSite> Finished;

    private const float MusterEnd = 0.3f, DrillEnd = 0.86f;
    private const int Stakes = 8;
    private static readonly Color Gold = new(1f, 0.84f, 0.38f);

    private float _t;
    private Vector3 _fullScale;
    private bool _wasReady;
    private float _radius;
    private MeshInstance3D _column;
    private StandardMaterial3D _columnMat, _ringMat, _sheenMat, _stakeOff, _stakeOn;
    private readonly List<MeshInstance3D> _stakeTips = new();
    private readonly List<MeshInstance3D> _sheened = new();
    private Node3D _ring;

    public override void _Ready()
    {
        SetMeta("fx", true);
        _fullScale = Unit.Scale;
        _wasReady = Unit.CombatReady;
        _radius = UnitFactory.Mounted(Unit.Kind) || Unit.Kind == "Catapult" ? 0.36f : 0.24f;
        Unit.Scale = _fullScale * 0.05f;

        // Gold sheen over every mesh of the unit while it trains (an overlay, so wear colours stay underneath).
        _sheenMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            AlbedoColor = new Color(Gold, 0.85f),
        };
        foreach (var n in Unit.FindChildren("*", "MeshInstance3D", true, false))
            if (n is MeshInstance3D mi && !mi.HasMeta("fx"))
            {
                mi.MaterialOverlay = _sheenMat;
                _sheened.Add(mi);
            }

        BuildColumn();
        BuildRing();
        Effects.Clash(GlobalPosition + new Vector3(0f, 0.03f, 0f), 0.6f, sparks: false);
    }

    public override void _Process(double delta)
    {
        if (Unit == null || !IsInstanceValid(Unit)) { QueueFree(); return; }
        _t += (float)delta;
        float p = Progress;

        // Mustering: the unit rises out of the light with a small overshoot.
        float m = Mathf.Clamp(p / MusterEnd, 0f, 1f);
        float grow = m < 1f ? Mathf.Lerp(0.05f, 1.08f, Mathf.SmoothStep(0f, 1f, m)) : Mathf.Lerp(1.08f, 1f, Mathf.Clamp((p - MusterEnd) / 0.08f, 0f, 1f));
        Unit.Scale = _fullScale * grow;
        if (p >= MusterEnd * 0.6f && !Unit.CombatReady && p < DrillEnd) Unit.SetReady(true);

        // Column: bright while mustering, gone by the middle of the drill.
        float columnA = p < MusterEnd ? 0.55f : Mathf.Lerp(0.55f, 0f, Mathf.Clamp((p - MusterEnd) / 0.25f, 0f, 1f));
        _columnMat.AlbedoColor = new Color(Gold, columnA * FxStyle.NightBoost(1.2f));
        _column.Visible = columnA > 0.01f;
        _column.Scale = new Vector3(1f + 0.06f * Mathf.Sin(_t * 18f), 1f, 1f + 0.06f * Mathf.Sin(_t * 18f));

        // Drill stakes light up one after another while drilling.
        float d = Mathf.Clamp((p - MusterEnd) / (DrillEnd - MusterEnd), 0f, 1f);
        int lit = Mathf.FloorToInt(d * Stakes + 0.001f);
        for (int i = 0; i < _stakeTips.Count; i++) _stakeTips[i].MaterialOverride = i < lit ? _stakeOn : _stakeOff;
        _ring.Rotation = new Vector3(0f, _t * 0.6f, 0f);
        _ringMat.AlbedoColor = new Color(Gold, 0.55f + 0.2f * Mathf.Sin(_t * 7f));

        // Reporting: the sheen fades, the stance goes back to what it was.
        float sheen = p < DrillEnd ? Mathf.Lerp(0.85f, 0.35f, d) : Mathf.Lerp(0.35f, 0f, (p - DrillEnd) / (1f - DrillEnd));
        _sheenMat.AlbedoColor = new Color(Gold, sheen);
        if (p >= DrillEnd && Unit.CombatReady != _wasReady) Unit.SetReady(_wasReady);

        if (_t >= Duration) Finish();
    }

    /// <summary>Leaves the unit as it should be when training stops early (undo) or finishes.</summary>
    public void Restore()
    {
        if (Unit == null || !IsInstanceValid(Unit)) return;
        Unit.Scale = _fullScale;
        foreach (var mi in _sheened) if (IsInstanceValid(mi)) mi.MaterialOverlay = null;
        Unit.SetReady(_wasReady);
    }

    private void Finish()
    {
        Restore();
        FxStyle.Pop(GetParent<Node3D>(), Position + new Vector3(0f, 0.05f, 0f), Gold, 1.6f);
        Finished?.Invoke(this);
        Finished = null;
        SetProcess(false);
        QueueFree();
    }

    private void BuildColumn()
    {
        _columnMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            AlbedoColor = new Color(Gold, 0.55f),
        };
        _column = new MeshInstance3D
        {
            Name = "Column",
            Mesh = new CylinderMesh { TopRadius = _radius * 0.45f, BottomRadius = _radius * 0.8f, Height = 1.1f, RadialSegments = 12, Rings = 1, CapTop = false, CapBottom = false, Material = _columnMat },
            Position = new Vector3(0f, 0.55f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_column);
    }

    private void BuildRing()
    {
        _ring = new Node3D { Name = "DrillRing" };
        AddChild(_ring);
        _ringMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(Gold, 0.6f),
        };
        _ring.AddChild(new MeshInstance3D
        {
            Name = "Ring",
            Mesh = new TorusMesh { InnerRadius = _radius * 0.92f, OuterRadius = _radius, Rings = 32, RingSegments = 4, Material = _ringMat },
            Scale = new Vector3(1f, 0.12f, 1f),
            Position = new Vector3(0f, 0.012f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        // Eight small stakes round the ring; their tips light gold as the drill goes on.
        _stakeOff = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.2f, 0.16f, 0.1f) };
        _stakeOn = new StandardMaterial3D
        {
            AlbedoColor = Gold,
            EmissionEnabled = true,
            Emission = Gold,
            EmissionEnergyMultiplier = 1.4f,
        };
        var post = Palette.Get("lumber_post");
        for (int i = 0; i < Stakes; i++)
        {
            float a = Mathf.Tau * i / Stakes;
            var at = new Vector3(Mathf.Sin(a) * (_radius + 0.04f), 0f, Mathf.Cos(a) * (_radius + 0.04f));
            _ring.AddChild(new MeshInstance3D
            {
                Name = $"Stake{i}",
                Mesh = new BoxMesh { Size = new Vector3(0.016f, 0.07f, 0.016f), Material = post },
                Position = at + new Vector3(0f, 0.035f, 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
            var tip = new MeshInstance3D
            {
                Name = $"Tip{i}",
                Mesh = new BoxMesh { Size = new Vector3(0.024f, 0.022f, 0.024f) },
                MaterialOverride = _stakeOff,
                Position = at + new Vector3(0f, 0.08f, 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            _ring.AddChild(tip);
            _stakeTips.Add(tip);
        }
    }
}
