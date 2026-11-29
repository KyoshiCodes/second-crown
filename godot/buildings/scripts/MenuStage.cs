using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// The 3D scene behind the main menu and inside the gallery. It lives in its own SubViewport world, so it never mixes
/// with the board. Two modes:
///   Diorama  a small golden-hour hold (Keep, cottage, chapel, farm, grove, a few units) under a slow orbiting camera.
///   Model    one building or unit on a round plinth, framed to fit, turning slowly; drag to spin, wheel to zoom.
/// Everything is built from the same factories that write the .glb exports, so what the gallery shows is what F8 / F9
/// export (minus weather props and effects, which the exporter strips).
/// </summary>
public partial class MenuStage : Node3D
{
    private Camera3D _camera;
    private Node3D _content;
    private Ambient _ambient;
    private Godot.Environment _env;
    private DirectionalLight3D _sun;
    private float _yaw = 30f;
    private float _pitch = -22f;
    private float _distance = 15f;
    private Vector3 _focus;
    private bool _orbit = true;
    private float _spin = 6f; // degrees per second
    private float _zoom = 1f;
    private Unit _unit;
    private string _pose = "idle";
    private string _currentKind;
    private bool _currentIsUnit;
    private float _attackTimer;

    public bool IsModel { get; private set; }

    public override void _Ready()
    {
        Palette.Init();

        _sun = new DirectionalLight3D
        {
            Name = "Sun",
            RotationDegrees = new Vector3(-32f, -50f, 0f),
            LightColor = new Color(1f, 0.86f, 0.66f),
            LightEnergy = 1.25f,
            ShadowEnabled = true,
            DirectionalShadowMaxDistance = 40f,
        };
        AddChild(_sun);
        AddChild(new DirectionalLight3D
        {
            Name = "Fill",
            RotationDegrees = new Vector3(-20f, 130f, 0f),
            LightColor = new Color(0.55f, 0.66f, 0.95f),
            LightEnergy = 0.35f,
        });

        var sky = new ProceduralSkyMaterial
        {
            SkyTopColor = new Color(0.16f, 0.22f, 0.42f),
            SkyHorizonColor = new Color(0.93f, 0.62f, 0.38f),
            GroundHorizonColor = new Color(0.45f, 0.33f, 0.25f),
            GroundBottomColor = new Color(0.12f, 0.09f, 0.08f),
            SunAngleMax = 20f,
            SkyCurve = 0.05f,
        };
        _env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = sky },
            AmbientLightSource = Godot.Environment.AmbientSource.Sky,
            AmbientLightEnergy = 0.7f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            FogEnabled = true,
            FogLightColor = new Color(0.86f, 0.62f, 0.45f),
            FogDensity = 0.012f,
            GlowEnabled = true,
            GlowIntensity = 0.5f,
        };
        AddChild(new WorldEnvironment { Name = "WorldEnvironment", Environment = _env });

        _camera = new Camera3D { Name = "Camera", Fov = 30f, Near = 0.05f, Far = 200f, Current = true };
        AddChild(_camera);

        var effects = new Node3D { Name = "Effects" };
        AddChild(effects);
        Effects.Root = effects; // gallery attack poses fire projectiles / sparks here

        ShowDiorama();
    }

    // ---------------------------------------------------------------- modes

    private void Reset(bool preserveCamera = false)
    {
        _content?.QueueFree();
        _ambient?.QueueFree();
        _content = new Node3D { Name = "Content" };
        AddChild(_content);
        _ambient = new Ambient { Name = "Ambient" };
        AddChild(_ambient);
        _unit = null;
        if (!preserveCamera)
        {
            _zoom = 1f;
            _holdSpin = 0f;
        }
    }

    /// <summary>A 3x3 golden-hour vignette of the hold for the title screen.</summary>
    public void ShowDiorama()
    {
        _currentKind = null;
        Reset();
        IsModel = false;
        _orbit = true;
        _spin = 4f;
        _pitch = -24f;
        _distance = 17f;
        _focus = new Vector3(0f, 0.6f, 0f);
        _camera.HOffset = -2.6f; // the hold sits right of the title column
        _camera.VOffset = 0f;
        _env.FogDensity = 0.012f;
        _env.BackgroundMode = Godot.Environment.BGMode.Sky;
        DayCycle.Time = 2f;
        DayCycle.Darkness = 0.4f; // lanterns and windows glow a little at golden hour
        Palette.Get("window").EmissionEnergyMultiplier = 1.25f;
        Palette.Get("flame").EmissionEnergyMultiplier = 2.1f;

        const float t = 2f;
        var layout = new[,]
        {
            { "Chapel", "Cottage", "Watchtower" },
            { "Grove", "Keep", "Market" },
            { "Farm", "Meadow", "Grove" },
        };
        _content.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(3 * t + 0.2f, 0.3f, 3 * t + 0.2f), Material = Palette.Get("board") },
            Position = new Vector3(0f, -0.25f, 0f),
        });
        for (int r = 0; r < 3; r++)
        for (int c = 0; c < 3; c++)
        {
            var at = new Vector3((c - 1) * t, 0f, (r - 1) * t);
            _content.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(t - 0.1f, 0.2f, t - 0.1f), Material = Palette.Get((r + c) % 2 == 0 ? "grass" : "grass_alt") },
                Position = at + new Vector3(0f, -0.1f, 0f),
            });
            var piece = BuildingFactory.Create(layout[r, c]);
            if (piece == null) continue;
            piece.Position = at;
            _content.AddChild(piece);
            _ambient.Register(piece);
        }

        Unit Place(string kind, Vector3 at, float yaw)
        {
            var u = UnitFactory.Create(kind);
            u.Position = at;
            u.RotationDegrees = new Vector3(0f, yaw, 0f);
            _content.AddChild(u);
            return u;
        }
        Place("Spearman", new Vector3(-0.31f, 0f, 0.86f), 0f);
        Place("Spearman", new Vector3(0.31f, 0f, 0.86f), 0f);
        Place("Banner", new Vector3(0.62f, 0f, 0.92f), 0f);
        Place("Archer", new Vector3(-0.42f, 0f, 2.45f), 35f);
        var knight = Place("Knight", new Vector3(-1.2f, 0f, 1.05f), 90f);
        _content.AddChild(new Patrol { Unit = knight, A = new Vector3(-1.2f, 0f, 1.05f), B = new Vector3(1.6f, 0f, 1.05f), Pause = 2.4f });
        var militia = Place("Militia", new Vector3(1.05f, 0f, -0.4f), 0f);
        _content.AddChild(new Patrol { Unit = militia, A = new Vector3(1.05f, 0f, -0.4f), B = new Vector3(1.05f, 0f, 1.6f), Pause = 1.8f });
    }

    /// <summary>One building (or unit) on a plinth, framed to fit, in the given wear stage.</summary>
    public void ShowModel(string kind, bool isUnit, WearStage stage)
    {
        bool sameModel = kind == _currentKind && isUnit == _currentIsUnit;
        _currentKind = kind;
        _currentIsUnit = isUnit;
        Reset(preserveCamera: sameModel);
        IsModel = true;
        _orbit = true;
        _spin = 14f;
        if (!sameModel) _pitch = isUnit ? -14f : -24f;
        _env.FogDensity = 0.0f;
        DayCycle.Time = 1f;
        DayCycle.Darkness = 0.15f;
        Palette.Get("window").EmissionEnergyMultiplier = 0.25f;
        Palette.Get("flame").EmissionEnergyMultiplier = 1.6f;

        float plinthR = isUnit ? (kind == "Catapult" || UnitFactory.Mounted(kind) ? 0.62f : 0.42f) : 1.35f;
        _content.AddChild(new MeshInstance3D
        {
            Name = "Plinth",
            Mesh = new CylinderMesh { TopRadius = plinthR, BottomRadius = plinthR * 1.06f, Height = 0.12f, RadialSegments = 40, Material = Palette.Get("board") },
            Position = new Vector3(0f, -0.06f, 0f),
        });
        _content.AddChild(new MeshInstance3D
        {
            Name = "PlinthTop",
            Mesh = new CylinderMesh { TopRadius = plinthR * 0.94f, BottomRadius = plinthR * 0.94f, Height = 0.02f, RadialSegments = 40, Material = Palette.Get("grass") },
            Position = new Vector3(0f, 0.0f, 0f),
        });
        _content.AddChild(new MeshInstance3D
        {
            Name = "PlinthRim",
            Mesh = new TorusMesh { InnerRadius = plinthR * 0.98f, OuterRadius = plinthR * 1.02f, Rings = 40, RingSegments = 6, Material = Palette.Get("keep_gold") },
            Scale = new Vector3(1f, 0.35f, 1f),
            Position = new Vector3(0f, 0.004f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        Node3D model;
        if (isUnit)
        {
            _unit = UnitFactory.Create(kind);
            model = _unit;
        }
        else
        {
            model = BuildingFactory.Create(kind);
        }
        if (model == null) return;
        _content.AddChild(model);
        Wear.Apply(model, stage);
        if (!isUnit) _ambient.Register(model);
        if (_unit != null) SetPose(_pose);

        // Frame the model: look at the middle of its bounds from far enough that the whole thing fits.
        var box = Bounds(model);
        float radius = Mathf.Max(box.Size.Length() * 0.5f, isUnit ? 0.32f : 0.9f);
        _focus = box.GetCenter();
        _distance = radius / Mathf.Sin(Mathf.DegToRad(_camera.Fov * 0.5f)) * 1.3f;
        _camera.HOffset = 0f;
        _camera.VOffset = -radius * 0.22f; // lift the model clear of the name plate
    }

    /// <summary>Unit pose for the gallery: idle, walk, ready or attack (attack repeats every 1.8 s).</summary>
    public void SetPose(string pose)
    {
        _pose = pose;
        if (_unit == null) return;
        _unit.SetReady(pose == "ready");
        _unit.SetWalking(pose == "walk");
        _attackTimer = 0.2f;
    }

    // ---------------------------------------------------------------- camera

    /// <summary>Gallery drag: spin the model by hand (auto-turn pauses for a moment).</summary>
    public void Drag(Vector2 relative)
    {
        _yaw -= relative.X * 0.4f;
        _pitch = Mathf.Clamp(_pitch - relative.Y * 0.25f, -60f, -4f);
        _holdSpin = 2.5f;
    }

    public void Zoom(float factor) => _zoom = Mathf.Clamp(_zoom * factor, 0.45f, 2.2f);

    /// <summary>Restore default gallery orbit and zoom.</summary>
    public void ResetView()
    {
        _zoom = 1f;
        _holdSpin = 0f;
        _yaw = 30f;
        _pitch = IsModel ? (_unit != null ? -14f : -24f) : -24f;
    }

    private float _holdSpin;

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        if (_holdSpin > 0f) _holdSpin -= dt;
        else if (_orbit) _yaw += _spin * dt;

        if (_unit != null && _pose == "attack")
        {
            _attackTimer -= dt;
            if (_attackTimer <= 0f)
            {
                _attackTimer = 1.8f;
                _unit.Attack();
            }
        }

        var rot = Basis.FromEuler(new Vector3(Mathf.DegToRad(_pitch), Mathf.DegToRad(_yaw), 0f));
        var pos = _focus + rot * new Vector3(0f, 0f, _distance * _zoom);
        _camera.Transform = new Transform3D(rot, pos);
    }

    /// <summary>Bounds of the visible, non-fx meshes under a node, in that node's parent space.</summary>
    public static Aabb Bounds(Node3D root)
    {
        Aabb? box = null;
        void Visit(Node n, Transform3D xf)
        {
            foreach (var c in n.GetChildren())
            {
                if (c is not Node3D n3 || n3.HasMeta("fx") || !n3.Visible) continue;
                var cx = xf * n3.Transform;
                if (c is MeshInstance3D mi && mi.Mesh != null)
                {
                    var b = cx * mi.Mesh.GetAabb();
                    box = box?.Merge(b) ?? b;
                }
                Visit(c, cx);
            }
        }
        Visit(root, root.Transform);
        return box ?? new Aabb(new Vector3(-0.5f, 0f, -0.5f), Vector3.One);
    }

    /// <summary>Kinds the gallery lists (every exported building and unit).</summary>
    public static IReadOnlyList<string> Buildings => BuildingFactory.Kinds;
    public static IReadOnlyList<string> Units => UnitFactory.Kinds;
}
