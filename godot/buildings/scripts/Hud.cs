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

    public static readonly Color Text = new(0.97f, 0.94f, 0.88f);
    public static readonly Color Dim = new(0.68f, 0.66f, 0.61f);
    public static readonly Color Gold = new(1f, 0.86f, 0.46f);

    public PanelContainer Panel { get; }
    public RichTextLabel Body { get; }
    private readonly Corner _corner;
    private readonly StyleBoxFlat _style;
    private readonly float _width;
    private const float Margin = 10f;

    public HudPanel(CanvasLayer layer, string name, Corner corner, float width = 250f)
    {
        _corner = corner;
        _width = width;
        _style = new StyleBoxFlat
        {
            BgColor = new Color(0.07f, 0.065f, 0.06f, 0.90f),
            BorderColor = new Color(Gold, 0.56f),
            ContentMarginLeft = 9f,
            ContentMarginRight = 9f,
            ContentMarginTop = 6f,
            ContentMarginBottom = 7f,
            ShadowSize = 4,
            ShadowColor = new Color(0f, 0f, 0f, 0.36f),
        };
        _style.SetBorderWidthAll(1);
        _style.BorderWidthLeft = 2;
        _style.SetCornerRadiusAll(6);

        Panel = new PanelContainer { Name = name, MouseFilter = Control.MouseFilterEnum.Ignore };
        Panel.AddThemeStyleboxOverride("panel", _style);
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
        Body.AddThemeColorOverride("default_color", Text);
        Body.AddThemeFontSizeOverride("normal_font_size", 13);
        Body.AddThemeFontSizeOverride("bold_font_size", 14);
        Body.AddThemeConstantOverride("table_h_separation", 8);
        Panel.AddChild(Body);
    }

    public void UpdateTheme(float darkness)
    {
        _style.BgColor = new Color(0.07f, 0.065f, 0.06f, 0.90f).Lerp(new Color(0.09f, 0.11f, 0.16f, 0.92f), darkness);
        _style.BorderColor = new Color(0.92f, 0.78f, 0.42f, 0.56f).Lerp(new Color(1f, 0.86f, 0.48f, 0.76f), darkness);
    }

    public void SetText(string bbcode)
    {
        if (Body.Text == bbcode) return;
        Body.Text = bbcode;
        Panel.Size = new Vector2(_width + 18f, 0f);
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
