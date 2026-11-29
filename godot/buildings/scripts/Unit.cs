using System;
using Godot;

namespace SecondCrownBuildings;

/// <summary>How a unit's attack lands: a melee hit at its weapon, or a projectile.</summary>
public enum StrikeKind { Melee, Arrow, Javelin, Stone }

/// <summary>
/// A low-poly unit: a pivot rig built by UnitFactory plus an AnimationPlayer holding
/// keyframed clips (real tracks, so they export to glTF with F8):
///   idle, walk   looping
///   ready        looping combat stance
///   attack       one shot; at <see cref="StrikeTime"/> it calls <see cref="Effects.Strike"/>
/// The model faces +Z. Movement is done by whoever owns the unit (Patrol, MarchPath);
/// they read <see cref="MoveSpeed"/>, which includes the weather slow-down and is 0 mid-attack.
/// </summary>
public partial class Unit : Node3D
{
    public string Kind { get; set; } = "";
    public AnimationPlayer Player { get; set; }

    /// <summary>World units per second in clear weather (one tile is 2 wide).</summary>
    public float BaseSpeed { get; set; } = 0.3f;
    /// <summary>Optional external speed scale (e.g. LoopWalk start/stop easing or snow caution).</summary>
    public float PaceScale { get; set; } = 1f;

    public float MoveSpeed => Attacking ? 0f : BaseSpeed * WeatherFx.WalkSpeed * PaceScale;
    public bool Walking { get; private set; }
    public bool CombatReady { get; private set; }
    public bool Attacking { get; private set; }

    // ---- combat data, filled in by UnitFactory
    public StrikeKind Strike { get; set; } = StrikeKind.Melee;
    /// <summary>Seconds into the attack clip when the blow lands / the shot is released.</summary>
    public float StrikeTime { get; set; } = 0.4f;
    /// <summary>Weapon point: where melee sparks fly, or where a projectile starts.</summary>
    public Node3D StrikeNode { get; set; }
    /// <summary>Thing that leaves the unit on release (javelin, catapult stone); hidden until the clip ends.</summary>
    public Node3D Ammo { get; set; }
    /// <summary>Projectile range in world units.</summary>
    public float Range { get; set; } = 1f;
    /// <summary>Size of the clash flash and spark burst.</summary>
    public float ClashScale { get; set; } = 1f;
    /// <summary>Footprint box extents for weather step splashes / snow kicks.</summary>
    public Vector3 StepExtents { get; set; } = new(0.04f, 0.005f, 0.04f);
    /// <summary>Optional world-space aim point for the next projectile (cleared on launch).</summary>
    public Vector3? AimTarget { get; set; }
    /// <summary>Whether the aimed projectile is a hit (frees cleanly on impact instead of leaving a ground puff).</summary>
    public bool AimHit { get; set; }

    private bool _started;
    private float _strikeLeft = -1f;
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
            EmissionBoxExtents = StepExtents,
            Direction = new Vector3(0f, 1f, -0.5f),
            Spread = 45f,
            Gravity = new Vector3(0f, -3.5f, 0f),
            InitialVelocityMin = 0.25f,
            InitialVelocityMax = 0.45f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        _stepFx.SetMeta("fx", true);
        AddChild(_stepFx);

        if (Player != null) Player.AnimationFinished += OnAnimationFinished;
        if (!_started) SetWalking(false);
    }

    public void SetWalking(bool walking)
    {
        if (_started && walking == Walking) return;
        _started = true;
        Walking = walking;
        if (!Attacking) PlayBase();
    }

    /// <summary>Combat stance on/off. Standing units switch between "ready" and "idle"; walking units keep walking.</summary>
    public void SetReady(bool ready)
    {
        if (ready == CombatReady) return;
        CombatReady = ready;
        if (!Attacking) PlayBase();
    }

    /// <summary>Plays the one-shot attack clip (ignored if one is already playing).</summary>
    public void Attack()
    {
        if (Attacking || Player == null || !Player.HasAnimation("attack")) return;
        Attacking = true;
        _strikeLeft = StrikeTime;
        Player.SpeedScale = 1f;
        Player.Play("attack", 0.12);
    }

    private void PlayBase()
    {
        string clip = Walking ? "walk" : CombatReady && Player?.HasAnimation("ready") == true ? "ready" : "idle";
        Player?.Play(clip, 0.25);
    }

    private void OnAnimationFinished(StringName name)
    {
        if ((string)name != "attack") return;
        Attacking = false;
        AimTarget = null;
        AimHit = false;
        if (Ammo != null) Ammo.Visible = true;
        PlayBase();
    }

    public override void _Process(double delta)
    {
        // Snow and rain slow the walk cycle by the same factor as the movement, so feet don't skate.
        if (Player != null) Player.SpeedScale = Walking && !Attacking ? Mathf.Max(0.25f, WeatherFx.WalkSpeed * PaceScale) : 1f;

        if (_strikeLeft > 0f)
        {
            _strikeLeft -= (float)delta;
            if (_strikeLeft <= 0f)
            {
                Effects.Strike(this);
                if (Ammo != null) Ammo.Visible = false;
            }
        }

        if (_stepFx != null)
        {
            var w = WeatherFx.Current;
            bool active = Walking && !Attacking && w != Weather.Clear;
            _stepFx.Emitting = active;
            if (active || w != _stepWeather)
            {
                _stepWeather = w;
                float d = DayCycle.Darkness;
                _stepMat.AlbedoColor = w == Weather.Snow
                    ? new Color(0.95f, 0.98f, 1.0f, 0.85f).Lerp(new Color(0.50f, 0.58f, 0.76f, 0.72f), d)
                    : new Color(0.70f, 0.84f, 1.0f, 0.65f).Lerp(new Color(0.36f, 0.46f, 0.66f, 0.48f), d);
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

/// <summary>Builds keyframed clips over a unit's pivot rig (looping by default; one-shot for attacks).</summary>
public sealed class ClipBuilder
{
    private readonly Node3D _root;
    private readonly Animation _anim;
    private readonly float _length;
    private readonly int _samples;

    public ClipBuilder(Node3D root, float length, int samples = 16, bool loop = true)
    {
        _root = root;
        _length = length;
        _samples = samples;
        _anim = new Animation { Length = length, LoopMode = loop ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None };
    }

    public Animation Animation => _anim;

    /// <summary>Rotation track: <paramref name="deltaDeg"/>(phase 0..2π; for one-shot clips phase/2π is time 0..1) is added to the node's rest rotation.</summary>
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
