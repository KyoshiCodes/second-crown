using System;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// A low-poly unit: a pivot rig built by UnitFactory plus an AnimationPlayer holding
/// keyframed "idle" and "walk" clips (real tracks, so they export to glTF with F8).
/// The model faces +Z. Movement is done by whoever owns the unit (Patrol, MarchPath);
/// they read <see cref="MoveSpeed"/>, which already includes the weather slow-down.
/// </summary>
public partial class Unit : Node3D
{
    public string Kind { get; set; } = "";
    public AnimationPlayer Player { get; set; }

    /// <summary>World units per second in clear weather (one tile is 2 wide).</summary>
    public float BaseSpeed { get; set; } = 0.3f;

    public float MoveSpeed => BaseSpeed * WeatherFx.WalkSpeed;
    public bool Walking { get; private set; }

    private bool _started;
    private CpuParticles3D _stepFx;
    private StandardMaterial3D _stepMat;
    private Weather _stepWeather = Weather.Clear;

    public override void _Ready()
    {
        _stepMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(0.95f, 0.98f, 1.0f, 0.85f),
        };
        _stepFx = new CpuParticles3D
        {
            Name = "StepFx",
            Position = new Vector3(0f, 0.02f, 0f),
            Emitting = false,
            Amount = 8,
            Lifetime = 0.35,
            Mesh = new BoxMesh { Size = new Vector3(0.018f, 0.018f, 0.018f), Material = _stepMat },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(0.04f, 0.005f, 0.04f),
            Direction = new Vector3(0f, 1f, -0.5f),
            Spread = 45f,
            Gravity = new Vector3(0f, -3.5f, 0f),
            InitialVelocityMin = 0.25f,
            InitialVelocityMax = 0.45f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        _stepFx.SetMeta("fx", true);
        AddChild(_stepFx);

        if (!_started) SetWalking(false);
    }

    public void SetWalking(bool walking)
    {
        if (_started && walking == Walking) return;
        _started = true;
        Walking = walking;
        Player?.Play(walking ? "walk" : "idle", 0.25);
    }

    public override void _Process(double delta)
    {
        // Snow and rain slow the walk cycle by the same factor as the movement, so feet don't skate.
        if (Player != null) Player.SpeedScale = Walking ? WeatherFx.WalkSpeed : 1f;

        if (_stepFx != null)
        {
            var w = WeatherFx.Current;
            _stepFx.Emitting = Walking && w != Weather.Clear;
            if (w != _stepWeather)
            {
                _stepWeather = w;
                _stepMat.AlbedoColor = w == Weather.Snow
                    ? new Color(0.95f, 0.98f, 1.0f, 0.85f)
                    : new Color(0.70f, 0.84f, 1.0f, 0.65f);
            }
        }
    }

    /// <summary>Turn smoothly to face along <paramref name="dir"/> (XZ plane).</summary>
    public void FaceTowards(Vector3 dir, float delta, float turnRate = 8f)
    {
        if (dir.LengthSquared() < 1e-6f) return;
        float target = Mathf.Atan2(dir.X, dir.Z); // +Z is the model's front
        var r = Rotation;
        r.Y = Mathf.LerpAngle(r.Y, target, Mathf.Min(1f, delta * turnRate));
        Rotation = r;
    }
}

/// <summary>Builds looping keyframed clips over a unit's pivot rig.</summary>
public sealed class ClipBuilder
{
    private readonly Node3D _root;
    private readonly Animation _anim;
    private readonly float _length;
    private readonly int _samples;

    public ClipBuilder(Node3D root, float length, int samples = 16)
    {
        _root = root;
        _length = length;
        _samples = samples;
        _anim = new Animation { Length = length, LoopMode = Animation.LoopModeEnum.Linear };
    }

    public Animation Animation => _anim;

    /// <summary>Rotation track: <paramref name="deltaDeg"/>(phase 0..2π) is added to the node's rest rotation.</summary>
    public ClipBuilder Rot(Node3D node, Func<float, Vector3> deltaDeg)
    {
        if (node == null) return this;
        var rest = node.RotationDegrees;
        int t = _anim.AddTrack(Animation.TrackType.Rotation3D);
        _anim.TrackSetPath(t, PathTo(node));
        for (int i = 0; i <= _samples; i++)
        {
            float p = Mathf.Tau * i / _samples;
            var e = (rest + deltaDeg(p)) * (Mathf.Pi / 180f);
            _anim.RotationTrackInsertKey(t, _length * i / _samples, Basis.FromEuler(e).GetRotationQuaternion());
        }
        return this;
    }

    /// <summary>Position track: <paramref name="delta"/>(phase) is added to the node's rest position.</summary>
    public ClipBuilder Pos(Node3D node, Func<float, Vector3> delta)
    {
        if (node == null) return this;
        var rest = node.Position;
        int t = _anim.AddTrack(Animation.TrackType.Position3D);
        _anim.TrackSetPath(t, PathTo(node));
        for (int i = 0; i <= _samples; i++)
        {
            float p = Mathf.Tau * i / _samples;
            _anim.PositionTrackInsertKey(t, _length * i / _samples, rest + delta(p));
        }
        return this;
    }

    private string PathTo(Node node)
    {
        string path = node.Name;
        for (var n = node.GetParent(); n != null && n != _root; n = n.GetParent())
            path = $"{n.Name}/{path}";
        return path;
    }
}
