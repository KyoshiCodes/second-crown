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
/// </summary>
public partial class Ambient : Node
{
    private sealed class Entry
    {
        public Node3D Node, Building;
        public string Kind;
        public Transform3D Rest;
        public Vector3 Axis;
        public float Speed, Amp, Phase, Angle;
        public bool StopDamaged, RainDamp;
        public Node3D Rope, Load;
        public Transform3D RopeRest, LoadRest;
    }

    private sealed record LightEntry(OmniLight3D Light, float Energy, float Phase);

    private readonly List<Entry> _entries = new();
    private readonly List<LightEntry> _lights = new();
    private float _time;

    public bool Paused { get; set; }

    public void Register(Node3D building) => Scan(building, building);

    private void Scan(Node node, Node3D building)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is not Node3D n) continue;
            if (n is OmniLight3D light && light.HasMeta("night_light"))
                _lights.Add(new LightEntry(light, light.GetMeta("night_light").AsSingle(), _lights.Count * 1.7f));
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

        if (Paused) return;
        _time += dt;
        float wind = WeatherFx.Wind;

        foreach (var e in _entries)
        {
            bool stopped = e.StopDamaged && Wear.Get(e.Building) == WearStage.Damaged;
            float s = e.Phase + _time * e.Speed;
            switch (e.Kind)
            {
                case "spin":
                    if (!stopped) e.Angle = Mathf.Wrap(e.Angle + e.Speed * dt, 0f, Mathf.Tau);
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
                    e.Node.Transform = e.Rest.Translated(e.Axis * e.Amp * Mathf.Sin(s));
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
                    float a = Mathf.DegToRad(e.Amp) * Mathf.Min(wind, 1.6f) * Mathf.Sin(s);
                    e.Node.Transform = e.Rest * new Transform3D(new Basis(e.Axis, a), Vector3.Zero);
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
                    float extra = e.Amp * Mathf.Sin(s); // rope length offset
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
