using Godot;

namespace SecondCrownShell;

/// <summary>
/// The top bar's Settings button: a square themed <see cref="Button"/> with a gear drawn in the button's own font
/// colour (so it follows Day and Snowy night, hover and focus like any label). Drawn, not a font glyph, so it never
/// depends on the system font having ⚙. Static: it redraws only when the button state or theme changes.
/// </summary>
public partial class GearButton : Button
{
    private const int Teeth = 8;

    public override void _Ready()
    {
        Text = "";
        FocusMode = FocusModeEnum.All;
        CustomMinimumSize = new Vector2(36f, 36f);
        MouseEntered += QueueRedraw;
        MouseExited += QueueRedraw;
        FocusEntered += QueueRedraw;
        FocusExited += QueueRedraw;
        ButtonDown += QueueRedraw;
        ButtonUp += QueueRedraw;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged) QueueRedraw();
    }

    public override void _Draw()
    {
        var ink = GetThemeColor(
            Disabled ? "font_disabled_color"
            : IsPressed() ? "font_pressed_color"
            : IsHovered() ? "font_hover_color"
            : HasFocus() ? "font_focus_color"
            : "font_color",
            "Button");
        var c = Size / 2f;
        float r = Mathf.Min(Size.X, Size.Y) * 0.26f;
        var teeth = new Vector2[Teeth * 4];
        for (int i = 0; i < Teeth; i++)
        {
            float a = Mathf.Tau * i / Teeth;
            float half = Mathf.Tau / Teeth * 0.22f;
            teeth[i * 4 + 0] = c + Vector2.FromAngle(a - half * 1.6f) * r;
            teeth[i * 4 + 1] = c + Vector2.FromAngle(a - half) * (r * 1.42f);
            teeth[i * 4 + 2] = c + Vector2.FromAngle(a + half) * (r * 1.42f);
            teeth[i * 4 + 3] = c + Vector2.FromAngle(a + half * 1.6f) * r;
        }
        DrawColoredPolygon(teeth, ink);
        DrawCircle(c, r * 1.02f, ink);
        var hole = GetThemeStylebox(
            Disabled ? "disabled"
            : IsPressed() ? "pressed"
            : IsHovered() ? "hover"
            : "normal",
            "Button") is StyleBoxFlat box ? box.BgColor : new Color(0, 0, 0, 0.6f);
        hole.A = 1f;
        DrawCircle(c, r * 0.42f, hole);
    }
}
