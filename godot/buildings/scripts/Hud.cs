using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Small info panels pinned to a screen corner: a dark, mostly opaque card with warm light text, so it reads the
/// same on a bright noon board and a blue night one. The text is BBCode (team colours, a small table).
/// The panel ignores the mouse, so clicks pass through to the board.
/// </summary>
public sealed class HudPanel
{
    public enum Corner { TopRight, BottomRight }

    public static readonly Color Text = new(0.96f, 0.93f, 0.86f);
    public static readonly Color Dim = new(0.96f, 0.93f, 0.86f, 0.62f);
    public static readonly Color Gold = new(1f, 0.85f, 0.45f);

    public PanelContainer Panel { get; }
    public RichTextLabel Body { get; }
    private readonly Corner _corner;
    private const float Margin = 12f;

    public HudPanel(CanvasLayer layer, string name, Corner corner, float width = 270f)
    {
        _corner = corner;
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.07f, 0.065f, 0.06f, 0.84f),
            BorderColor = new Color(Gold, 0.4f),
            ContentMarginLeft = 10f,
            ContentMarginRight = 10f,
            ContentMarginTop = 7f,
            ContentMarginBottom = 8f,
        };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(6);

        Panel = new PanelContainer { Name = name, MouseFilter = Control.MouseFilterEnum.Ignore };
        Panel.AddThemeStyleboxOverride("panel", style);
        layer.AddChild(Panel);

        Body = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.Off,
            CustomMinimumSize = new Vector2(width, 0f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        Body.AddThemeColorOverride("default_color", Text);
        Body.AddThemeFontSizeOverride("normal_font_size", 14);
        Body.AddThemeFontSizeOverride("bold_font_size", 15);
        Body.AddThemeConstantOverride("table_h_separation", 10);
        Panel.AddChild(Body);
    }

    public void SetText(string bbcode)
    {
        if (Body.Text == bbcode) return;
        Body.Text = bbcode;
        Panel.ResetSize(); // shrink back when the text gets shorter
    }

    /// <summary>Keeps the panel in its corner (call every frame; the window can be resized).</summary>
    public void Place(Vector2 viewport)
    {
        var s = Panel.Size;
        Panel.Position = _corner switch
        {
            Corner.TopRight => new Vector2(viewport.X - s.X - Margin, Margin),
            _ => new Vector2(viewport.X - s.X - Margin, viewport.Y - s.Y - Margin),
        };
    }

    public static string Hex(Color c) => c.ToHtml(false);
}
