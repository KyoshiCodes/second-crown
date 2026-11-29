using System;
using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Shows one unit marching between tiles along a dotted, glowing path.
///   Marching  - dots ahead of the unit pulse forward; dots behind it are used up
///   Arriving  - last stretch: the unit slows, the destination ring pulses fast
///   Posted    - unit stops and idles, a stake with a green pennant is planted, path fades
/// After a short hold it marches on to the next route (or press M to go now).
/// </summary>
public partial class MarchPath : Node3D
{
    public enum State { Waiting, Marching, Arriving, Posted }

    public readonly record struct Route(string Name, Vector3[] Waypoints);

    public Unit Unit { get; set; }
    public List<Route> Routes { get; } = new();
    public bool AutoCycle { get; set; } = true;
    public float PostedHold { get; set; } = 4f;

    public State Current { get; private set; } = State.Waiting;
    public string Destination => _route >= 0 ? Routes[_route].Name : "";
    public event Action Changed;

    private const float DotSpacing = 0.13f;
    private const float ArriveDistance = 0.6f;

    private readonly Curve3D _curve = new() { BakeInterval = 0.04f };
    private readonly List<(MeshInstance3D Dot, float At)> _dots = new();
    private Node3D _dotRoot, _marker, _stake;
    private MeshInstance3D _ring;
    private Label3D _label;
    private int _route = -1;
    private float _travelled, _length, _timer = 1.2f, _time, _fade;

    public override void _Ready()
    {
        _dotRoot = new Node3D { Name = "Dots" };
        AddChild(_dotRoot);

        _marker = new Node3D { Name = "Destination", Visible = false };
        AddChild(_marker);
        _ring = Parts.Ring(_marker, "Ring", 0.15f, 0.19f, new Vector3(0f, 0.015f, 0f), "march", 16);
        _ring.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

        _stake = Parts.Group(_marker, "Stake");
        Parts.Cyl(_stake, "Pole", 0.008f, 0.008f, 0.34f, new Vector3(0.2f, 0.17f, 0f), "shaft", 5);
        Parts.Box(_stake, "Pennant", new Vector3(0.09f, 0.055f, 0.006f), new Vector3(0.25f, 0.31f, 0f), "march_posted");

        _label = new Label3D
        {
            Name = "StateLabel",
            Position = new Vector3(0f, 0.62f, 0f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            FontSize = 40,
            OutlineSize = 10,
            PixelSize = 0.004f,
            Modulate = new Color(1f, 0.9f, 0.6f),
            OutlineModulate = new Color(0.1f, 0.08f, 0.05f),
        };
        _marker.AddChild(_label);
    }

    /// <summary>Start the next route right away (from wherever the unit stands).</summary>
    public void MarchNext()
    {
        if (Unit == null || Routes.Count == 0) return;
        _route = (_route + 1) % Routes.Count;
        var pts = new List<Vector3> { Flat(Unit.Position) };
        foreach (var w in Routes[_route].Waypoints) pts.Add(Flat(w));
        BuildCurve(pts);
        BuildDots();

        _travelled = 0f;
        _marker.Position = pts[^1];
        _marker.Visible = true;
        _stake.Visible = false;
        _dotRoot.Visible = true;
        _fade = 1f;
        SetState(State.Marching);
        Unit.SetWalking(true);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        if (Unit == null) return;

        switch (Current)
        {
            case State.Waiting:
                _timer -= dt;
                if (_timer <= 0f) MarchNext();
                break;

            case State.Marching:
            case State.Arriving:
            {
                float remaining = _length - _travelled;
                float slow = Current == State.Arriving ? Mathf.Lerp(0.45f, 1f, remaining / ArriveDistance) : 1f;
                _travelled = Mathf.Min(_length, _travelled + Unit.MoveSpeed * slow * dt);
                var pos = _curve.SampleBaked(_travelled, true);
                var ahead = _curve.SampleBaked(Mathf.Min(_length, _travelled + 0.08f), true);
                Unit.Position = pos;
                Unit.FaceTowards(ahead - pos, dt);

                remaining = _length - _travelled;
                if (remaining <= 0.001f) Post();
                else if (remaining < ArriveDistance && Current == State.Marching) SetState(State.Arriving);
                break;
            }

            case State.Posted:
                _fade = Mathf.Max(0f, _fade - dt * 1.6f);
                if (_fade <= 0f) _dotRoot.Visible = false;
                _timer -= dt;
                if (AutoCycle && _timer <= 0f) MarchNext();
                break;
        }

        AnimateMarkers();
    }

    private void Post()
    {
        Unit.SetWalking(false);
        _stake.Visible = true;
        _timer = PostedHold;
        SetState(State.Posted);
    }

    private void SetState(State s)
    {
        Current = s;
        string where = Destination;
        _label.Text = s switch
        {
            State.Marching => $"Marching to {where}",
            State.Arriving => "Arriving…",
            State.Posted => $"Posted · {where}",
            _ => "",
        };
        _label.Modulate = s == State.Posted ? new Color(0.7f, 1f, 0.65f) : new Color(1f, 0.9f, 0.6f);
        if (_ring.Mesh is PrimitiveMesh pm) pm.Material = Palette.Get(s == State.Posted ? "march_posted" : "march");
        Changed?.Invoke();
    }

    private void AnimateMarkers()
    {
        // Dots: consumed behind the unit, a travelling pulse ahead of it, fade-out once posted.
        foreach (var (dot, at) in _dots)
        {
            if (Current is State.Marching or State.Arriving && at < _travelled - 0.04f)
            {
                dot.Visible = false;
                continue;
            }
            dot.Visible = true;
            float pulse = Mathf.Max(0f, Mathf.Sin(at * 7f - _time * 6f));
            float k = Current == State.Posted ? _fade : 0.7f + 0.55f * pulse * pulse;
            dot.Scale = new Vector3(Mathf.Max(k, 0.02f), 1f, Mathf.Max(k, 0.02f));
        }

        // Ring: slow pulse while marching, fast while arriving, steady once posted.
        float ringK = Current switch
        {
            State.Marching => 1f + 0.08f * Mathf.Sin(_time * 3f),
            State.Arriving => 1.1f + 0.22f * Mathf.Sin(_time * 11f),
            _ => 1f,
        };
        _ring.Scale = new Vector3(ringK, 1f, ringK);
    }

    private void BuildCurve(List<Vector3> pts)
    {
        _curve.ClearPoints();
        for (int i = 0; i < pts.Count; i++)
        {
            // Catmull-Rom style handles for a smooth bend through each waypoint.
            var prev = pts[Math.Max(0, i - 1)];
            var next = pts[Math.Min(pts.Count - 1, i + 1)];
            var t = (next - prev) * 0.22f;
            bool end = i == 0 || i == pts.Count - 1;
            _curve.AddPoint(pts[i], end ? Vector3.Zero : -t, end ? Vector3.Zero : t);
        }
        _length = _curve.GetBakedLength();
    }

    private void BuildDots()
    {
        foreach (var (dot, _) in _dots) dot.QueueFree();
        _dots.Clear();
        int i = 0;
        for (float d = 0.14f; d < _length - 0.16f; d += DotSpacing)
        {
            var p = _curve.SampleBaked(d, true);
            var dot = Parts.Cyl(_dotRoot, $"Dot{i++}", 0.028f, 0.028f, 0.008f, p + new Vector3(0f, 0.026f, 0f), "march", 6);
            dot.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            _dots.Add((dot, d));
        }
    }

    private static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);
}
