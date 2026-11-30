using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Small info panels pinned to a screen corner (Selected, Encounter). They use the shared <see cref="UiTheme.Card"/>
/// style, so they match the command dock and the top strip and follow the day/night tint with them. The text is BBCode
/// (team colours, a small table). The panel ignores the mouse, so clicks pass through to the board, except for the
/// optional <see cref="Actions"/> row of buttons under the text (building actions on the Selected card).
/// </summary>
public sealed class HudPanel
{
    public enum Corner { TopRight, BottomRight }

    public static Color Text => UiTheme.Text;
    public static Color Dim => UiTheme.Dim;
    public static Color Gold => UiTheme.Gold;

    public PanelContainer Panel { get; }
    public RichTextLabel Body { get; }
    /// <summary>A row of buttons under the text; hidden while it has no visible button.</summary>
    public HBoxContainer Actions { get; }
    private readonly Corner _corner;
    private readonly float _width;
    private readonly Label _title;
    private readonly RichTextLabel _meta;
    private readonly Label _actionHint;

    public HudPanel(Node parent, string name, Corner corner, string title, float width = 250f)
    {
        _corner = corner;
        _width = width;

        Panel = new PanelContainer { Name = name, MouseFilter = Control.MouseFilterEnum.Ignore, Theme = UiTheme.Theme };
        Panel.AddThemeStyleboxOverride("panel", UiTheme.Card);
        parent.AddChild(Panel);

        var col = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(width, 0f) };
        col.AddThemeConstantOverride("separation", 4);
        Panel.AddChild(col);

        var head = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        head.AddThemeConstantOverride("separation", 6);
        col.AddChild(head);

        _title = UiTheme.Heading(title, 15);
        head.AddChild(_title);
        head.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });

        _meta = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.Off,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        _meta.AddThemeFontSizeOverride("normal_font_size", UiTheme.Small);
        _meta.AddThemeFontSizeOverride("bold_font_size", UiTheme.Small);
        head.AddChild(_meta);

        col.AddChild(new HSeparator { MouseFilter = Control.MouseFilterEnum.Ignore });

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
        Body.AddThemeConstantOverride("table_v_separation", 1);
        col.AddChild(Body);

        Actions = new HBoxContainer { Name = "Actions", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        Actions.AddThemeConstantOverride("separation", 4);
        col.AddChild(Actions);

        _actionHint = UiTheme.Caption();
        _actionHint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _actionHint.Visible = false;
        col.AddChild(_actionHint);
    }

    /// <summary>Shows the action row and its current cost, result or availability.</summary>
    public void RefreshActions(string hint)
    {
        bool any = false;
        foreach (var child in Actions.GetChildren())
            if (child is Control { Visible: true }) any = true;
        if (Actions.Visible == any && _actionHint.Text == hint) return;
        Actions.Visible = any;
        _actionHint.Text = hint;
        _actionHint.Visible = any && hint.Length > 0;
        Panel.Size = new Vector2(_width + 2 * UiTheme.Pad, 0f);
        Panel.ResetSize();
    }

    public bool Visible
    {
        get => Panel.Visible;
        set => Panel.Visible = value;
    }

    public void SetHeader(string title, string metaBbcode = "")
    {
        bool changed = false;
        if (_title.Text != title) { _title.Text = title; changed = true; }
        if (_meta.Text != metaBbcode)
        {
            _meta.Text = metaBbcode;
            _meta.Visible = !string.IsNullOrEmpty(metaBbcode);
            changed = true;
        }
        if (changed)
        {
            Panel.Size = new Vector2(_width + 2 * UiTheme.Pad, 0f);
            Panel.ResetSize();
        }
    }

    public void SetText(string bbcode)
    {
        if (Body.Text == bbcode) return;
        Body.Text = bbcode;
        Panel.Size = new Vector2(_width + 2 * UiTheme.Pad, 0f);
        Panel.ResetSize(); // shrink back when the text gets shorter
    }

    /// <summary>
    /// Keeps the panel in its corner (call every frame; the window can be resized). <paramref name="top"/> and
    /// <paramref name="bottom"/> are the space taken by full-width bars (the status strip) so the card sits clear of them.
    /// </summary>
    public void Place(Vector2 viewport, float top = 0f, float bottom = 0f)
    {
        Panel.ResetSize(); // The rich text can finish measuring after SetText returns.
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
