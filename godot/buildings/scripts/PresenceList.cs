using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>One row of the players list: who, their banner colour and what they point at.</summary>
public readonly record struct PresenceRow(string Id, string Name, Color Color, string Where);

/// <summary>
/// The Players card sits above the dock's left edge, clear of the board at 1280×720.
/// F2 and the header button fold it. H hides it with the command dock.
/// The local row stays visible while any additional rows supplied by <see cref="SetOthers"/> scroll beneath it.
/// </summary>
public sealed class PresenceList
{
    /// <summary>Card width: keeps it left of the board's west corner (x ≈ 177 at 1280×720).</summary>
    public const float Width = 150f;
    private const int RemoteRowsVisible = 2;
    private const int RowGap = 4;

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
    private readonly ScrollContainer _scroll;
    private readonly VBoxContainer _others;
    private readonly Label _count;
    private readonly Label _placeholder;
    private readonly Button _toggle;
    private readonly StyleBoxFlat _localDot;
    private readonly VBoxContainer _localRow;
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
        _count.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _count.ClipText = true;
        _count.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _count.MouseFilter = Control.MouseFilterEnum.Pass;
        head.AddChild(_count);
        _toggle = UiTheme.Button(head, "", Toggle);
        _toggle.Name = "PresenceToggle";
        _toggle.Alignment = HorizontalAlignment.Center;
        _toggle.CustomMinimumSize = new Vector2(48f, 0f);
        _toggle.AddThemeFontSizeOverride("font_size", UiTheme.Small);

        _body = new VBoxContainer();
        _body.AddThemeConstantOverride("separation", RowGap);
        col.AddChild(_body);

        (_localRow, _localDot, _localName, _localWhere) = MakeRow(isLocal: true);
        _localName.Name = "LocalPlayerName";
        _body.AddChild(new HSeparator());
        _body.AddChild(_localRow);

        _scroll = new ScrollContainer
        {
            Name = "RemotePlayersScroll",
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            MouseForcePassScrollEvents = false,
        };
        _scroll.GetVScrollBar().FocusMode = Control.FocusModeEnum.None;
        _body.AddChild(_scroll);
        _others = new VBoxContainer { Name = "OtherPlayers", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _others.AddThemeConstantOverride("separation", RowGap);
        _scroll.AddChild(_others);
        _placeholder = UiTheme.Caption("No other players");
        _placeholder.Name = "OthersPlaceholder";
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
        _localName.Text = name;
        _localDot.BgColor = color;
        _localWhere.Text = where;
        _localRow.TooltipText = $"{name} (you)\n{where}";
    }

    /// <summary>Replaces the remote rows (the hook for a future server). An empty list shows the placeholder again.</summary>
    public void SetOthers(IReadOnlyList<PresenceRow> rows)
    {
        foreach (var child in _others.GetChildren()) child.Free();
        float height = 0f;
        foreach (var row in rows)
        {
            var (box, dot, name, where) = MakeRow();
            box.Name = $"Player_{row.Id}";
            dot.BgColor = row.Color;
            name.Text = row.Name;
            where.Text = row.Where;
            box.TooltipText = $"{row.Name}\n{row.Where}";
            _others.AddChild(box);
            if (_others.GetChildCount() <= RemoteRowsVisible)
                height += box.GetCombinedMinimumSize().Y + RowGap;
        }
        _scroll.CustomMinimumSize = new Vector2(0f, Mathf.Max(0f, height - RowGap));
        Refresh();
    }

    private void Refresh()
    {
        int here = 1 + OthersCount;
        _count.Text = $"· {here}";
        _count.TooltipText = $"{here} here";
        _scroll.Visible = OthersCount > 0;
        _placeholder.Visible = OthersCount == 0;
        _toggle.Text = Open ? "Hide" : "Show";
        _toggle.TooltipText = $"{(Open ? "Hide" : "Show")} the players list · Shortcut: F2";
    }

    /// <summary>Two lines: colour dot + name, then the marker target indented under the name.</summary>
    private static (VBoxContainer Box, StyleBoxFlat Dot, Label Name, Label Where) MakeRow(bool isLocal = false)
    {
        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Pass };
        box.AddThemeConstantOverride("separation", 0);
        var top = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        top.AddThemeConstantOverride("separation", 6);
        box.AddChild(top);
        var holder = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var dotPanel = new Panel { CustomMinimumSize = new Vector2(12f, 12f), MouseFilter = Control.MouseFilterEnum.Ignore };
        var dot = new StyleBoxFlat { BgColor = Colors.White, BorderColor = new Color(UiTheme.Text, 0.65f) };
        dot.SetBorderWidthAll(1);
        dot.SetCornerRadiusAll(6);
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
        name.AddThemeFontSizeOverride("font_size", UiTheme.Body);
        name.AddThemeColorOverride("font_color", UiTheme.Text);
        top.AddChild(name);
        if (isLocal) top.AddChild(UiTheme.Heading("You", 11));
        var where = UiTheme.Caption();
        where.CustomMinimumSize = new Vector2(40f, 0f);
        var indent = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        indent.AddThemeConstantOverride("margin_left", 18);
        indent.AddChild(where);
        where.ClipText = true;
        where.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        box.AddChild(indent);
        return (box, dot, name, where);
    }
}
