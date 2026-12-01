using Godot;

namespace SecondCrownShell;

/// <summary>Our crown mark: a small gold crown drawn in code (no image assets in the shell yet).</summary>
public partial class Crest : Control
{
    public float MarkScale { get; set; } = 1f;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(34f, 26f) * MarkScale;
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    public override void _Draw()
    {
        float w = Size.X, h = Size.Y;
        var crown = new[]
        {
            new Vector2(0.06f * w, 0.88f * h), new Vector2(0.02f * w, 0.22f * h), new Vector2(0.28f * w, 0.52f * h),
            new Vector2(0.50f * w, 0.06f * h), new Vector2(0.72f * w, 0.52f * h), new Vector2(0.98f * w, 0.22f * h),
            new Vector2(0.94f * w, 0.88f * h),
        };
        DrawColoredPolygon(crown, ShellTheme.DeepGold);
        var outline = new Vector2[crown.Length + 1];
        crown.CopyTo(outline, 0);
        outline[^1] = crown[0];
        DrawPolyline(outline, ShellTheme.BrightGold, 1.5f, true);
        DrawRect(new Rect2(0.06f * w, 0.80f * h, 0.88f * w, 0.14f * h), ShellTheme.BrightGold);
        DrawCircle(new Vector2(0.5f * w, 0.62f * h), 0.07f * h + 1f, new Color(0.30f, 0.62f, 0.30f));
    }
}
