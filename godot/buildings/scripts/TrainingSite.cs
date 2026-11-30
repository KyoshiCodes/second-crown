using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// A short arrival at tile level, a ready pose while the drill stakes light up, and a gold ring at completion.
/// </summary>
public partial class TrainingSite : Node3D
{
    /// <summary>The unit being trained (already on the board, a sibling under Units).</summary>
    public Unit Unit { get; set; }
    public bool ReadyAfterTraining { get; set; }

    /// <summary>Seconds from placement to the normal unit.</summary>
    public float Duration { get; set; } = 2.8f;

    /// <summary>0 when placed, 1 when finished.</summary>
    public float Progress => Mathf.Clamp(_t / Duration, 0f, 1f);

    /// <summary>Set before adding the site to resume part-way (loading a save): 0..1 of <see cref="Duration"/>.</summary>
    public float StartProgress { set => _t = Mathf.Clamp(value, 0f, 1f) * Duration; }

    /// <summary>What the panel shows for the current step.</summary>
    public string Step => Progress < MusterEnd ? "Mustering" : Progress < DrillEnd ? "Drilling" : "Reporting";

    /// <summary>Raised once, when the unit is at full size with its normal look.</summary>
    public event System.Action<TrainingSite> Finished;

    private const float MusterEnd = 0.3f, DrillEnd = 0.86f;
    private const int Stakes = 8;
    private static readonly Color Gold = new(1f, 0.84f, 0.38f);
    private static readonly Color Bronze = new(0.30f, 0.19f, 0.09f);
    private static readonly Vector3 MusterScale = new(1f, 0.74f, 1f);

    public static float FootprintRadius(string kind) => kind == "Catapult" ? 0.52f : UnitFactory.Mounted(kind) ? 0.48f : 0.32f;

    private float _t;
    private Vector3 _fullScale;
    private float _radius;
    private StandardMaterial3D _ringMat, _stakeOff, _stakeOn;
    private readonly List<MeshInstance3D> _stakeTips = new();
    private Node3D _ring;

    public override void _Ready()
    {
        SetMeta("fx", true);
        _fullScale = Unit.Scale;
        _radius = FootprintRadius(Unit.Kind);
        BuildRing();
        Pose(Progress);
        if (_t == 0f) Effects.Clash(GlobalPosition + new Vector3(0f, 0.03f, 0f), 0.42f, sparks: false);
    }

    public override void _Process(double delta)
    {
        if (Unit == null || !IsInstanceValid(Unit)) { QueueFree(); return; }
        _t += (float)delta;
        Pose(Progress);
        if (_t >= Duration) Finish();
    }

    private void Pose(float p)
    {
        // Keep the feet on the tile as the rig comes up to its factory height.
        Unit.Scale = _fullScale * MusterScale.Lerp(Vector3.One, Mathf.SmoothStep(0f, MusterEnd, p));
        Unit.SetReady(p >= DrillEnd ? ReadyAfterTraining : p >= MusterEnd);

        // Drill stakes light up one after another while drilling.
        float d = Mathf.Clamp((p - MusterEnd) / (DrillEnd - MusterEnd), 0f, 1f);
        int lit = Mathf.FloorToInt(d * Stakes + 0.001f);
        for (int i = 0; i < _stakeTips.Count; i++) _stakeTips[i].MaterialOverride = i < lit ? _stakeOn : _stakeOff;
        _ringMat.AlbedoColor = Bronze.Lerp(Gold, Mathf.Lerp(0.65f, 1f, d));
        float settle = 1f - Mathf.SmoothStep(DrillEnd, 1f, p);
        _ring.Scale = new Vector3(1f, Mathf.Max(0.01f, settle), 1f);

    }

    private void Finish()
    {
        Unit.Scale = _fullScale;
        Unit.SetReady(ReadyAfterTraining);
        FxStyle.Pop(GetParent<Node3D>(), Position + new Vector3(0f, 0.035f, 0f), Gold, 0.95f);
        Finished?.Invoke(this);
        Finished = null;
        SetProcess(false);
        QueueFree();
    }

    private void BuildRing()
    {
        _ring = new Node3D { Name = "DrillRing" };
        AddChild(_ring);
        _ringMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = Bronze.Lerp(Gold, 0.65f),
        };
        _ring.AddChild(new MeshInstance3D
        {
            Name = "Ring",
            Mesh = new TorusMesh { InnerRadius = _radius - 0.048f, OuterRadius = _radius, Rings = 32, RingSegments = 6, Material = _ringMat },
            Scale = new Vector3(1f, 0.12f, 1f),
            Position = new Vector3(0f, 0.012f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        // Eight small stakes round the ring; their tips light gold as the drill goes on.
        _stakeOff = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Bronze };
        _stakeOn = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = Gold,
        };
        var post = Palette.Get("lumber_post");
        for (int i = 0; i < Stakes; i++)
        {
            float a = Mathf.Tau * i / Stakes;
            var at = new Vector3(Mathf.Sin(a) * (_radius + 0.04f), 0f, Mathf.Cos(a) * (_radius + 0.04f));
            _ring.AddChild(new MeshInstance3D
            {
                Name = $"Stake{i}",
                Mesh = new BoxMesh { Size = new Vector3(0.033f, 0.088f, 0.033f), Material = post },
                Position = at + new Vector3(0f, 0.044f, 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
            var tip = new MeshInstance3D
            {
                Name = $"Tip{i}",
                Mesh = new BoxMesh { Size = new Vector3(0.047f, 0.031f, 0.047f) },
                MaterialOverride = _stakeOff,
                Position = at + new Vector3(0f, 0.10f, 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            _ring.AddChild(tip);
            _stakeTips.Add(tip);
        }
    }
}
