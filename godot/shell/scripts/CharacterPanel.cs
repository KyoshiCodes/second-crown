using System;
using System.Collections.Generic;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Character: a hero card and three identity cards, all filled only from <see cref="CharacterView"/>, which a confirmed
/// read-only <c>GET /me</c> with the login token fills.
///   · The hero card has a living <see cref="HeroPortrait"/>, the confirmed name and title, one profile check time,
///     and "Refresh character".
///   · The Account, Motto and Crest cards each have a living <see cref="CharacterIcon"/>, the confirmed value and a
///     status line. When a fresh confirmed check changes a card's value, its icon rim glows green and the line says so.
/// "Refresh character" here and in the bottom bar runs <see cref="AppShell.RefreshCharacter"/>; the panel keeps its last
/// confirmed summary while the request runs and if it fails. Level, Might, Guard and Renown are placeholders until the
/// server has a hero route. Above those rows, the Hero stats card shows a calm empty-state inset
/// (<c>CharacterStatsEmptyState</c>): a dimmed account icon, a short title (<see cref="StatsEmptyTitle"/>) and a hint
/// (<see cref="StatsEmptyHint"/>). It has no actions and sends nothing; if it cannot be created or drawn, the plain
/// preview line (<c>CharacterStatsNote</c>) stands in as before.
/// </summary>
public partial class CharacterPanel : ShellPanel
{
    public const float IconEdge = 58f;

    /// <summary>Planned hero stats, shown as placeholders.</summary>
    public static readonly (string Name, string Note)[] PlannedStats =
    {
        ("Level", "Grows with training and expeditions"),
        ("Might", "Strength in raids and combat"),
        ("Guard", "Defence of the hold"),
        ("Renown", "Standing in the realm and guild"),
    };

    /// <summary>The identity cards in display order: id (also the icon motif), card title, value label name, and the
    /// short description under the title.</summary>
    public static readonly (string Id, string Title, string Value, string Description)[] Cards =
    {
        ("Account", "Account", "CharacterKind", "How you signed in to the realm."),
        ("Motto", "Motto", "CharacterMotto", "The words your hold lives by."),
        ("Crest", "Crest", "CharacterCrest", "The mark on your banner and shield."),
    };

    /// <summary>The plain preview line under Hero stats (the fallback when the inset is missing).</summary>
    public const string StatsNote = "Preview · Values will appear when the server provides hero stats.";
    /// <summary>Empty-state wording for the Hero stats inset. Wording only: the server has no hero route.</summary>
    public const string StatsEmptyTitle = "No hero stats yet";
    public const string StatsEmptyHint = "Level, Might, Guard and Renown will appear here once the server shares hero stats.";

    private HeroPortrait _portrait;
    private Label _statsNote;
    // Polished, optional empty state. Null when it could not be created; the plain _statsNote line stands in.
    private Control _statsEmptyBox;
    private Label _statsEmptyTitle, _statsEmptyHint;
    private Label _heroName, _titleLine, _readStatus, _confirmed;
    private readonly Dictionary<string, Label> _values = new();
    private readonly Dictionary<string, Label> _cardStatus = new();
    private readonly Dictionary<string, CharacterIcon> _icons = new();
    private readonly ProfileTrend _trend = new();
    private Button _refresh;

    public override string Title => "Character";

    protected override void Build()
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var page = ShellTheme.Column(12);
        page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(page);

        // ---- hero card: portrait on the left, confirmed profile and refresh on the right
        var (heroCard, hero) = Card(null);
        heroCard.Name = "CharacterHero";
        heroCard.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(heroCard);
        var row = ShellTheme.RowBox(16);
        hero.AddChild(row);
        _portrait = new HeroPortrait
        {
            Name = "CharacterPortrait",
            Mode = () => Shell.App.Mode,
            Crest = () => Shell.Character.HasView ? Shell.Character.Crest : "",
        };
        row.AddChild(_portrait);

        var side = ShellTheme.Column(6);
        side.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        side.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(side);
        _heroName = ShellTheme.Text("", "Heading", wrap: true);
        _heroName.Name = "CharacterHeroName";
        side.AddChild(_heroName);
        _titleLine = ShellTheme.Text("", "Subheading", wrap: true);
        _titleLine.Name = "CharacterTitle";
        side.AddChild(_titleLine);
        var checkRow = ShellTheme.RowBox(8);
        var checkCaption = ShellTheme.Text("Last confirmed profile check", "Dim");
        checkRow.AddChild(checkCaption);
        _confirmed = ShellTheme.Text("Not checked yet");
        _confirmed.Name = "CharacterConfirmed";
        checkRow.AddChild(_confirmed);
        side.AddChild(checkRow);

        var foot = ShellTheme.RowBox(10);
        var note = ShellTheme.Text("Edit your name, motto and crest in the web game.", "Dim", wrap: true);
        note.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        note.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(note);
        _refresh = ShellTheme.Btn("Refresh character", () => _ = Shell.RefreshCharacter(), "Primary",
            "Ask the server for your confirmed profile");
        _refresh.Name = "CharacterRefresh";
        _refresh.CustomMinimumSize = new Vector2(170f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        side.AddChild(foot);
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "CharacterReadStatus";
        side.AddChild(_readStatus);

        // ---- identity cards
        var grid = new GridContainer { Name = "CharacterCards", Columns = Cards.Length, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 12);
        page.AddChild(grid);
        foreach (var card in Cards) grid.AddChild(IdentityCard(card.Id, card.Title, card.Value, card.Description));

        // ---- planned stats
        var (statsCard, stats) = Card("Hero stats");
        statsCard.Name = "CharacterPlanned";
        statsCard.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(statsCard);
        _statsNote = ShellTheme.Text(StatsNote, "Dim", wrap: true);
        _statsNote.Name = "CharacterStatsNote";
        stats.AddChild(_statsNote);
        BuildStatsEmptyState(stats);
        foreach (var (name, note2) in PlannedStats)
        {
            var line = new PanelContainer { Name = "CharacterStat_" + name, ThemeTypeVariation = "Row" };
            var r = ShellTheme.RowBox(10);
            var n = ShellTheme.Text(name, "Subheading");
            n.CustomMinimumSize = new Vector2(120f, 0f);
            r.AddChild(n);
            var d = ShellTheme.Text(note2, "Dim", wrap: true);
            d.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            r.AddChild(d);
            r.AddChild(ShellTheme.Text("—", "Subheading"));
            line.AddChild(r);
            stats.AddChild(line);
        }
    }

    /// <summary>The calm Hero stats inset: a dimmed account icon beside a title and a hint. Optional.</summary>
    private void BuildStatsEmptyState(VBoxContainer stats)
    {
        PanelContainer box = null;
        try
        {
            box = new PanelContainer { Name = "CharacterStatsEmptyState", ThemeTypeVariation = "Chip", Visible = false, MouseFilter = MouseFilterEnum.Ignore };
            var row = ShellTheme.RowBox(12);
            row.MouseFilter = MouseFilterEnum.Ignore;
            box.AddChild(row);
            var icon = new CharacterIcon("Account") { Name = "CharacterStatsEmptyIcon", Edge = 44f, Mode = () => Shell.App.Mode };
            icon.Modulate = new Color(1f, 1f, 1f, 0.55f);
            icon.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            icon.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(icon);
            var col = ShellTheme.Column(2);
            col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            col.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(col);
            var title = ShellTheme.Text(StatsEmptyTitle, "FieldLabel", wrap: true);
            title.Name = "CharacterStatsEmptyTitle";
            title.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(title);
            var hint = ShellTheme.Text(StatsEmptyHint, "Dim", wrap: true);
            hint.Name = "CharacterStatsEmptyHint";
            hint.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(hint);
            stats.AddChild(box);
            stats.MoveChild(box, _statsNote.GetIndex() + 1);
            _statsEmptyBox = box;
            _statsEmptyTitle = title;
            _statsEmptyHint = hint;
        }
        catch (Exception ex)
        {
            GD.PushWarning($"Could not show the Hero stats empty state ({ex.Message}).");
            if (box != null && IsInstanceValid(box)) box.QueueFree();
            _statsEmptyBox = null;
            _statsEmptyTitle = _statsEmptyHint = null;
        }
    }

    /// <summary>Shows the Hero stats inset and hides the plain line, or the other way round when the inset is missing or
    /// cannot be drawn. Never throws.</summary>
    private void FillStatsEmptyState()
    {
        bool drawn = false;
        if (_statsEmptyBox != null && IsInstanceValid(_statsEmptyBox))
        {
            try
            {
                drawn = _statsEmptyTitle != null && IsInstanceValid(_statsEmptyTitle) &&
                    _statsEmptyHint != null && IsInstanceValid(_statsEmptyHint);
                _statsEmptyBox.Visible = drawn;
            }
            catch (Exception ex)
            {
                GD.PushWarning($"Could not update the Hero stats empty state ({ex.Message}).");
                drawn = false;
                if (IsInstanceValid(_statsEmptyBox)) _statsEmptyBox.Visible = false;
            }
        }
        if (_statsNote != null && IsInstanceValid(_statsNote)) _statsNote.Visible = !drawn;
    }

    /// <summary>Self-check hook: drop the Hero stats inset so the plain line must stand alone. Returns the old inset.</summary>
    internal Control SetStatsEmptyStateForCheck(Control box)
    {
        var old = _statsEmptyBox;
        if (box == null && old != null && IsInstanceValid(old)) old.Visible = false;
        _statsEmptyBox = box;
        return old;
    }

    private Control IdentityCard(string id, string title, string valueName, string description)
    {
        var box = new PanelContainer
        {
            Name = "CharacterCard_" + id,
            ThemeTypeVariation = "Card",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = $"Your {title.ToLowerInvariant()}, as the server last confirmed it\n{description}",
        };
        var row = ShellTheme.RowBox(10);
        row.MouseFilter = MouseFilterEnum.Ignore;
        box.AddChild(row);
        var icon = new CharacterIcon(id)
        {
            Name = "CharacterIcon_" + id,
            Edge = IconEdge,
            Mode = () => Shell.App.Mode,
            Crest = () => Shell.Character.HasView ? Shell.Character.Crest : "",
        };
        _icons[id] = icon;
        row.AddChild(icon);

        var col = ShellTheme.Column(3);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        col.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(col);

        var name = ShellTheme.Text(title, "TechTitle");
        name.Name = "CharacterCardTitle_" + id;
        col.AddChild(name);
        var desc = ShellTheme.Text(description, "Dim", wrap: true);
        desc.Name = "CharacterCardDescription_" + id;
        col.AddChild(desc);
        var details = new PanelContainer
        {
            Name = "CharacterDetails_" + id,
            ThemeTypeVariation = "Chip",
            MouseFilter = MouseFilterEnum.Ignore,
        };
        var fields = ShellTheme.Column(2);
        fields.MouseFilter = MouseFilterEnum.Ignore;
        details.AddChild(fields);
        col.AddChild(details);

        var value = ShellTheme.Text("—", "Subheading", wrap: true);
        value.Name = valueName;
        _values[id] = value;
        fields.AddChild(value);
        var status = ShellTheme.Text("Not confirmed yet", "Dim", wrap: true);
        status.Name = "CharacterCardStatus_" + id;
        _cardStatus[id] = status;
        fields.AddChild(status);

        foreach (var l in new Control[] { name, desc, value, status }) l.MouseFilter = MouseFilterEnum.Ignore;
        return box;
    }

    public override void OnShown()
    {
        base.OnShown();
        if (!Shell.Busy) Shell.SetStatus("");
        OnViewChanged();
    }

    public override void OnViewChanged()
    {
        var v = Shell.Character;
        // Only a new confirmed revision can light an icon; pending, refused and failed reads keep the same revision.
        bool fresh = _trend.Observe(v);
        _refresh.Disabled = Shell.Busy;

        _heroName.Text = v.HasView ? v.AccountName : "Character profile";
        _titleLine.Text = v.HasView ? TitleFor(v.Kind, v.Crest) : "Refresh character to check your profile.";
        _titleLine.ThemeTypeVariation = v.HasView ? "Subheading" : "Dim";
        _confirmed.Text = v.HasView ? ShellTheme.Clock(v.ConfirmedAtMs) : "Not checked yet";

        foreach (var (id, _, _, _) in Cards)
        {
            _values[id].Text = !v.HasView ? "—" : ValueFor(v, id);
            _values[id].TooltipText = _values[id].Text;
            bool? changed = _trend.Changed(id);
            if (fresh) _icons[id].Pulse(changed == true);
            (_cardStatus[id].Text, _cardStatus[id].ThemeTypeVariation) = changed switch
            {
                null when !v.HasView => ("Not confirmed yet", "Dim"),
                null => ("First confirmed check", "Dim"),
                true => ("Changed at the last check", "Good"),
                false => ("Unchanged at the last check", "Dim"),
            };
        }
        foreach (var l in new[] { _heroName, _titleLine, _confirmed }) l.TooltipText = l.Text;

        var last = Shell.LastCharacterRead;
        _readStatus.ThemeTypeVariation = Shell.CharacterRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.CharacterRefreshing ? "Checking your profile with the server…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed profile." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
        FillStatsEmptyState();
    }

    /// <summary>The card's displayed value from a confirmed summary.</summary>
    public static string ValueFor(CharacterView v, string id) => id switch
    {
        "Account" => KindName(v.Kind),
        "Motto" => v.Motto.Length > 0 ? $"“{v.Motto}”" : "No motto set",
        _ => v.Crest.Length > 0 ? Capitalize(v.Crest) : "None",
    };

    /// <summary>The hero's title line: the account type and crest, e.g. "Guest of the Moon crest".</summary>
    public static string TitleFor(string kind, string crest)
    {
        string who = KindName(kind);
        return crest.Length > 0 ? $"{who} of the {Capitalize(crest)} crest" : $"{who} without a crest";
    }

    private static string KindName(string kind) => kind.ToLowerInvariant() switch
    {
        "guest" => "Guest",
        "discord" => "Discord hero",
        _ => Capitalize(kind),
    };

    private static string Capitalize(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}

/// <summary>
/// Tracks Character's confirmed profile between checks. <see cref="CharacterView.Revision"/> rises only on a confirmed
/// reply, so it marks a new snapshot; each card compares its value with the confirmed check before it.
/// </summary>
public sealed class ProfileTrend
{
    private int _revision;
    private Dictionary<string, string> _latest, _previous;

    /// <summary>Returns true only when a new confirmed check arrived since the last call.</summary>
    public bool Observe(CharacterView view)
    {
        if (!view.HasView || view.Revision == _revision) return false;
        _revision = view.Revision;
        _previous = _latest;
        _latest = new Dictionary<string, string> { ["Account"] = view.Kind, ["Motto"] = view.Motto, ["Crest"] = view.Crest };
        return true;
    }

    /// <summary>Null before two confirmed checks; otherwise whether the card's value changed at the latest one.</summary>
    public bool? Changed(string id) =>
        _latest == null || _previous == null ? null : _latest[id] != _previous[id];
}
