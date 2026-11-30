using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// A player's presence on the board: a small pennant in the player's colour with their name above it, planted at the
/// left screen corner of the pointed tile (or beside a pointed unit) so it never sits on the gold selection diamond
/// or the building. One instance shows the local player; later, one per remote player can be added the same way
/// (<see cref="SetPlayer"/> takes plain name / colour, as they would arrive from a server).
///
/// The unshaded cloth has a dark edge for snow and the name stays near the same screen size as the camera zooms.
/// Both respect scene depth, and the name extends outward from the selected object.
/// It carries the "fx" meta so exports and gallery shots skip it.
/// </summary>
public partial class PresenceMarker : Node3D
{
    private readonly StandardMaterial3D _cloth = Unshaded(Colors.White);
    private readonly StandardMaterial3D _base = Unshaded(Colors.White);
    private Label3D _label;
    private Node3D _flag;
    private float _flash;
    private float _nameWidth;
    private const int NameFontSize = 28;
    private const float NameScreenScale = 0.5f;
    private const float NameHeight = 0.54f;

    public string PlayerName { get; private set; } = "";
    public Color PlayerColor { get; private set; } = Colors.White;

    public override void _Ready()
    {
        SetMeta("fx", true);
        var dark = Unshaded(new Color(0.06f, 0.05f, 0.045f));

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
        var backing = Mesh(Pennant(0.34f, 0.19f), new Vector3(0.008f, 0.355f, -0.005f));
        backing.MaterialOverride = dark;
        _flag.AddChild(backing);
        var cloth = Mesh(Pennant(0.30f, 0.15f), new Vector3(0.018f, 0.355f, 0.005f));
        cloth.MaterialOverride = _cloth;
        _flag.AddChild(cloth);

        _label = new Label3D
        {
            Name = "Name",
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = NameFontSize,
            OutlineSize = 8,
            OutlineModulate = new Color(0.045f, 0.04f, 0.035f),
            Shaded = false,
            DoubleSided = true,
            RenderPriority = 2,
            OutlineRenderPriority = 1,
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

    /// <summary>Conservative screen bounds, including the outward text and a little room for the pennant to sway.</summary>
    public Rect2 ScreenBounds(IsoCamera camera) =>
        ScreenBounds(camera, GlobalPosition, _label.HorizontalAlignment == HorizontalAlignment.Right ? -1 : 1, _label.Visible);

    public Rect2 ScreenBounds(IsoCamera camera, Vector3 point, int side, bool showName)
    {
        float scale = ScaleAt(camera, point);
        var foot = camera.UnprojectPosition(point);
        var tip = camera.UnprojectPosition(point + Vector3.Up * (0.51f * scale));
        var flag = new Rect2(foot.X - 10f, tip.Y - 5f, 33f, foot.Y - tip.Y + 14f);
        if (!showName) return flag;
        var anchor = camera.UnprojectPosition(point + NameOffset(camera, side) * scale);
        return flag.Merge(new Rect2(anchor.X - (side < 0 ? _nameWidth : 3f), anchor.Y - 22f, _nameWidth + 3f, 25f));
    }

    /// <summary>Face the pennant toward the camera and size the name consistently across projections.</summary>
    public void Tick(float delta, IsoCamera camera, int side, bool showName)
    {
        _flash = Mathf.MoveToward(_flash, 0f, delta * 3f);
        float scale = ScaleAt(camera, GlobalPosition);
        Scale = Vector3.One * scale;
        _flag.Scale = Vector3.One * (1f + 0.10f * _flash);
        _flag.Rotation = new Vector3(0f, Mathf.DegToRad(camera.YawDegrees) + 0.12f * Mathf.Sin(Time.GetTicksMsec() * 0.0021f), 0f);
        _label.Visible = showName;
        _label.HorizontalAlignment = side < 0 ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        _label.Position = NameOffset(camera, side);
        _label.PixelSize = NameScreenScale / (scale * PixelsPerUnit(camera, _label.GlobalPosition));
    }

    private static Vector3 NameOffset(IsoCamera camera, int side) => Vector3.Up * NameHeight + camera.GlobalBasis.X * (side * 0.045f);

    private static float ScaleAt(IsoCamera camera, Vector3 point) => Mathf.Clamp(55f / PixelsPerUnit(camera, point), 0.40f, 2.2f);

    private static float PixelsPerUnit(IsoCamera camera, Vector3 point) => Mathf.Max(0.1f,
        camera.UnprojectPosition(point).DistanceTo(camera.UnprojectPosition(point + camera.GlobalBasis.X)));

    private void Apply()
    {
        _cloth.AlbedoColor = PlayerColor;
        _base.AlbedoColor = PlayerColor;
        if (_label == null) return;
        _label.Text = PlayerName;
        _label.Modulate = PlayerColor.Lerp(UiTheme.Text, 0.76f);
        _nameWidth = _label.Font.GetStringSize(PlayerName, fontSize: NameFontSize).X * NameScreenScale + 5f;
    }

    private static StandardMaterial3D Unshaded(Color c) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = c,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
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
