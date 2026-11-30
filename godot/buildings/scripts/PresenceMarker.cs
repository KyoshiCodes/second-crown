using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// A player's presence on the board: a small pennant in the player's colour with their name above it, planted at the
/// left screen corner of the pointed tile (or beside a pointed unit) so it never sits on the gold selection diamond
/// or the building. One instance shows the local player; later, one per remote player can be added the same way
/// (<see cref="SetPlayer"/> takes plain name / colour, as they would arrive from a server).
///
/// Readability: everything is unshaded, so the colour is the same at noon and at midnight; the cloth has a dark back
/// panel and the name has a dark outline so light colours still read on snow. The name ignores depth (never hidden
/// behind a building) and keeps a fixed on-screen size; it is small and sits low, clear of the HUD cards.
/// It carries the "fx" meta so exports and gallery shots skip it.
/// </summary>
public partial class PresenceMarker : Node3D
{
    private readonly StandardMaterial3D _cloth = Unshaded(Colors.White);
    private readonly StandardMaterial3D _base = Unshaded(new Color(1f, 1f, 1f, 0.55f), alpha: true);
    private Label3D _label;
    private Node3D _flag;
    private float _flash;

    public string PlayerName { get; private set; } = "";
    public Color PlayerColor { get; private set; } = Colors.White;

    public override void _Ready()
    {
        SetMeta("fx", true);
        var dark = Unshaded(new Color(0.10f, 0.08f, 0.07f));

        // Ground dot: a flat disc in the player's colour with a dark rim, so the spot is clear from above.
        AddChild(Mesh(new CylinderMesh { TopRadius = 0.13f, BottomRadius = 0.13f, Height = 0.012f, RadialSegments = 20, Rings = 1, Material = dark },
            new Vector3(0f, 0.008f, 0f)));
        AddChild(Mesh(new CylinderMesh { TopRadius = 0.10f, BottomRadius = 0.10f, Height = 0.014f, RadialSegments = 20, Rings = 1, Material = _base },
            new Vector3(0f, 0.012f, 0f)));

        // Pennant: dark pole, a dark backing panel and the coloured cloth just in front of it (both faces drawn).
        _flag = new Node3D { Name = "Flag" };
        AddChild(_flag);
        _flag.AddChild(Mesh(new CylinderMesh { TopRadius = 0.012f, BottomRadius = 0.016f, Height = 0.46f, RadialSegments = 6, Rings = 1, Material = dark },
            new Vector3(0f, 0.23f, 0f)));
        _flag.AddChild(Mesh(new SphereMesh { Radius = 0.026f, Height = 0.052f, RadialSegments = 8, Rings = 4, Material = _cloth },
            new Vector3(0f, 0.47f, 0f)));
        var backing = Mesh(Pennant(0.215f, 0.155f), new Vector3(0.008f, 0.355f, -0.004f));
        backing.MaterialOverride = dark;
        _flag.AddChild(backing);
        var cloth = Mesh(Pennant(0.19f, 0.12f), new Vector3(0.014f, 0.355f, 0.004f));
        cloth.MaterialOverride = _cloth;
        _flag.AddChild(cloth);

        _label = new Label3D
        {
            Name = "Name",
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FixedSize = true,
            PixelSize = 0.001f,
            FontSize = 24,
            OutlineSize = 10,
            OutlineModulate = new Color(0.06f, 0.05f, 0.04f, 0.92f),
            NoDepthTest = true,
            Shaded = false,
            DoubleSided = true,
            RenderPriority = 2,
            OutlineRenderPriority = 1,
            Position = new Vector3(0f, 0.58f, 0f),
            VerticalAlignment = VerticalAlignment.Bottom,
            Font = UiTheme.Serif,
        };
        AddChild(_label);
        Apply();
    }

    /// <summary>Name and colour shown on the pennant.</summary>
    public void SetPlayer(string name, Color color)
    {
        PlayerName = name;
        PlayerColor = color;
        Apply();
    }

    /// <summary>Puts the marker at a world point. <paramref name="flash"/> pops it up once (a new pointer).</summary>
    public void MoveTo(Vector3 point, bool flash)
    {
        GlobalPosition = point;
        if (flash) _flash = 1f;
    }

    /// <summary>Size against zoom, a little sway, and the drop-in after a move. Call once per frame.</summary>
    public void Tick(float delta, float scale)
    {
        _flash = Mathf.MoveToward(_flash, 0f, delta * 3f);
        Scale = Vector3.One * scale * (1f + 0.35f * _flash * _flash);
        if (_flag != null) _flag.Rotation = new Vector3(0f, 0.18f * Mathf.Sin(Time.GetTicksMsec() * 0.0021f), 0f);
    }

    private void Apply()
    {
        _cloth.AlbedoColor = PlayerColor;
        _base.AlbedoColor = new Color(PlayerColor, 0.75f);
        if (_label == null) return;
        _label.Text = PlayerName;
        _label.Modulate = PlayerColor.Lerp(Colors.White, 0.25f);
    }

    private static StandardMaterial3D Unshaded(Color c, bool alpha = false) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = c,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        Transparency = alpha ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
    };

    private static MeshInstance3D Mesh(Mesh mesh, Vector3 position) => new()
    {
        Mesh = mesh,
        Position = position,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    /// <summary>A swallow-tail pennant in the XY plane, hoist on the pole (x = 0), flying towards +x.</summary>
    private static ArrayMesh Pennant(float length, float height)
    {
        float h = height * 0.5f;
        var st = new SurfaceTool();
        st.Begin(Godot.Mesh.PrimitiveType.Triangles);
        st.SetNormal(Vector3.Back);
        void Tri(Vector2 a, Vector2 b, Vector2 c)
        {
            st.AddVertex(new Vector3(a.X, a.Y, 0f));
            st.AddVertex(new Vector3(b.X, b.Y, 0f));
            st.AddVertex(new Vector3(c.X, c.Y, 0f));
        }
        var top = new Vector2(0f, h);
        var bottom = new Vector2(0f, -h);
        var tipTop = new Vector2(length, h * 0.55f);
        var tipBottom = new Vector2(length, -h * 0.55f);
        var notch = new Vector2(length * 0.72f, 0f);
        Tri(top, bottom, notch);
        Tri(top, notch, tipTop);
        Tri(bottom, tipBottom, notch);
        return st.Commit();
    }
}
