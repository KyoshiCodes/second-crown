using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Small info panels pinned to a screen corner (Selected, Encounter). They use the shared <see cref="UiTheme.Card"/>
/// style, so they match the command dock and the top strip and follow the day/night tint with them. The text is BBCode
/// (team colours, a small table). The panel ignores the mouse, so clicks pass through to the board.
/// </summary>
public sealed class HudPanel
{
    public enum Corner { TopRight, BottomRight }

    public static Color Text => UiTheme.Text;
    public static Color Dim => UiTheme.Dim;
    public static Color Gold => UiTheme.Gold;

    public PanelContainer Panel { get; }
    public RichTextLabel Body { get; }
    private readonly Corner _corner;
    private readonly float _width;

    public HudPanel(CanvasLayer layer, string name, Corner corner, float width = 250f)
    {
        _corner = corner;
        _width = width;

        Panel = new PanelContainer { Name = name, MouseFilter = Control.MouseFilterEnum.Ignore, Theme = UiTheme.Theme };
        Panel.AddThemeStyleboxOverride("panel", UiTheme.Card);
        layer.AddChild(Panel);

        Body = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(width, 0f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        Body.AddThemeConstantOverride("table_h_separation", 8);
        Panel.AddChild(Body);
    }

    public bool Visible
    {
        get => Panel.Visible;
        set => Panel.Visible = value;
    }

    public void SetText(string bbcode)
    {
        if (Body.Text == bbcode) return;
        Body.Text = bbcode;
        Panel.Size = new Vector2(_width + 18f, 0f);
        Panel.ResetSize(); // shrink back when the text gets shorter
    }

    /// <summary>
    /// Keeps the panel in its corner (call every frame; the window can be resized). <paramref name="top"/> and
    /// <paramref name="bottom"/> are the space taken by full-width bars (the status strip) so the card sits clear of them.
    /// </summary>
    public void Place(Vector2 viewport, float top = 0f, float bottom = 0f)
    {
        var s = Panel.Size;
        float m = UiTheme.Margin;
        Panel.Position = _corner switch
        {
            Corner.TopRight => new Vector2(viewport.X - s.X - m, top + m),
            _ => new Vector2(viewport.X - s.X - m, viewport.Y - bottom - s.Y - m),
        };
    }

    public static string Hex(Color c) => UiTheme.Hex(c);
}
