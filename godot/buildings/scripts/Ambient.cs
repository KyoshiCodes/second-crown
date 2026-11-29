using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Drives the small looping building animations tagged by Parts.Spin / Parts.Wave
/// (water wheel, saw blade, flag flutter, crane winch, torches, weathervane, well ripples, swaying cloth).
/// Also drives "night lights" (OmniLight3D tagged by Parts.NightLight): torches and lanterns that are
/// faint by day and full at night, with a flicker. Lights keep following the time of day while paused.
/// Each animated node's rest transform is stored as meta "rest" so the glTF exporter
/// can put it back before writing (exports are always in rest pose).
/// Spins tagged stop_damaged halt while their building is in the Damaged wear stage.
/// Living board: a "bell" swings only during a peal (every <see cref="PealPeriod"/> s, or when rung), "chime" rings
/// spread from the belfry while it peals, and CpuParticles3D tagged "activity" (sawdust) run while their building
/// is intact. <see cref="Boost"/> makes one building busy for a few seconds (faster machines, wider swings, a peal).
/// Everything runs off accumulated time with no randomness, so it plays the same way every run.
/// </summary>
public partial class Ambient : Node
{
    private sealed class Entry
    {
        public Node3D Node, Building;
        public string Kind;
        public Transform3D Rest;
        public Vector3 Axis;
        public float Speed, Amp, Phase, Angle, Clock;
        public bool StopDamaged, RainDamp;
        public Node3D Rope, Load;
        public Transform3D RopeRest, LoadRest;
        public StandardMaterial3D ChimeMat;
    }

    private sealed record LightEntry(OmniLight3D Light, float Energy, float Phase);

    private readonly List<Entry> _entries = new();
    private readonly List<LightEntry> _lights = new();
    private readonly List<(CpuParticles3D Fx, Node3D Building)> _activity = new();
    private readonly HashSet<Node3D> _moving = new();
    private readonly HashSet<Node3D> _lit = new();
    private readonly Dictionary<Node3D, float> _bells = new();     // building -> peal schedule phase
    private readonly Dictionary<Node3D, float> _boost = new();     // seconds of bustle left
    private readonly Dictionary<Node3D, float> _boostEnv = new();  // 0..1, eases in and out
    private float _time;

    /// <summary>Seconds between scheduled bell peals, and how long one lasts.</summary>
    public const float PealPeriod = 18f, PealLength = 4.5f;

    public bool Paused { get; set; }

    /// <summary>Makes a building busy for <paramref name="seconds"/>: machines run faster, swings widen, bells peal.</summary>
    public void Boost(Node3D building, float seconds)
    {
        if (building == null || Wear.Get(building) == WearStage.Damaged) return;
        _boost[building] = Mathf.Max(_boost.GetValueOrDefault(building), seconds);
    }

    /// <summary>Seconds of bustle left on a building (0 when idle).</summary>
    public float BoostLeft(Node3D building) => _boost.GetValueOrDefault(building);

    /// <summary>Whether a building has moving parts registered here (wheels, saws, bells, flags, sawdust...).</summary>
    public bool HasMotion(Node3D building) => _moving.Contains(building);

    /// <summary>Whether a building has time-of-day lights (torches, lanterns).</summary>
    public bool HasLights(Node3D building) => _lit.Contains(building);

    /// <summary>Bell state for the selection panel: ringing now, or seconds until the next scheduled peal.</summary>
    public bool BellRinging(Node3D building, out float nextIn)
    {
        nextIn = 0f;
        if (!_bells.TryGetValue(building, out float phase)) return false;
        nextIn = PealPeriod - Mathf.PosMod(_time + phase, PealPeriod);
        if (Paused || Wear.Get(building) == WearStage.Damaged) return false;
        return PealEnvelope(building, phase) > 0.05f;
    }

    private static float MachinePace(Node3D building)
    {
        float wearK = Wear.Get(building) == WearStage.Worn ? 0.78f : 1f;
        float weatherK = WeatherFx.Current switch { Weather.Snow => 0.68f, Weather.Rain => 0.88f, _ => 1f };
        return wearK * weatherK;
    }

    private float BoostK(Node3D building) => _boostEnv.GetValueOrDefault(building);

    private float PealEnvelope(Node3D building, float phase)
    {
        float t = Mathf.PosMod(_time + phase, PealPeriod);
        float scheduled = t < PealLength ? Mathf.Sin(Mathf.Pi * t / PealLength) : 0f;
        return Mathf.Max(scheduled, BoostK(building));
    }

    private void TickBoosts(float dt)
    {
        if (_boost.Count == 0 && _boostEnv.Count == 0) return;
        var keys = new List<Node3D>(_boost.Keys);
        foreach (var b in _boostEnv.Keys) if (!_boost.ContainsKey(b)) keys.Add(b);
        foreach (var b in keys)
        {
            bool on = false;
            if (_boost.TryGetValue(b, out float left))
            {
                left -= dt;
                if (left <= 0f || Wear.Get(b) == WearStage.Damaged) _boost.Remove(b);
                else { _boost[b] = left; on = true; }
            }
            float v = Mathf.MoveToward(_boostEnv.GetValueOrDefault(b), on ? 1f : 0f, dt * 2.5f);
            if (v <= 0f && !on) _boostEnv.Remove(b); else _boostEnv[b] = v;
        }
    }

    public void Register(Node3D building) => Scan(building, building);

    /// <summary>Forgets a building before it is freed (build mode's undo removes placed buildings).</summary>
    public void Unregister(Node3D building)
    {
        _entries.RemoveAll(e => e.Building == building);
        _lights.RemoveAll(l => !IsInstanceValid(l.Light) || building.IsAncestorOf(l.Light));
        _activity.RemoveAll(a => a.Building == building);
        _moving.Remove(building);
        _lit.Remove(building);
        _bells.Remove(building);
        _boost.Remove(building);
        _boostEnv.Remove(building);
    }

    private void Scan(Node node, Node3D building)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is not Node3D n) continue;
            if (n is OmniLight3D light && light.HasMeta("night_light"))
            {
                _lights.Add(new LightEntry(light, light.GetMeta("night_light").AsSingle(), _lights.Count * 1.7f));
                _lit.Add(building);
            }
            if (n is CpuParticles3D fx && fx.HasMeta("activity"))
            {
                _activity.Add((fx, building));
                _moving.Add(building);
            }
            if (n.HasMeta("anim"))
            {
                var e = new Entry
                {
                    Node = n,
                    Building = building,
                    Kind = n.GetMeta("anim").AsString(),
                    Rest = n.Transform,
                    Axis = n.HasMeta("axis") ? n.GetMeta("axis").AsVector3().Normalized() : Vector3.Up,
                    Speed = n.HasMeta("speed") ? n.GetMeta("speed").AsSingle() : 1f,
                    Amp = n.HasMeta("amp") ? n.GetMeta("amp").AsSingle() : 0f,
                    Phase = n.HasMeta("phase") ? n.GetMeta("phase").AsSingle() : 0f,
                    StopDamaged = n.HasMeta("stop_damaged") && n.GetMeta("stop_damaged").AsBool(),
                    RainDamp = n.HasMeta("rain_damp") && n.GetMeta("rain_damp").AsBool(),
                };
                n.SetMeta("rest", e.Rest);
                _moving.Add(building);
                if (e.Kind == "bell") _bells[building] = e.Phase;
                if (e.Kind == "chime")
                    e.ChimeMat = n.GetNodeOrNull<MeshInstance3D>("Ring")?.MaterialOverride as StandardMaterial3D;
                if (e.Kind == "winch")
                {
                    e.Rope = n.GetNodeOrNull<Node3D>("Rope");
                    e.Load = n.GetNodeOrNull<Node3D>("Load");
                    if (e.Rope != null) { e.RopeRest = e.Rope.Transform; e.Rope.SetMeta("rest", e.RopeRest); }
                    if (e.Load != null) { e.LoadRest = e.Load.Transform; e.Load.SetMeta("rest", e.LoadRest); }
                }
                _entries.Add(e);
            }
            Scan(n, building);
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        float night = DayCycle.NightLight();
        foreach (var l in _lights)
        {
            float flicker = Paused ? 1f : 0.86f + 0.14f * Mathf.Sin(_time * 13f + l.Phase) * Mathf.Sin(_time * 5.1f + l.Phase * 2f);
            l.Light.LightEnergy = l.Energy * night * flicker;
        }

        foreach (var (fx, b) in _activity)
        {
            bool run = !Paused && Wear.Get(b) != WearStage.Damaged;
            if (fx.Emitting != run) fx.Emitting = run;
            float wearK = Wear.Get(b) == WearStage.Worn ? 0.78f : 1f;
            float weatherK = WeatherFx.Current switch { Weather.Snow => 0.55f, Weather.Rain => 0.65f, _ => 1f };
            fx.SpeedScale = (1f + 1.2f * BoostK(b)) * wearK * weatherK;
            if (fx.Mesh is BoxMesh bm && bm.Material is StandardMaterial3D sm)
                sm.AlbedoColor = new Color(0.86f, 0.73f, 0.48f, 0.92f).Lerp(new Color(0.48f, 0.44f, 0.42f, 0.82f), DayCycle.Darkness);
        }

        if (Paused) return;
        _time += dt;
        TickBoosts(dt);
        float wind = WeatherFx.Wind;

        foreach (var e in _entries)
        {
            bool stopped = e.StopDamaged && Wear.Get(e.Building) == WearStage.Damaged;
            float busy = BoostK(e.Building); // 0 idle .. 1 bustling
            float pace = (1f + 1.4f * busy) * (e.StopDamaged ? MachinePace(e.Building) : 1f);
            float reach = 1f + 0.5f * busy;
            if (!stopped) e.Clock += dt * e.Speed * pace;
            float s = e.Phase + e.Clock;
            switch (e.Kind)
            {
                case "spin":
                    if (!stopped) e.Angle = Mathf.Wrap(e.Angle + e.Speed * pace * dt, 0f, Mathf.Tau);
                    e.Node.Transform = e.Rest * new Transform3D(new Basis(e.Axis, e.Angle), Vector3.Zero);
                    break;

                case "flutter": // chained flag segments: each yaws relative to the previous one
                {
                    float gust = 0.85f + 0.25f * Mathf.Sin(_time * 1.7f + e.Phase * 0.4f);
                    float a = Mathf.DegToRad(e.Amp) * Mathf.Min(wind, 1.6f) * gust * Mathf.Sin(e.Phase + _time * e.Speed * wind);
                    e.Node.Transform = e.Rest * new Transform3D(new Basis(Vector3.Up, a) * new Basis(Vector3.Back, a * 0.15f), Vector3.Zero);
                    break;
                }

                case "vane": // weathervane hunting around the wind
                {
                    float a = Mathf.DegToRad(e.Amp) * (Mathf.Sin(s) + 0.35f * Mathf.Sin(s * 3.7f)) * wind;
                    e.Node.Transform = e.Rest * new Transform3D(new Basis(Vector3.Up, a), Vector3.Zero);
                    break;
                }

                case "slide": // log on the saw bench
                    if (stopped) break;
                    e.Node.Transform = e.Rest.Translated(e.Axis * e.Amp * reach * Mathf.Sin(s));
                    break;

                case "flicker": // torch and campfire flames
                {
                    float damp = e.RainDamp
                        ? WeatherFx.Current switch { Weather.Rain => 0.38f, Weather.Snow => 0.72f, _ => 1f }
                        : 1f;
                    float k = 1f + e.Amp * Mathf.Sin(s * 2.3f) * Mathf.Sin(s * 0.7f + 1.3f);
                    float lean = Mathf.DegToRad(8f * (wind - 0.7f));
                    float xz = Mathf.Sqrt(damp) / Mathf.Sqrt(k);
                    e.Node.Transform = (e.Rest * new Transform3D(new Basis(Vector3.Back, lean), Vector3.Zero))
                        .ScaledLocal(new Vector3(xz, k * damp, xz));
                    break;
                }

                case "sway": // hanging things (bucket, awning flaps): swing about an axis, harder in wind
                {
                    float a = Mathf.DegToRad(e.Amp) * reach * Mathf.Min(wind, 1.6f) * Mathf.Sin(s);
                    e.Node.Transform = e.Rest * new Transform3D(new Basis(e.Axis, a), Vector3.Zero);
                    break;
                }

                case "bell": // hangs still between peals; swings out and back during one (or when rung)
                {
                    float env = stopped ? 0f : PealEnvelope(e.Building, e.Phase);
                    float a = Mathf.DegToRad(e.Amp) * env * Mathf.Sin(s);
                    e.Node.Transform = e.Rest * new Transform3D(new Basis(e.Axis, a), Vector3.Zero);
                    break;
                }

                case "chime": // soft rings spreading from the belfry while the bell peals (amp = ring offset 0..1)
                {
                    float env = stopped ? 0f : PealEnvelope(e.Building, e.Phase);
                    e.Angle = Mathf.PosMod(e.Angle + dt * e.Speed, 1f);
                    float f = Mathf.PosMod(e.Angle + e.Amp, 1f);
                    float r = Mathf.Lerp(0.35f, 2.3f, f);
                    float thick = Mathf.Max(0.06f, (1f - f) * env);
                    float alpha = Mathf.Clamp((1f - f) * env * Mathf.Lerp(0.75f, 0.95f, DayCycle.Darkness), 0f, 1f);
                    e.Node.Visible = alpha > 0.03f && f < 0.94f;
                    e.Node.Transform = e.Rest.ScaledLocal(new Vector3(r, thick, r));
                    if (e.ChimeMat != null)
                    {
                        var col = WeatherFx.Current == Weather.Snow && DayCycle.Darkness < 0.5f
                            ? new Color(1f, 0.72f, 0.22f)
                            : new Color(1f, 0.86f, 0.42f).Lerp(new Color(1f, 0.94f, 0.68f), DayCycle.Darkness);
                        e.ChimeMat.AlbedoColor = new Color(col, alpha);
                    }
                    break;
                }

                case "ripple": // expanding water ring that restarts; faster in rain, frozen (hidden) in snow
                {
                    var w = WeatherFx.Current;
                    e.Angle = Mathf.PosMod(e.Angle + dt * e.Speed * (w == Weather.Rain ? 1.9f : 1f), 1f);
                    float f = Mathf.PosMod(e.Angle + e.Phase, 1f);
                    float r = Mathf.Lerp(0.18f, 1f, f);
                    float thick = f < 0.78f ? 1f : Mathf.Lerp(1f, 0.08f, (f - 0.78f) / 0.22f);
                    e.Node.Visible = w != Weather.Snow && f < 0.97f;
                    e.Node.Transform = e.Rest.ScaledLocal(new Vector3(r, thick, r));
                    break;
                }

                case "winch": // crane: rope pays out and hauls in, load follows
                {
                    if (stopped) break;
                    float extra = e.Amp * reach * Mathf.Sin(s); // rope length offset
                    if (e.Rope != null)
                    {
                        float baseLen = e.RopeRest.Basis.Scale.Y;
                        e.Rope.Transform = new Transform3D(Basis.Identity.Scaled(new Vector3(1f, baseLen + extra, 1f)), e.RopeRest.Origin);
                    }
                    if (e.Load != null)
                        e.Load.Transform = e.LoadRest.Translated(new Vector3(0f, -extra, 0f));
                    break;
                }
            }
        }
    }
}
