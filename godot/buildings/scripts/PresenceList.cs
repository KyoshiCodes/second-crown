using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>One row of the players list: who, their banner colour and what they point at.</summary>
public readonly record struct PresenceRow(string Id, string Name, Color Color, string Where);

/// <summary>
/// The "Players" card of the command dock: a narrow card perched on the dock's top-left edge. Prototype only.
///
///   Players · 1      [Hide]
///   ● Wren (you)
///     Keep · C3
///   ┆ Other players appear
///     here once a server…
///
/// It is a separate card, not more rows inside the dock, because on the tallest tabs the dock's top-right corner is
/// already within a few pixels of the board's west edge at 1280×720. At <see cref="Width"/> px it stays left of the
/// board's west corner, so opening it never pushes anything onto the board. <see cref="GameHud"/> places it above the
/// dock each frame and hides it with the dock (H).
///
/// The local row comes from <see cref="SetLocal"/>. The remote slot is a separate container filled by
/// <see cref="SetOthers"/>: today nothing calls it, later a server's presence messages (one
/// <see cref="Presence"/> + identity per player, see <c>Main.PresenceWire</c>) would. While it is empty a dim
/// placeholder line marks the spot. **F2** or the header button folds the card down to its header row.
/// </summary>
public sealed class PresenceList
{
    /// <summary>Card width: keeps it left of the board's west corner (x ≈ 177 at 1280×720).</summary>
    public const float Width = 150f;

    public PanelContainer Root { get; }
    public bool Open => _body.Visible;
    public int OthersCount => _others.GetChildCount();
    public string LocalName => _localName.Text;
    public string LocalWhere => _localWhere.Text;
    public Color LocalColor => _localDot.BgColor;
    public bool PlaceholderVisible => _placeholder.Visible;

    /// <summary>Raised when the list opens or closes.</summary>
    public event System.Action Toggled;

    private readonly VBoxContainer _body;
    private readonly VBoxContainer _others;
    private readonly Label _count;
    private readonly Label _placeholder;
    private readonly Button _toggle;
    private readonly StyleBoxFlat _localDot;
    private readonly Label _localName, _localWhere;

    public PresenceList(Control parent)
    {
        Root = new PanelContainer { Name = "PresenceList", MouseFilter = Control.MouseFilterEnum.Stop };
        Root.AddThemeStyleboxOverride("panel", UiTheme.Card);
        parent.AddChild(Root);
        var col = new VBoxContainer { CustomMinimumSize = new Vector2(Width - 2 * UiTheme.Pad, 0f) };
        col.AddThemeConstantOverride("separation", 3);
        Root.AddChild(col);

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 4);
        col.AddChild(head);
        var title = UiTheme.Heading("Players", 13);
        title.VerticalAlignment = VerticalAlignment.Center;
        head.AddChild(title);
        _count = UiTheme.Caption();
        _count.VerticalAlignment = VerticalAlignment.Center;
        head.AddChild(_count);
        head.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        _toggle = UiTheme.Button(head, "", Toggle, "F2");
        _toggle.Name = "PresenceToggle";
        _toggle.Alignment = HorizontalAlignment.Center;
        _toggle.CustomMinimumSize = new Vector2(48f, 0f);
        _toggle.AddThemeFontSizeOverride("font_size", UiTheme.Small);

        _body = new VBoxContainer();
        _body.AddThemeConstantOverride("separation", 1);
        col.AddChild(_body);

        (var local, _localDot, _localName, _localWhere) = MakeRow();
        _localName.AddThemeColorOverride("font_color", UiTheme.Text);
        local.TooltipText = "You (this computer) and your marker's target";
        _body.AddChild(local);

        // Remote players go here (one MakeRow per player). Empty until a server sends presence.
        _others = new VBoxContainer { Name = "OtherPlayers" };
        _others.AddThemeConstantOverride("separation", 1);
        _body.AddChild(_others);
        _placeholder = UiTheme.Caption("┆ Other players appear here once a server is connected.", 11);
        _placeholder.Name = "OthersPlaceholder";
        _placeholder.AddThemeColorOverride("font_color", new Color(UiTheme.Dim, 0.72f));
        _placeholder.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _body.AddChild(_placeholder);

        Refresh();
    }

    public void Toggle() => SetOpen(!Open);

    public void SetOpen(bool open)
    {
        if (open == Open) return;
        _body.Visible = open;
        Refresh();
        Root.ResetSize();
        Toggled?.Invoke();
    }

    /// <summary>The local player's row.</summary>
    public void SetLocal(string name, Color color, string where)
    {
        _localName.Text = $"{name} (you)";
        _localDot.BgColor = color;
        _localWhere.Text = where;
    }

    /// <summary>Replaces the remote rows (the hook for a future server). An empty list shows the placeholder again.</summary>
    public void SetOthers(IReadOnlyList<PresenceRow> rows)
    {
        foreach (var child in _others.GetChildren()) child.Free();
        foreach (var row in rows)
        {
            var (box, dot, name, where) = MakeRow();
            box.Name = $"Player_{row.Id}";
            dot.BgColor = row.Color;
            name.Text = row.Name;
            where.Text = row.Where;
            _others.AddChild(box);
        }
        Refresh();
    }

    private void Refresh()
    {
        int here = 1 + _others.GetChildCount();
        _count.Text = $"· {here}";
        _count.TooltipText = $"{here} here";
        _placeholder.Visible = _others.GetChildCount() == 0;
        _toggle.Text = Open ? "Hide" : "Show";
        _toggle.TooltipText = $"{(Open ? "Hide" : "Show")} the players list · Shortcut: F2";
    }

    /// <summary>Two lines: colour dot + name, then the marker target indented under the name.</summary>
    private static (VBoxContainer Box, StyleBoxFlat Dot, Label Name, Label Where) MakeRow()
    {
        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Pass };
        box.AddThemeConstantOverride("separation", -2);
        var top = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        top.AddThemeConstantOverride("separation", 6);
        box.AddChild(top);
        var holder = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var dotPanel = new Panel { CustomMinimumSize = new Vector2(11f, 11f), MouseFilter = Control.MouseFilterEnum.Ignore };
        var dot = new StyleBoxFlat { BgColor = Colors.White, BorderColor = new Color(0f, 0f, 0f, 0.6f) };
        dot.SetBorderWidthAll(1);
        dot.SetCornerRadiusAll(5);
        dotPanel.AddThemeStyleboxOverride("panel", dot);
        holder.AddChild(dotPanel);
        top.AddChild(holder);
        var name = new Label
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(40f, 0f),
        };
        name.AddThemeFontSizeOverride("font_size", UiTheme.Small + 1);
        top.AddChild(name);
        var where = UiTheme.Caption("", 11);
        where.CustomMinimumSize = new Vector2(40f, 0f);
        var indent = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        indent.AddThemeConstantOverride("margin_left", 17);
        indent.AddChild(where);
        where.ClipText = true;
        where.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        box.AddChild(indent);
        return (box, dot, name, where);
    }
}
