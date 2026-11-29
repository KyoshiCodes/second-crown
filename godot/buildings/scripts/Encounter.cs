using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SecondCrownBuildings;

public enum Team { Player, Hostile }

public enum EncounterState { Mustering, Advancing, Fighting, Over }

/// <summary>One unit taking part in a skirmish.</summary>
public sealed class Combatant
{
    public Unit Unit;
    public Team Team;
    public int Hp, MaxHp;
    public bool Down;
    public float Cooldown;
    public float SwingGlow, HitGlow;
    public float RingScale = 1f;
    public string Action = "mustering";
    public Label3D Pips;
    public MeshInstance3D Ring;
    public StandardMaterial3D RingMat;
    public Vector3 Slot; // lateral offset so two units don't pile onto one point of the same enemy
}

/// <summary>
/// A short prototype skirmish (K) on the open field row: four player units (halberdier, spearman, ranger, cavalry)
/// form up at the meadow's east edge,
/// four hostiles (reef raider, militia, cedar stalker, outrider) come in from the Quarry side. Each unit walks to the nearest living
/// enemy until it is in reach (melee) or in range (ranged), turns to face it, takes its combat stance and attacks on
/// a cooldown using the unit's existing "attack" clip, so the clash sparks and projectiles come from
/// <see cref="Effects"/> as usual. A hit lands at the strike frame (plus flight time for projectiles) and takes one
/// pip; a unit at 0 falls. The first side with nobody standing loses.
///
/// Not a combat system: no stats beyond hit points, reach and a hit chance. Weather plays in: units walk at the
/// weather speed, snow caps / step splashes follow the sky, and rain or snow cut ranged accuracy.
/// The night only changes looks (team rings glow a little more). All nodes added here are tagged "fx" except the
/// units themselves; the units are ordinary <see cref="UnitFactory"/> units, which F8 already exports.
/// Seeded random numbers: the same encounter number plays out the same way.
/// </summary>
public partial class Encounter : Node3D
{
    public static readonly Color PlayerColor = new(0.32f, 0.62f, 1f);
    public static readonly Color HostileColor = new(1f, 0.34f, 0.26f);

    public const float MeleeReach = 0.34f;
    public const float MountedMeleeReach = 0.44f;
    public const float MeleeHitChance = 0.75f;

    public EncounterState State { get; private set; } = EncounterState.Mustering;
    public Team? Winner { get; private set; }
    public int Exchanges { get; private set; }
    public int Number { get; private set; }
    public float Elapsed { get; private set; }
    public IReadOnlyList<Combatant> Combatants => _all;

    /// <summary>Unit wear stage to apply to spawned units (Main passes the current U stage).</summary>
    public WearStage UnitWear { get; set; } = WearStage.Clean;

    /// <summary>Raised when the state, a hit point or a unit's action changes.</summary>
    public event System.Action Changed;

    private readonly List<Combatant> _all = new();
    private RandomNumberGenerator _rng;
    private float _musterLeft = 1.0f;
    private float _overTime;
    private const int MaxExchanges = 56; // safety net: settle on hit points if nobody falls

    public Encounter(int number)
    {
        Number = number;
        _rng = new RandomNumberGenerator { Seed = (ulong)(1000 + number * 7919) };
    }

    public Encounter() : this(1) { }

    /// <summary>Ranged hit chance under the current weather (rain and snow make shots wobble).</summary>
    public static float RangedHitChance => WeatherFx.Current switch
    {
        Weather.Rain => 0.5f,
        Weather.Snow => 0.45f,
        _ => 0.65f,
    };

    public override void _Ready()
    {
        // The fight runs along the open field row south of the Barracks and Market (row 3, z 1.5 - 2.8).
        // Player squad forms up at the meadow's east edge, facing east; hostiles come in from the Quarry side.
        Spawn("Halberdier", Team.Player, new Vector3(1.5f, 0f, 1.72f), 3, new Vector3(0f, 0f, -0.12f));
        Spawn("Spearman", Team.Player, new Vector3(1.5f, 0f, 2.22f), 3, new Vector3(0f, 0f, 0.12f));
        Spawn("Ranger", Team.Player, new Vector3(1.08f, 0f, 1.97f), 2, Vector3.Zero);
        Spawn("Cavalry", Team.Player, new Vector3(1.3f, 0f, 2.62f), 3, new Vector3(0f, 0f, 0.16f));
        Spawn("ReefRaider", Team.Hostile, new Vector3(4.3f, 0f, 1.72f), 3, new Vector3(0f, 0f, -0.12f));
        Spawn("Militia", Team.Hostile, new Vector3(4.3f, 0f, 2.22f), 3, new Vector3(0f, 0f, 0.12f));
        Spawn("CedarStalker", Team.Hostile, new Vector3(4.66f, 0f, 1.97f), 2, Vector3.Zero);
        Spawn("Outrider", Team.Hostile, new Vector3(4.5f, 0f, 2.62f), 3, new Vector3(0f, 0f, 0.16f));
        Changed?.Invoke();
    }

    private void Spawn(string kind, Team team, Vector3 at, int hp, Vector3 slot)
    {
        var u = UnitFactory.Create(kind);
        u.Name = $"{team}_{kind}_{_all.Count}";
        u.Position = at;
        u.RotationDegrees = new Vector3(0f, team == Team.Player ? 90f : -90f, 0f);
        AddChild(u);
        Wear.Apply(u, UnitWear);
        WeatherFx.ApplyTo(u);
        u.Player?.Advance(_all.Count * 0.41);

        float ringScale = UnitFactory.Mounted(kind) ? 1.45f : 1f;
        var c = new Combatant { Unit = u, Team = team, Hp = hp, MaxHp = hp, Slot = slot, RingScale = ringScale, Cooldown = _rng.RandfRange(0.1f, 0.7f) };
        (c.Ring, c.RingMat) = MakeRing(team, fx: true);
        c.Ring.Scale = new Vector3(ringScale, 0.15f, ringScale);
        u.AddChild(c.Ring);

        c.Pips = new Label3D
        {
            Name = "HpPips",
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            FontSize = 32,
            OutlineSize = 10,
            OutlineModulate = new Color(0.04f, 0.03f, 0.03f, 0.96f),
            PixelSize = 0.0022f,
            Modulate = team == Team.Player ? PlayerColor : HostileColor,
            Position = new Vector3(0f, UnitFactory.Mounted(kind) ? 0.64f : 0.52f, 0f),
        };
        c.Pips.SetMeta("fx", true);
        u.AddChild(c.Pips);
        UpdatePips(c);

        FxStyle.Pop(this, at + new Vector3(0f, 0.05f, 0f), team == Team.Player ? PlayerColor : HostileColor, 0.7f);
        _all.Add(c);
    }

    /// <summary>
    /// Flat team ring under a unit. In play it is tagged "fx" (never touched by Wear or the F8 strip);
    /// F8 also writes a clean copy as TeamRing_Player.glb / TeamRing_Hostile.glb.
    /// </summary>
    public static (MeshInstance3D, StandardMaterial3D) MakeRing(Team team, bool fx)
    {
        var mat = new StandardMaterial3D
        {
            ResourceName = $"team_{team.ToString().ToLower()}",
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(team == Team.Player ? PlayerColor : HostileColor, 0.8f),
        };
        var ring = new MeshInstance3D
        {
            Name = $"TeamRing_{team}",
            Mesh = new TorusMesh { InnerRadius = 0.095f, OuterRadius = 0.12f, Rings = 24, RingSegments = 4, Material = mat },
            Scale = new Vector3(1f, 0.15f, 1f),
            Position = new Vector3(0f, 0.012f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        if (fx) ring.SetMeta("fx", true);
        return (ring, mat);
    }

    public static string PipText(int hp, int max) => new string('●', Mathf.Max(hp, 0)) + new string('○', Mathf.Max(max - hp, 0));

    private static void UpdatePips(Combatant c) => c.Pips.Text = c.Down ? "" : PipText(c.Hp, c.MaxHp);

    public bool Contains(Unit u) => _all.Any(c => c.Unit == u);

    public Combatant Find(Unit u) => _all.FirstOrDefault(c => c.Unit == u);

    /// <summary>Fade everything out and free the encounter.</summary>
    public void Dismiss()
    {
        foreach (var c in _all)
            if (IsInstanceValid(c.Unit))
                FxStyle.Pop(this, c.Unit.Position + new Vector3(0f, 0.05f, 0f), new Color(0.85f, 0.85f, 0.8f), 0.6f);
        SetProcess(false);
        foreach (var c in _all)
            if (IsInstanceValid(c.Unit)) c.Unit.Visible = false;
        GetTree().CreateTimer(0.5).Timeout += () => { if (IsInstanceValid(this)) QueueFree(); };
    }

    // ---------------------------------------------------------------- loop

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        Elapsed += dt;

        // Team rings stay legible in snow and at night, and pulse warmly when a unit swings or takes a hit.
        float baseA = Mathf.Lerp(WeatherFx.Current == Weather.Snow ? 0.88f : 0.78f, 0.98f, DayCycle.Darkness);
        foreach (var c in _all)
        {
            if (c.Down) continue;
            c.SwingGlow = Mathf.Max(0f, c.SwingGlow - dt * 2.8f);
            c.HitGlow = Mathf.Max(0f, c.HitGlow - dt * 3.5f);
            var baseCol = c.Team == Team.Player ? PlayerColor : HostileColor;
            var col = baseCol.Lerp(new Color(1f, 0.88f, 0.48f), c.SwingGlow * 0.45f)
                             .Lerp(new Color(1f, 0.96f, 0.82f), c.HitGlow * 0.75f);
            float pulse = Mathf.Max(c.SwingGlow, c.HitGlow);
            c.RingMat.AlbedoColor = new Color(col, Mathf.Min(1f, baseA + 0.15f * pulse));
            float s = c.RingScale * (1f + 0.14f * pulse);
            c.Ring.Scale = new Vector3(s, 0.15f, s);
        }

        switch (State)
        {
            case EncounterState.Mustering:
                _musterLeft -= dt;
                if (_musterLeft <= 0f)
                {
                    foreach (var c in _all) c.Unit.SetReady(true);
                    SetState(EncounterState.Advancing);
                }
                break;
            case EncounterState.Advancing:
            case EncounterState.Fighting:
                Step(dt);
                break;
            case EncounterState.Over:
                _overTime += dt;
                break;
        }
    }

    private void SetState(EncounterState s)
    {
        if (State == s) return;
        State = s;
        Changed?.Invoke();
    }

    private void SetAction(Combatant c, string a)
    {
        if (c.Action == a) return;
        c.Action = a;
        Changed?.Invoke();
    }

    private void Step(float dt)
    {
        bool anyInReach = false;
        foreach (var c in _all)
        {
            if (c.Down) continue;
            var target = Nearest(c);
            if (target == null) continue;
            var u = c.Unit;
            var to = target.Unit.Position - u.Position;
            to.Y = 0f;
            float reach = Reach(u);
            float dist = to.Length();

            if (dist > reach)
            {
                // Walk toward the enemy (to a slot beside it for melee, so two attackers don't stack).
                var goal = target.Unit.Position + (u.Strike == StrikeKind.Melee ? c.Slot : Vector3.Zero);
                var dir = goal - u.Position;
                dir.Y = 0f;
                float step = u.MoveSpeed * dt;
                if (dir.Length() > 0.001f)
                {
                    u.SetWalking(true);
                    u.Position += dir.Normalized() * Mathf.Min(step, dir.Length());
                    u.FaceTowards(dir, dt);
                }
                SetAction(c, "advancing");
            }
            else
            {
                anyInReach = true;
                u.SetWalking(false);
                u.FaceTowards(to, dt, 10f);
                SetAction(c, u.Strike == StrikeKind.Melee ? "fighting" : "shooting");
                c.Cooldown -= dt;
                // Only swing once roughly facing the target, so sparks and shots point the right way.
                var fwd = u.GlobalBasis.Z;
                fwd.Y = 0f;
                float facing = fwd.Normalized().Dot(to.Normalized());
                if (c.Cooldown <= 0f && !u.Attacking && facing > 0.9f)
                    StartAttack(c, target);
            }
        }
        Separate();
        if (anyInReach) SetState(EncounterState.Fighting);
    }

    private static float Reach(Unit u) => u.Strike == StrikeKind.Melee
        ? (UnitFactory.Mounted(u.Kind) ? MountedMeleeReach : MeleeReach)
        : Mathf.Min(u.Range - 0.1f, 1.55f);

    private Combatant Nearest(Combatant c)
    {
        Combatant best = null;
        float bestD = float.MaxValue;
        foreach (var o in _all)
        {
            if (o.Down || o.Team == c.Team) continue;
            float d = o.Unit.Position.DistanceSquaredTo(c.Unit.Position);
            if (d < bestD) { bestD = d; best = o; }
        }
        return best;
    }

    /// <summary>Pushes living units apart so they don't stand inside each other.</summary>
    private void Separate()
    {
        for (int i = 0; i < _all.Count; i++)
        for (int j = i + 1; j < _all.Count; j++)
        {
            var a = _all[i];
            var b = _all[j];
            if (a.Down || b.Down) continue;
            float minGap = UnitFactory.Mounted(a.Unit.Kind) || UnitFactory.Mounted(b.Unit.Kind) ? 0.28f : 0.21f;
            var d = b.Unit.Position - a.Unit.Position;
            d.Y = 0f;
            float len = d.Length();
            if (len >= minGap || len < 1e-4f) continue;
            var push = d / len * (minGap - len) * 0.5f;
            a.Unit.Position -= push;
            b.Unit.Position += push;
        }
    }

    private void StartAttack(Combatant c, Combatant target)
    {
        var u = c.Unit;
        float chance = u.Strike == StrikeKind.Melee ? MeleeHitChance : RangedHitChance;
        bool hit = _rng.Randf() < chance; // rolled now so visuals and outcome stay aligned
        float flight = 0f;
        if (u.Strike != StrikeKind.Melee)
        {
            Vector3 aim;
            if (hit)
            {
                aim = target.Unit.GlobalPosition + new Vector3(0f, 0.22f, 0f);
            }
            else
            {
                var to = target.Unit.GlobalPosition - u.GlobalPosition;
                to.Y = 0f;
                var fwd = to.Length() > 0.01f ? to.Normalized() : Vector3.Right;
                var side = new Vector3(-fwd.Z, 0f, fwd.X) * (_rng.Randf() < 0.5f ? -0.22f : 0.22f);
                var missPos = target.Unit.GlobalPosition + fwd * 0.26f + side;
                aim = new Vector3(missPos.X, 0.01f, missPos.Z);
            }
            u.AimTarget = aim;
            u.AimHit = hit;
            flight = Effects.FlightTime(u.Strike, u.GlobalPosition.DistanceTo(aim));
        }

        u.Attack();
        if (!u.Attacking)
        {
            u.AimTarget = null;
            u.AimHit = false;
            return;
        }
        c.SwingGlow = 1f;
        c.Cooldown = _rng.RandfRange(1.5f, 2.4f);
        Exchanges++;
        GetTree().CreateTimer(u.StrikeTime + flight).Timeout += () => Resolve(c, target, hit);
        Changed?.Invoke();
    }

    private void Resolve(Combatant attacker, Combatant target, bool hit)
    {
        if (!IsInstanceValid(this) || State == EncounterState.Over || attacker.Down || target.Down) return;
        if (!IsInstanceValid(target.Unit)) return;
        var at = target.Unit.Position + new Vector3(0f, 0.42f, 0f);
        if (!hit)
        {
            FloatText(at, "miss", new Color(0.84f, 0.88f, 0.94f));
        }
        else
        {
            target.Hp--;
            target.HitGlow = 1f;
            Effects.HitSpark(target.Unit.GlobalPosition + new Vector3(0f, 0.22f, 0f), attacker.Unit.Strike == StrikeKind.Melee ? 0.75f : 0.65f);
            FloatText(at, "-1", new Color(1f, 0.42f, 0.28f));
            UpdatePips(target);
            if (target.Hp <= 0) Fall(target);
            else Flinch(target.Unit);
        }

        if (Exchanges >= MaxExchanges && State != EncounterState.Over)
            Finish(TotalHp(Team.Player) >= TotalHp(Team.Hostile) ? Team.Player : Team.Hostile);
        Changed?.Invoke();
    }

    private int TotalHp(Team t) => _all.Where(c => c.Team == t && !c.Down).Sum(c => c.Hp);

    private void Fall(Combatant c)
    {
        c.Down = true;
        c.Action = "down";
        UpdatePips(c);
        var u = c.Unit;
        u.SetWalking(false);
        u.Player?.Pause();
        c.RingMat.AlbedoColor = new Color(0.4f, 0.4f, 0.4f, 0.45f);
        Effects.Clash(u.GlobalPosition + new Vector3(0f, 0.03f, 0f), 0.9f, sparks: false);
        // Topple backwards, then settle a little into the ground.
        var t = u.CreateTween();
        t.TweenProperty(u, "rotation:x", Mathf.DegToRad(-82f), 0.45).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        t.TweenProperty(u, "position:y", -0.025f, 0.2);

        if (!_all.Any(o => o.Team == Team.Player && !o.Down)) Finish(Team.Hostile);
        else if (!_all.Any(o => o.Team == Team.Hostile && !o.Down)) Finish(Team.Player);
    }

    private void Finish(Team winner)
    {
        Winner = winner;
        foreach (var c in _all.Where(c => !c.Down))
        {
            c.Unit.SetWalking(false);
            c.Unit.SetReady(false);
            c.Action = "victorious";
            FxStyle.Pop(this, c.Unit.Position + new Vector3(0f, 0.05f, 0f), new Color(1f, 0.85f, 0.4f), 0.8f);
        }
        SetState(EncounterState.Over);
    }

    private static void Flinch(Unit u)
    {
        if (!IsInstanceValid(u)) return;
        var t = u.CreateTween();
        t.TweenProperty(u, "rotation:x", Mathf.DegToRad(-10f), 0.08);
        t.TweenProperty(u, "rotation:x", 0f, 0.18);
    }

    private void FloatText(Vector3 at, string text, Color color)
    {
        var l = new Label3D
        {
            Name = "FloatText",
            Text = text,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            FontSize = 34,
            OutlineSize = 11,
            OutlineModulate = new Color(0.04f, 0.03f, 0.03f, 0.96f),
            PixelSize = 0.0024f,
            Modulate = color,
            Position = at,
            Scale = Vector3.One * 0.65f,
        };
        l.SetMeta("fx", true);
        AddChild(l);
        var pop = l.CreateTween();
        pop.TweenProperty(l, "scale", Vector3.One * 1.12f, 0.10);
        pop.TweenProperty(l, "scale", Vector3.One, 0.12);

        var t = l.CreateTween().SetParallel();
        t.TweenProperty(l, "position:y", at.Y + 0.24f, 0.8);
        t.TweenProperty(l, "modulate:a", 0f, 0.8).SetDelay(0.3);
        t.Chain().TweenCallback(Callable.From(l.QueueFree));
    }

    /// <summary>One-line status for the panel.</summary>
    public string StatusText => State switch
    {
        EncounterState.Mustering => "Mustering",
        EncounterState.Advancing => "Advancing",
        EncounterState.Fighting => $"Fighting — {Exchanges} exchange{(Exchanges == 1 ? "" : "s")}",
        _ => $"{Winner} side wins after {Exchanges} exchanges",
    };
}
