using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Drives the small looping building animations tagged by Parts.Spin / Parts.Wave
/// (water wheel, saw blade, flag flutter, crane winch, torches, weathervane).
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
        public bool StopDamaged;
        public Node3D Rope, Load;
        public Transform3D RopeRest, LoadRest;
    }

    private readonly List<Entry> _entries = new();
    private float _time;

    public bool Paused { get; set; }

    public void Register(Node3D building) => Scan(building, building);

    private void Scan(Node node, Node3D building)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is not Node3D n) continue;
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
        if (Paused) return;
        float dt = (float)delta;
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

                case "flicker": // torch flames
                {
                    float k = 1f + e.Amp * Mathf.Sin(s * 2.3f) * Mathf.Sin(s * 0.7f + 1.3f);
                    float lean = Mathf.DegToRad(8f * (wind - 0.7f));
                    e.Node.Transform = (e.Rest * new Transform3D(new Basis(Vector3.Back, lean), Vector3.Zero))
                        .ScaledLocal(new Vector3(1f / Mathf.Sqrt(k), k, 1f / Mathf.Sqrt(k)));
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
