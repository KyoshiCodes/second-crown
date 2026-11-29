using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Fixed-angle isometric camera. Orthographic by default (true isometric pitch),
/// with an optional low-perspective mode. Rotation snaps in 90° steps so the
/// same four views can later be rendered as sprites.
/// </summary>
public partial class IsoCamera : Camera3D
{
    [Export] public Vector3 Target = new(0f, 0.15f, 0f);
    [Export] public float PitchDegrees = -35.264f; // atan(1/sqrt(2)): classic isometric
    [Export] public float YawDegrees = 45f;
    [Export] public float OrthoSize = 8.0f;
    [Export] public float PerspectiveFov = 18f;

    public bool IsOrthographic => Projection == ProjectionType.Orthogonal;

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
            Size = Mathf.Clamp(Size * factor, 3f, 20f);
        else
            Fov = Mathf.Clamp(Fov * factor, 6f, 40f);
    }

    public void ToggleProjection()
    {
        Projection = IsOrthographic ? ProjectionType.Perspective : ProjectionType.Orthogonal;
        ApplyTransform();
    }

    private void ApplyTransform()
    {
        // Perspective sits further back so the low FOV still frames the 3x3 board cleanly.
        float distance = IsOrthographic ? 20f : 25f;
        var basis = Basis.FromEuler(new Vector3(Mathf.DegToRad(PitchDegrees), Mathf.DegToRad(YawDegrees), 0f));
        // A camera looks down its local -Z, so it sits along +Z from the target.
        Transform = new Transform3D(basis, Target + basis.Z * distance);
    }
}
