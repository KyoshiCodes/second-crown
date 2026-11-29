using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Fixed-angle isometric camera. Orthographic by default (true isometric pitch),
/// with an optional low-perspective mode. Rotation snaps in 90° steps so the
/// same four views can later be rendered as sprites. The target can pan across the board
/// (arrow keys / middle-drag in Main) and is clamped to the board.
/// </summary>
public partial class IsoCamera : Camera3D
{
    public static readonly Vector3 HomeTarget = new(1f, 0.15f, 1f); // centre of the 6x6 board
    public const float HomeSize = 13.2f;

    [Export] public Vector3 Target = HomeTarget;
    [Export] public float PitchDegrees = -35.264f; // atan(1/sqrt(2)): classic isometric
    [Export] public float YawDegrees = 45f;
    [Export] public float OrthoSize = HomeSize;
    [Export] public float PerspectiveFov = 18f;

    /// <summary>How far the target may pan from the board centre (edge tiles sit at ±5).</summary>
    public float PanLimit = 5.5f;

    public bool IsOrthographic => Projection == ProjectionType.Orthogonal;
    public float EffectiveViewHeight => IsOrthographic ? Size : 2f * 40f * Mathf.Tan(Mathf.DegToRad(Fov) / 2f);

    // Focus (Z in Main): glide the target and zoom toward a goal; panning or Home cancels it.
    private bool _focusing;
    private bool _followMode;
    private Vector3 _goal;
    private float _goalSize;

    /// <summary>True while the camera glides to (or keeps tracking) a focus goal.</summary>
    public bool Focusing => _focusing;
    /// <summary>True after Z focuses on a building or unit until the user pans or resets.</summary>
    public bool Focused { get; private set; }

    /// <summary>Glides the view to centre <paramref name="target"/> at ortho size <paramref name="size"/> (FOV to match in perspective).</summary>
    public void FocusOn(Vector3 target, float size, bool follow = false)
    {
        _goal = Clamp(target);
        _goalSize = size;
        _followMode = follow;
        _focusing = true;
        Focused = true;
    }

    /// <summary>Moves the focus goal (used to follow a walking unit); does nothing when not focusing.</summary>
    public void UpdateFocus(Vector3 target)
    {
        if (_focusing) _goal = Clamp(target);
    }

    public void CancelFocus()
    {
        _focusing = false;
        Focused = false;
    }

    private Vector3 Clamp(Vector3 t)
    {
        var c = HomeTarget;
        t.X = Mathf.Clamp(t.X, c.X - PanLimit, c.X + PanLimit);
        t.Z = Mathf.Clamp(t.Z, c.Z - PanLimit, c.Z + PanLimit);
        return t;
    }

    public override void _Process(double delta)
    {
        if (!_focusing) return;
        float k = 1f - Mathf.Exp(-(float)delta * 6f);
        Target = Target.Lerp(_goal, k);
        if (IsOrthographic)
        {
            Size = Mathf.Lerp(Size, _goalSize, k);
            if (!_followMode && Target.DistanceTo(_goal) < 0.005f && Mathf.Abs(Size - _goalSize) < 0.01f)
            {
                Target = _goal;
                Size = _goalSize;
                _focusing = false;
            }
        }
        else
        {
            float goalFov = Mathf.Clamp(Mathf.RadToDeg(2f * Mathf.Atan(_goalSize / 80f)), 6f, 40f);
            Fov = Mathf.Lerp(Fov, goalFov, k);
            if (!_followMode && Target.DistanceTo(_goal) < 0.005f && Mathf.Abs(Fov - goalFov) < 0.02f)
            {
                Target = _goal;
                Fov = goalFov;
                _focusing = false;
            }
        }
        ApplyTransform();
    }

    public override void _Ready()
    {
        Projection = ProjectionType.Orthogonal;
        Size = OrthoSize;
        Fov = PerspectiveFov;
        Near = 0.1f;
        Far = 200f;
        Current = true;
        ApplyTransform();
    }

    public void SnapRotate(int direction)
    {
        YawDegrees = Mathf.PosMod(YawDegrees + 90f * direction, 360f);
        ApplyTransform();
    }

    public void ZoomBy(float factor)
    {
        if (IsOrthographic)
            Size = Mathf.Clamp(Size * factor, 3f, 26f);
        else
            Fov = Mathf.Clamp(Fov * factor, 6f, 40f);
        // Zooming while focused keeps the focus (and its follow) but takes the new zoom as the goal.
        _goalSize = IsOrthographic ? Size : 80f * Mathf.Tan(Mathf.DegToRad(Fov) / 2f);
    }

    public void ToggleProjection()
    {
        Projection = IsOrthographic ? ProjectionType.Perspective : ProjectionType.Orthogonal;
        ApplyTransform();
    }

    /// <summary>
    /// Moves the target in screen terms: x = right, y = up the screen (away from the camera along the ground).
    /// <paramref name="worldUnits"/> is the distance at the current zoom, so panning feels the same zoomed in or out.
    /// </summary>
    public void Pan(Vector2 dir, float worldUnits)
    {
        if (dir.LengthSquared() < 1e-6f) return;
        _focusing = false;
        Focused = false;
        float yaw = Mathf.DegToRad(YawDegrees);
        var right = new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
        var away = new Vector3(-Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw));
        var t = Target + (right * dir.X + away * dir.Y) * worldUnits;
        var c = HomeTarget;
        t.X = Mathf.Clamp(t.X, c.X - PanLimit, c.X + PanLimit);
        t.Z = Mathf.Clamp(t.Z, c.Z - PanLimit, c.Z + PanLimit);
        Target = t;
        ApplyTransform();
    }

    /// <summary>World units per screen pixel at the current zoom (used for middle-drag panning).</summary>
    public float UnitsPerPixel()
    {
        float h = GetViewport().GetVisibleRect().Size.Y;
        return h < 1f ? 0.01f : EffectiveViewHeight / h;
    }

    /// <summary>Back to the whole-board view: centred target, default zoom, default facing.</summary>
    public void ResetView()
    {
        _focusing = false;
        Focused = false;
        Target = HomeTarget;
        Size = HomeSize;
        Fov = PerspectiveFov;
        YawDegrees = 45f;
        ApplyTransform();
    }

    /// <summary>Re-applies the transform after <see cref="Target"/> is set from outside.</summary>
    public void Refresh() => ApplyTransform();

    private void ApplyTransform()
    {
        // Perspective sits further back so the low FOV still frames the 6x6 board.
        float distance = IsOrthographic ? 20f : 40f;
        var basis = Basis.FromEuler(new Vector3(Mathf.DegToRad(PitchDegrees), Mathf.DegToRad(YawDegrees), 0f));
        // A camera looks down its local -Z, so it sits along +Z from the target.
        Transform = new Transform3D(basis, Target + basis.Z * distance);
    }
}
