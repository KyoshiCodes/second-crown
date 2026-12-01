using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Player identity and presence (partial <see cref="Main"/>). Prototype only: nothing is sent anywhere yet.
///
/// Identity (<see cref="PlayerIdentity"/>): id, name and colour, kept in user://player.json. Shown on the top strip
/// (chip) and edited in the dock's You tab (name box, Enter to keep, Esc to cancel; eight colour swatches).
/// Presence (<see cref="Presence"/>, <see cref="PresenceMarker"/>): what the player is pointing at. It follows the
/// selection (Tab / click a building, V / click a unit) and a click on an empty tile moves it there without
/// changing the selection. <see cref="PresenceWire"/> is the message a server would get.
///
/// The name box keeps keyboard focus only while you type: Enter, Esc or any click outside it hands the keys back
/// to the board shortcuts. `-- --player` checks all of this (and every shortcut's routing) against a temporary file.
/// </summary>
public partial class Main
{
    private PlayerIdentity _player;
    private PresenceMarker _presenceMarker;
    private Presence _presence = Presence.None;
    private (int Row, int Col)? _pointTile;   // an empty tile clicked since the last selection change
    private bool _presenceMoved;
    private VBoxContainer _playerTab;
    private LineEdit _nameEdit;
    private Label _presenceInfo, _playerColorLabel;
    private readonly List<Button> _swatches = new();
    private int _keysRouted;                  // counts board shortcuts handled in _UnhandledInput (checked by -- --player)

    /// <summary>Loads (or makes) the identity and adds the marker. Called from _Ready before the UI is built.</summary>
    private void InitPlayer()
    {
        var args = OS.GetCmdlineUserArgs();
        if (args.Contains("--player") || args.Contains("--shared") || args.Contains("--login"))
            _player = PlayerIdentity.LoadOrCreate($"{ExportDir()}/player_check_{System.Guid.NewGuid():N}.json");
        else if (MainMenu.IsBoardBatch(args))
            _player = PlayerIdentity.CreateNew();
        else
            _player = PlayerIdentity.LoadOrCreate();
        _player.Changed += OnPlayerChanged;
        _presenceMarker = new PresenceMarker { Name = "PresenceMarker", Visible = false };
        AddChild(_presenceMarker);
        _presenceMarker.SetPlayer(_player.Name, _player.Color);
    }

    // ---------------------------------------------------------------- UI

    /// <summary>You tab: name box, colour swatches and the marker's current target.</summary>
    private void BuildPlayerUi()
    {
        _playerTab = _hud.AddTab("You");
        _hud.PlayerChipPressed += OpenPlayerTab;

        var nameRow = GameHud.Row(_playerTab);
        var nameLabel = UiTheme.Caption("Name");
        nameLabel.VerticalAlignment = VerticalAlignment.Center;
        nameLabel.CustomMinimumSize = new Vector2(44f, 0f);
        nameRow.AddChild(nameLabel);
        _nameEdit = new LineEdit
        {
            Name = "PlayerName",
            MaxLength = PlayerIdentity.MaxNameLength,
            PlaceholderText = "Your name",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CaretBlink = true,
            SelectAllOnFocus = true,
            ContextMenuEnabled = false,
            TooltipText = $"Up to {PlayerIdentity.MaxNameLength} characters. Enter applies. Esc cancels.",
        };
        _nameEdit.AddThemeFontSizeOverride("font_size", UiTheme.Body);
        _nameEdit.AddThemeColorOverride("font_color", UiTheme.Text);
        _nameEdit.AddThemeColorOverride("font_placeholder_color", new Color(UiTheme.Dim, 0.6f));
        _nameEdit.AddThemeColorOverride("caret_color", UiTheme.Gold);
        _nameEdit.AddThemeStyleboxOverride("normal", EditBox(new Color(UiTheme.Gold, 0.28f)));
        _nameEdit.AddThemeStyleboxOverride("focus", EditBox(UiTheme.Gold));
        _nameEdit.TextSubmitted += _ => _nameEdit.ReleaseFocus();
        _nameEdit.FocusExited += () => ApplyName(_nameEdit.Text);
        _nameEdit.GuiInput += e =>
        {
            if (e is InputEventKey { Pressed: true, Keycode: Key.Escape })
            {
                _nameEdit.Text = _player.Name; // cancel: put the current name back before focus leaves
                _nameEdit.ReleaseFocus();
                _nameEdit.AcceptEvent();
            }
        };
        nameRow.AddChild(_nameEdit);
        var set = Btn(nameRow, () => { if (_nameEdit.HasFocus()) _nameEdit.ReleaseFocus(); else ApplyName(_nameEdit.Text); }, "Enter", "Apply");
        set.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        set.CustomMinimumSize = new Vector2(57f, 0f);
        set.Alignment = HorizontalAlignment.Center;

        // Banner colour and the marker share one line so the tab stays short enough to clear the board.
        var captionRow = GameHud.Row(_playerTab);
        _playerColorLabel = UiTheme.Caption();
        _playerColorLabel.MouseFilter = Control.MouseFilterEnum.Pass;
        _playerColorLabel.TooltipText = $"Local profile\n{ProjectSettings.GlobalizePath(_player.Path)}";
        captionRow.AddChild(_playerColorLabel);
        _presenceInfo = UiTheme.Caption();
        _presenceInfo.Name = "PresenceInfo";
        _presenceInfo.AddThemeColorOverride("font_color", UiTheme.Text);
        _presenceInfo.HorizontalAlignment = HorizontalAlignment.Right;
        _presenceInfo.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _presenceInfo.ClipText = true;
        _presenceInfo.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _presenceInfo.MouseFilter = Control.MouseFilterEnum.Pass;
        captionRow.AddChild(_presenceInfo);
        var colorRow = GameHud.Row(_playerTab);
        var group = new ButtonGroup();
        for (int i = 0; i < PlayerIdentity.Colors.Length; i++)
        {
            var (colorName, color) = PlayerIdentity.Colors[i];
            int index = i;
            var swatch = new Button
            {
                Name = $"Swatch_{colorName}",
                ToggleMode = true,
                ButtonGroup = group,
                FocusMode = Control.FocusModeEnum.None,
                CustomMinimumSize = new Vector2(24f, 24f),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                TooltipText = colorName,
                MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            };
            swatch.AddThemeStyleboxOverride("normal", SwatchBox(color, new Color(0f, 0f, 0f, 0.55f), 1));
            swatch.AddThemeStyleboxOverride("hover", SwatchBox(color.Lightened(0.15f), new Color(UiTheme.Gold, 0.7f), 1));
            var ink = new Color(0.08f, 0.06f, 0.06f);
            swatch.AddThemeStyleboxOverride("pressed", SwatchBox(color, ink, 2));
            swatch.AddThemeStyleboxOverride("hover_pressed", SwatchBox(color.Lightened(0.15f), ink, 2));
            swatch.AddThemeColorOverride("font_pressed_color", ink);
            swatch.AddThemeColorOverride("font_hover_pressed_color", ink);
            swatch.Pressed += () =>
            {
                if (_player.SetColor(index)) return;
                OnPlayerChanged();
                _hud.Toast("Colour not saved", "Check profile file access and try again.", false);
            };
            colorRow.AddChild(swatch);
            _swatches.Add(swatch);
        }

        OnPlayerChanged();
    }

    private static StyleBoxFlat EditBox(Color border)
    {
        var s = new StyleBoxFlat
        {
            BgColor = new Color(0.05f, 0.045f, 0.04f, 0.75f),
            BorderColor = border,
            ContentMarginLeft = 6f,
            ContentMarginRight = 6f,
            ContentMarginTop = 2f,
            ContentMarginBottom = 2f,
        };
        s.SetBorderWidthAll(1);
        s.SetCornerRadiusAll(3);
        return s;
    }

    private static StyleBoxFlat SwatchBox(Color fill, Color border, int width)
    {
        var s = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        s.SetBorderWidthAll(width);
        s.SetCornerRadiusAll(4);
        return s;
    }

    /// <summary>The strip chip: show the You tab (and the dock, if hidden) and put the cursor in the name box.</summary>
    private void OpenPlayerTab()
    {
        if (!_hud.Dock.Visible) _hud.ToggleDock();
        _hud.ShowTab(_playerTab);
        _nameEdit.GrabFocus();
    }

    /// <summary>Keeps a typed name (cleaned); an empty one is refused and the box shows the current name again.</summary>
    private void ApplyName(string text)
    {
        string before = _player.Name;
        string clean = PlayerIdentity.CleanName(text);
        if (clean == null)
        {
            _nameEdit.Text = _player.Name;
            _hud.Toast("Name not changed", "Enter a name and try again.", false);
            return;
        }
        if (!_player.Rename(clean))
            _hud.Toast("Name not saved", "Check profile file access and try again.", false);
        _nameEdit.Text = _player.Name;
        if (_player.Name != before) _hud.Toast("Name updated", _player.Name, true);
    }

    private void OnPlayerChanged()
    {
        _hud?.SetPlayer(_player.Name, _player.Color);
        _presenceMarker.SetPlayer(_player.Name, _player.Color);
        if (_nameEdit == null) return;
        if (!_nameEdit.HasFocus()) _nameEdit.Text = _player.Name;
        for (int i = 0; i < _swatches.Count; i++)
        {
            bool selected = i == _player.ColorIndex;
            _swatches[i].SetPressedNoSignal(selected);
            _swatches[i].Text = selected ? "✓" : "";
        }
        _playerColorLabel.Text = $"Banner colour · {_player.ColorName}";
        RefreshPlayersList();
        RefreshAccountUi();
    }

    // ---------------------------------------------------------------- presence

    /// <summary>A click on an empty tile (no building): the marker goes there; the selection stays as it was.</summary>
    private void PointAtTile(int row, int col)
    {
        if (row < 0 || row >= Rows || col < 0 || col >= Cols) return;
        _pointTile = (row, col);
        _presenceMoved = true;
        RefreshUi();
    }

    /// <summary>What the local player points at right now (empty tile click, else selected unit, else building).</summary>
    private Presence CurrentPresence()
    {
        if (_pointTile is (int pr, int pc)) return new Presence(PresenceKind.Tile, pr, pc, "");
        if (_unitSelected && _selUnit != null && IsInstanceValid(_selUnit))
        {
            var (row, col) = TileAt(_selUnit.GlobalPosition);
            return new Presence(PresenceKind.Unit, row, col, _selUnit.Kind);
        }
        if (_placed.Count == 0) return Presence.None;
        var p = _placed[_selected];
        return new Presence(PresenceKind.Building, p.Row, p.Col, (string)p.Node.Name);
    }

    private static (int Row, int Col) TileAt(Vector3 world) =>
        (Mathf.RoundToInt(world.Z / TileSize) + OriginRow, Mathf.RoundToInt(world.X / TileSize) + OriginCol);

    /// <summary>The message a server would receive for this player: identity plus presence.</summary>
    public Godot.Collections.Dictionary PresenceWire() => new()
    {
        ["player"] = _player.ToWire(),
        ["presence"] = _presence.ToWire(_player.Id),
    };

    private string PresenceText(Presence p) => p.Kind switch
    {
        PresenceKind.Tile => $"Marker · tile {TileName(p.Row, p.Col)}",
        PresenceKind.Unit => $"Marker: {UnitFactory.Display(p.Target)} near {TileName(p.Row, p.Col)}",
        PresenceKind.Building => $"Marker: {BuildingFactory.Display(p.Target)} · {TileName(p.Row, p.Col)}",
        _ => "Marker: nothing selected",
    };

    /// <summary>Keep the marker near its target, with the name pointing outward and the HUD clear.</summary>
    private void UpdatePresence(float delta)
    {
        var now = CurrentPresence();
        bool changed = now != _presence;
        // Units walk: a new tile under the same unit is not a new pointer, so no pop.
        bool flash = _presenceMoved || (changed && (now.Kind != _presence.Kind || now.Target != _presence.Target || now.Kind != PresenceKind.Unit));
        _presence = now;
        _presenceMoved = false;
        if (changed && _presenceInfo != null) _presenceInfo.Text = _presenceInfo.TooltipText = PresenceText(now);
        if (changed)
        {
            RefreshPlayersList();
            _oracle.SendPresence(PresenceWire()); // SERVER HOOK: no-op until the Oracle server exists
        }

        bool unitHidden = now.Kind == PresenceKind.Unit && (!_selUnit.Visible || _drills.ContainsKey(_selUnit));
        if (!_ui.Visible || _hud.HelpOpen || now.Kind == PresenceKind.None || unitHidden || _hover == (now.Row, now.Col))
        {
            _presenceMarker.Visible = false;
            return;
        }

        bool unit = now.Kind == PresenceKind.Unit;
        var target = unit ? _selUnit.GlobalPosition : TileCenter(now.Row, now.Col);
        var right = _camera.GlobalBasis.X with { Y = 0f };
        right = right.Normalized();
        float reach = unit ? (UnitFactory.Mounted(_selUnit.Kind) || _selUnit.Kind == "Catapult" ? 0.53f : 0.44f) : 1.04f;
        for (int option = 0; option < 4; option++)
        {
            int side = option % 2 == 0 ? -1 : 1;
            bool showName = option < 2;
            var point = target + right * (side * reach);
            if (_camera.IsPositionBehind(point)) continue;
            var rect = _presenceMarker.ScreenBounds(_camera, point, side, showName);
            if (!PresenceFits(rect)) continue;
            _presenceMarker.MoveTo(point, flash);
            _presenceMarker.Tick(delta, _camera, side, showName);
            _presenceMarker.Visible = true;
            return;
        }
        _presenceMarker.Visible = false;
    }

    private bool PresenceFits(Rect2 rect) =>
        GetViewport().GetVisibleRect().Grow(-4f).Encloses(rect) && !_hud.CoversPresence(rect)
        && !(_skillOverlay?.Visible == true && _skillOverlay.GetGlobalRect().Grow(4f).Intersects(rect))
        && !(_selectionPanel.Visible && _selectionPanel.Panel.GetGlobalRect().Grow(4f).Intersects(rect))
        && !(_encounterPanel.Visible && _encounterPanel.Panel.GetGlobalRect().Grow(4f).Intersects(rect));

    /// <summary>A left click while the name box has focus but lands elsewhere ends typing (and keeps the name).</summary>
    private void ReleaseNameFocusOnClick(InputEvent e)
    {
        if (_nameEdit != null && _nameEdit.HasFocus() && e is InputEventMouseButton { Pressed: true } mb
            && !_nameEdit.GetGlobalRect().HasPoint(mb.Position))
            _nameEdit.ReleaseFocus();
    }

    // ---------------------------------------------------------------- batch check

    /// <summary>
    /// `-- --player`: identity file round trip and name cleaning, the chip and You tab, colour swatches, the presence
    /// marker on a building / unit / empty tile, the name box handing keys back, and every board shortcut's routing.
    /// Saves player_day.png, player_unit_night.png and player_tab.png. Needs a window.
    /// </summary>
    private async void BatchPlayer()
    {
        string dir = ExportDir();
        _savePath = $"{dir}/board_save_check_{System.Guid.NewGuid():N}.json";
        bool passed = true;
        void Check(bool condition, string description)
        {
            if (condition) return;
            GD.PushError($"Player check failed: {description}");
            passed = false;
        }
        async Task Frames(int n)
        {
            for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/player_{name}.png";
            var error = GetViewport().GetTexture().GetImage().SavePng(path);
            Check(error == Error.Ok, $"save {path}: {error}");
            if (error == Error.Ok) GD.Print($"Saved {path}");
        }
        void KeyPress(Key key, bool shift = false)
        {
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true, ShiftPressed = shift });
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = false, ShiftPressed = shift });
        }
        void TypeText(string text)
        {
            foreach (char c in text)
            {
                GetViewport().PushInput(new InputEventKey { Unicode = c, Keycode = Key.None, Pressed = true });
                GetViewport().PushInput(new InputEventKey { Unicode = c, Keycode = Key.None, Pressed = false });
            }
        }
        void Click(Vector2 at)
        {
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = true });
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = false });
        }
        Vector2 Screen(Vector3 world) => _camera.UnprojectPosition(world);

        _sky.JumpTo(DayPhase.Day);
        await Frames(30);

        // Name cleaning.
        Check(PlayerIdentity.CleanName("   ") == null && PlayerIdentity.CleanName("") == null, "empty names are refused");
        Check(PlayerIdentity.CleanName("  Ada   of\tthe  Hold ") == "Ada of the Hold", "spaces are collapsed and trimmed");
        Check(PlayerIdentity.CleanName("[b]Bold[/b]\u0007") == "bBold/b", "markup brackets and control characters are dropped");
        Check(PlayerIdentity.CleanName(new string('x', 40))?.Length == PlayerIdentity.MaxNameLength, "long names are cut");
        Check(PlayerIdentity.CleanName(new string('x', 15) + "𐐀z") == new string('x', 15) + "𐐀",
            "a character outside the BMP is kept whole at the name limit");

        // A fresh identity was made and stored.
        Check(FileAccess.FileExists(ProjectSettings.GlobalizePath(_player.Path)), "identity file written on first run");
        Check(_hud.PlayerChipText == _player.Name && _presenceMarker.PlayerName == _player.Name, "chip and marker show the name");

        // Default selection: the marker is on the selected building's tile.
        Check(_presence.Kind == PresenceKind.Building && _presence.Target == (string)SelectedBuilding.Name, "marker starts on the selected building");
        Check(_presenceMarker.Visible, "marker is visible on the board");

        // Chip → You tab, name box focused; board keys type into the box instead of firing.
        _hud.ShowTab(0);
        var chip = (Control)_hud.Root.FindChild("PlayerChip", recursive: true, owned: false);
        Click(chip.GetGlobalRect().GetCenter());
        await Frames(2);
        Check(_playerTab.Visible && _nameEdit.HasFocus(), "chip opens the You tab with the name box focused");
        var phase = _sky.Phase;
        int routed = _keysRouted;
        TypeText("Tess the Bold");
        KeyPress(Key.F5);
        KeyPress(Key.F1);
        await Frames(1);
        Check(_sky.Phase == phase && _keysRouted == routed && !_hud.HelpOpen && !FileAccess.FileExists(_savePath),
            "typing and function keys stay in the editor while it has focus");
        KeyPress(Key.Enter);
        await Frames(2);
        Check(!_nameEdit.HasFocus() && _player.Name == "Tess the Bold", $"Enter keeps the name (got '{_player.Name}')");
        Check(_hud.PlayerChipText == "Tess the Bold" && _presenceMarker.PlayerName == "Tess the Bold", "chip and marker follow the new name");
        routed = _keysRouted;
        KeyPress(Key.T);
        await Frames(1);
        Check(_keysRouted == routed + 1, "T works again after Enter");

        // Esc cancels an edit; a click outside keeps it; an empty name is refused.
        _nameEdit.GrabFocus();
        TypeText("Nobody");
        KeyPress(Key.Escape);
        await Frames(1);
        Check(!_nameEdit.HasFocus() && _player.Name == "Tess the Bold", "Esc cancels the edit");
        _nameEdit.GrabFocus();
        _nameEdit.Text = "Wren";
        Click(Screen(TileCenter(5, 4))); // Grove: no building on it
        await Frames(2);
        Check(!_nameEdit.HasFocus() && _player.Name == "Wren", "a click outside the box keeps the name");
        _nameEdit.GrabFocus();
        _nameEdit.Text = "   ";
        _nameEdit.ReleaseFocus();
        await Frames(1);
        Check(_player.Name == "Wren" && _nameEdit.Text == "Wren" && _hud.ToastText == "Name not changed", "an empty name is refused");

        // Colour swatch.
        int newColor = _player.ColorIndex == 0 ? 4 : 0; // Crimson (Sky if already Crimson)
        _swatches[newColor].EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(1);
        Check(_player.ColorIndex == newColor && _presenceMarker.PlayerColor == PlayerIdentity.Colors[newColor].Color, "swatch sets the colour");

        // File round trip: same id, name, colour.
        var reread = PlayerIdentity.LoadOrCreate(_player.Path);
        Check(reread.Id == _player.Id && reread.Name == "Wren" && reread.ColorIndex == newColor, "identity file round trip");
        var wire = PresenceWire();
        Check(wire["player"].AsGodotDictionary()["name"].AsString() == "Wren"
              && wire["presence"].AsGodotDictionary()["player"].AsString() == _player.Id, "wire message carries identity and presence");

        // Presence: the earlier click on the empty Grove tile pointed there; Tab returns it to a building.
        await Frames(2);
        Check(_presence.Kind == PresenceKind.Tile && _presence.Row == 5 && _presence.Col == 4, "clicking an empty tile moves the marker there");
        _sky.JumpTo(DayPhase.Day);
        ApplyName("Wren of the Hold");
        Check(_player.Name == "Wren of the Hold", "a longer display name fits the profile");
        await Frames(12);
        Check(_presenceMarker.Visible && PresenceFits(_presenceMarker.ScreenBounds(_camera)), "the daylight marker clears the HUD");
        Check(_hud.Dock.Size.X <= GameHud.DockWidth + 1 && _hud.TopInset <= GameHud.StripHeight, "eight tabs and the strip stay compact");
        foreach (var (row, col) in new[] { (3, 3), (3, 4), (5, 0), (5, 2), (5, 3), (5, 4) })
            Check(PlacementTileAt(Screen(TileCenter(row, col)), out int r, out int c) && (r, c) == (row, col), $"{TileName(row, col)} is reachable with You open");
        await Shot("day");
        KeyPress(Key.Tab);
        await Frames(2);
        Check(_presence.Kind == PresenceKind.Building && _presence.Target == (string)SelectedBuilding.Name, "Tab moves the marker to the next building");
        SelectKind("Keep");
        Click(Screen(TileCenter(4, 4)));
        await Frames(2);
        Check(_presence.Kind == PresenceKind.Building && _presence.Target == "SiegeWorkshop", "clicking a building moves the marker");

        // Units, at night in snow.
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        await Frames(30);
        var unit = _units[0];
        Click(Screen(unit.GlobalPosition + new Vector3(0f, 0.18f, 0f)));
        await Frames(2);
        Check(_presence.Kind == PresenceKind.Unit && _presence.Target == unit.Kind, "clicking a unit moves the marker to it");
        await Frames(30);
        Check(_presenceMarker.Visible && PresenceFits(_presenceMarker.ScreenBounds(_camera)), "the snowy-night unit marker clears the HUD");
        await Shot("unit_night");
        KeyPress(Key.Escape);
        await Frames(2);
        Check(_presence.Kind == PresenceKind.Building, "Esc on a unit returns the marker to the building");

        _hud.ShowTab(_playerTab);
        _sky.JumpTo(DayPhase.Dusk);
        _sky.SetWeather(Weather.Clear);
        await Frames(30);
        await Shot("tab");

        // Every board shortcut still reaches the board (exports F7–F10 are left out: they write files and are slow).
        var keys = new (Key Key, bool Shift)[]
        {
            (Key.N, false), (Key.N, false), (Key.T, false), (Key.T, true), (Key.Y, false), (Key.Y, false), (Key.L, false), (Key.L, false),
            (Key.W, false), (Key.Key1, false), (Key.Key2, false), (Key.Key3, false), (Key.Key1, false),
            (Key.Q, false), (Key.E, false), (Key.P, false), (Key.P, false), (Key.Home, false),
            (Key.H, false), (Key.H, false), (Key.F1, false), (Key.F1, false),
            (Key.A, false), (Key.Bracketright, false), (Key.Bracketleft, false), (Key.Escape, false),
            (Key.I, false), (Key.Period, false), (Key.Comma, false), (Key.Escape, false),
            (Key.Tab, false), (Key.Tab, true), (Key.G, false), (Key.G, true), (Key.M, false),
            (Key.R, false), (Key.C, false), (Key.R, false), (Key.U, false), (Key.K, false), (Key.K, false),
            (Key.V, false), (Key.V, true), (Key.Escape, false), (Key.F, false), (Key.F, true), (Key.O, false), (Key.O, false),
            (Key.O, true), (Key.Space, false), (Key.Space, false), (Key.Z, false), (Key.X, false), (Key.X, false),
            (Key.B, false), (Key.J, false), (Key.J, true), (Key.Equal, false), (Key.Minus, false), (Key.Key5, false), (Key.Key6, false),
            (Key.F5, false), (Key.F6, false), (Key.Backspace, false),
        };
        foreach (var (key, shift) in keys)
        {
            int before = _keysRouted;
            KeyPress(key, shift);
            await Frames(1);
            Check(_keysRouted == before + 1, $"shortcut {(shift ? "Shift+" : "")}{key} reaches the board");
        }
        Check(_player.Name == "Wren of the Hold" && _hud.PlayerChipText == _player.Name && _player.ColorIndex == newColor,
            "saving and loading the board keeps the separate local profile");
        if (System.OperatingSystem.IsWindows())
        {
            string file = ProjectSettings.GlobalizePath(_player.Path);
            using (System.IO.File.Open(file, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.Read))
            {
                ApplyName("Lark");
                Check(_player.Name == "Wren of the Hold" && _hud.ToastText == "Name not saved", "an unwritable profile keeps its current name");
                _swatches[(newColor + 1) % _swatches.Count].EmitSignal(BaseButton.SignalName.Pressed);
                Check(_player.ColorIndex == newColor && _swatches[newColor].ButtonPressed && _hud.ToastText == "Colour not saved",
                    "an unwritable profile keeps its selected colour");
            }
        }
        DirAccess.RemoveAbsolute(_savePath);
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(_player.Path));

        GD.Print(passed ? "Player check passed" : "Player check FAILED");
        GetTree().Quit(passed ? 0 : 1);
    }

    private void SelectKind(string kind)
    {
        _selected = _placed.FindIndex(p => p.Node.Name == kind);
        _unitSelected = false;
        MoveSelectRing();
        RefreshUi();
    }
}
