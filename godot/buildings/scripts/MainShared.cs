using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Shared time and the players list (partial <see cref="Main"/>). Prototype only: nothing is sent or received.
///
/// Shared time: <see cref="SharedClock"/> turns the sky's day cycle into "Day n · hh:mm" on the top strip with a
/// LOCAL tag. <see cref="ApplySharedTime"/> is where a server snapshot would land: it moves the sky to the server's
/// time and switches the tag to SERVER, so every player would see the same hour. <see cref="UseLocalTime"/> goes back.
///
/// Players list: <see cref="PresenceList"/> in the command dock shows the local player's colour, name and marker
/// target. <see cref="ShowRemotePlayers"/> is the slot for other players (from server presence messages later).
/// F2 or the list's Hide / Show button folds it. `-- --shared` checks all of this.
/// </summary>
public partial class Main
{
    private readonly SharedClock _clock = new();

    /// <summary>The snapshot a server would broadcast: <see cref="SharedClock.ToWire"/>.</summary>
    public Godot.Collections.Dictionary SharedTimeWire() => _clock.ToWire();

    /// <summary>
    /// Applies a server time snapshot ({version, day, time}): the sky jumps there (weather and play state stay) and the
    /// clock reads SERVER. Returns false, changing nothing, for a bad snapshot.
    /// </summary>
    public bool ApplySharedTime(Godot.Collections.Dictionary wire)
    {
        if (!SharedClock.TryReadWire(wire, out int day, out float time)) return false;
        _sky.Restore(time, _sky.Weather, _sky.Playing);
        _clock.SetFromServer(day, time);
        return true;
    }

    /// <summary>Back to this computer's day cycle (keeps the current day and hour).</summary>
    public void UseLocalTime() => _clock.UseLocal();

    /// <summary>Fills the "other players" slot of the list (empty list → placeholder line).</summary>
    public void ShowRemotePlayers(IReadOnlyList<PresenceRow> rows) => _hud.Players.SetOthers(rows);

    /// <summary>Short marker target for the players list ("Keep · C3", "tile E6").</summary>
    private string PresenceShort(Presence p) => p.Kind switch
    {
        PresenceKind.Tile => $"tile {TileName(p.Row, p.Col)}",
        PresenceKind.Unit => $"{UnitFactory.Display(p.Target)} · {TileName(p.Row, p.Col)}",
        PresenceKind.Building => $"{BuildingFactory.Display(p.Target)} · {TileName(p.Row, p.Col)}",
        _ => "—",
    };

    private void RefreshPlayersList() => _hud?.Players.SetLocal(_player.Name, _player.Color, PresenceShort(_presence));

    // ---------------------------------------------------------------- batch check

    /// <summary>
    /// `-- --shared`: clock mapping (dawn 06:00 … midnight 00:00, day count forward and back), the strip readout and
    /// LOCAL / SERVER tag, the server snapshot seam, the players list (local row, remote slot, F2 and the button), the
    /// dock staying off the board on every tab, and every board shortcut's routing. Saves shared_*.png. Needs a window.
    /// </summary>
    private async void BatchShared()
    {
        string dir = ExportDir();
        _savePath = $"{dir}/board_save_check_{System.Guid.NewGuid():N}.json";
        bool passed = true;
        void Check(bool condition, string description)
        {
            if (condition) return;
            GD.PushError($"Shared check failed: {description}");
            passed = false;
        }
        async Task Frames(int n)
        {
            for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Seconds(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/shared_{name}.png";
            var error = GetViewport().GetTexture().GetImage().SavePng(path);
            Check(error == Error.Ok, $"save {path}: {error}");
            if (error == Error.Ok) GD.Print($"Saved {path}");
        }
        void KeyPress(Key key, bool shift = false)
        {
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true, ShiftPressed = shift });
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = false, ShiftPressed = shift });
        }
        void Click(Vector2 at)
        {
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = true });
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = false });
        }
        Vector2 Screen(Vector3 world) => _camera.UnprojectPosition(world);
        Vector2[] BoardOnScreen()
        {
            float h = TileSize * 0.5f;
            return new[]
            {
                Screen(TileCenter(0, 0) + new Vector3(-h, 0f, -h)), Screen(TileCenter(0, Cols - 1) + new Vector3(h, 0f, -h)),
                Screen(TileCenter(Rows - 1, Cols - 1) + new Vector3(h, 0f, h)), Screen(TileCenter(Rows - 1, 0) + new Vector3(-h, 0f, h)),
            };
        }
        bool Clear(Rect2 r) => Geometry2D.IntersectPolygons(
            new[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y) }, BoardOnScreen()).Count == 0;
        // The dock and the Players card above it both stay off the board's top face (default view, 1280×720).
        bool DockClearOfBoard() => Clear(_hud.Dock.GetGlobalRect()) && Clear(_hud.Players.Root.GetGlobalRect())
            && !_hud.Players.Root.GetGlobalRect().Intersects(_hud.Dock.GetGlobalRect());
        var strip = (Control)_hud.Root.FindChild("StatusStrip", owned: false);
        var conditions = (Label)strip.FindChild("ClockConditions", owned: false);
        bool StripFits()
        {
            Rect2 bounds = GetViewport().GetVisibleRect();
            return bounds.Encloses(strip.GetGlobalRect()) && _hud.TopInset <= GameHud.StripHeight
                && strip.GetChild<HBoxContainer>(0).GetChildren().OfType<Control>()
                    .All(child => !child.Visible || bounds.Encloses(child.GetGlobalRect()))
                && Clear(strip.GetGlobalRect());
        }

        // ---- clock mapping (the sky starts at noon on Day 1)
        _sky.JumpTo(DayPhase.Day);
        await Frames(3);
        Check(_clock.Day == 1 && _clock.Hour == 12 && _clock.Minute == 0, $"noon on Day 1 (got {_clock.Text})");
        Check(_hud.ClockText == "Day 1 · 12:00" && _hud.ClockTag == "LOCAL", $"strip shows the local clock (got {_hud.ClockText} {_hud.ClockTag})");
        Check(conditions.Visible && conditions.Text == "Day · Clear" && StripFits(), "the strip shows day and weather in bounds");
        Check(SharedClock.HourOfDay(0f) == 6f && SharedClock.HourOfDay(2f) == 18f && SharedClock.HourOfDay(3f) == 0f, "dawn 06:00, dusk 18:00, night 00:00");
        _sky.StepPhase(1);                       // day → dusk
        await Seconds(1.8);
        Check(_clock.Day == 1 && _clock.Hour == 18, $"T steps to dusk 18:00 (got {_clock.Text})");
        _sky.StepPhase(1);                       // dusk → night: past midnight
        await Seconds(1.8);
        Check(_clock.Day == 2 && _clock.Hour == 0, $"stepping past midnight starts Day 2 (got {_clock.Text})");
        _sky.StepPhase(1);                       // night → dawn
        await Seconds(1.8);
        Check(_clock.Day == 2 && _clock.Hour == 6, $"dawn of Day 2 is 06:00 (got {_clock.Text})");
        _sky.StepPhase(-1);
        await Seconds(1.8);
        _sky.StepPhase(-1);
        await Seconds(1.8);
        Check(_clock.Day == 1 && _clock.Hour == 18, $"Shift+T back past midnight returns to Day 1 (got {_clock.Text})");
        int hourBefore = _clock.Hour;
        _sky.TogglePlay();
        await Seconds(2.2);
        _sky.TogglePlay();
        Check(_clock.Hour != hourBefore || _clock.Minute != 0, $"the clock advances while the cycle plays (got {_clock.Text})");
        _sky.JumpTo(DayPhase.Night);             // a jump keeps the day number
        await Frames(2);
        Check(_clock.Hour == 0, $"a jump moves only the hour (got {_clock.Text})");

        // ---- server seam
        var good = new Godot.Collections.Dictionary { ["version"] = 1, ["day"] = 5, ["time"] = 2.5f };
        Check(ApplySharedTime(good), "a server snapshot is accepted");
        await Frames(2);
        Check(_clock.Day == 5 && _clock.Hour == 21 && Mathf.IsEqualApprox(DayCycle.Time, 2.5f, 0.02f),
            $"the snapshot moves the sky and the clock (got {_clock.Text}, sky {DayCycle.Time:0.00})");
        Check(_hud.ClockTag == "SERVER", "the strip tag reads SERVER");
        var wire = SharedTimeWire();
        Check(SharedClock.TryReadWire(wire, out int wd, out float wt) && wd == 5 && Mathf.IsEqualApprox(wt, 2.5f, 0.02f), "wire round trip");
        Check(!ApplySharedTime(new Godot.Collections.Dictionary { ["day"] = 0, ["time"] = 1f }), "Day 0 is refused");
        Check(!ApplySharedTime(new Godot.Collections.Dictionary { ["version"] = 9, ["day"] = 2, ["time"] = 1f }), "a newer version is refused");
        Check(!ApplySharedTime(new Godot.Collections.Dictionary { ["day"] = 3 }), "a snapshot without time is refused");
        Check(_clock.Day == 5, "a refused snapshot changes nothing");
        UseLocalTime();
        await Frames(2);
        Check(_hud.ClockTag == "LOCAL" && _clock.Day == 5, "back to local keeps the day");
        Check(ApplySharedTime(new Godot.Collections.Dictionary { ["day"] = 5, ["time"] = 2.75f }) && SaveBoard(),
            "save a time before midnight");
        Check(ApplySharedTime(new Godot.Collections.Dictionary { ["day"] = 6, ["time"] = 3.25f }) && LoadBoard(),
            "load the previous evening from after midnight");
        await Frames(2);
        Check(_hud.ClockText == "Day 6 · 22:30", $"load keeps the current day and restores the time (got {_hud.ClockText})");
        UseLocalTime();

        // ---- players list
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        await Frames(20);
        var list = _hud.Players;
        Check(list.Open, "the players list starts open");
        Check(list.LocalName == _player.Name && list.LocalColor == _player.Color, "the list shows your name and colour");
        Check(list.LocalWhere == PresenceShort(_presence) && list.LocalWhere.Contains(BuildingFactory.Display((string)SelectedBuilding.Name)),
            $"the list shows the marker target (got '{list.LocalWhere}')");
        Check(list.PlaceholderVisible && list.OthersCount == 0, "the empty remote slot shows its placeholder");
        KeyPress(Key.Tab);
        await Frames(2);
        Check(list.LocalWhere.Contains(BuildingFactory.Display((string)SelectedBuilding.Name)), "Tab updates the list's target");
        _player.Rename("Brae");
        await Frames(1);
        Check(list.LocalName == "Brae", "a new name reaches the list");

        for (int tab = 0; tab < 8; tab++)
        {
            _hud.ShowTab(tab);
            await Frames(2);
            Check(DockClearOfBoard(), $"dock with the list open stays off the board (tab {tab})");
        }
        _hud.ShowTab(0);
        await Frames(2);
        foreach (var (row, col) in new[] { (3, 3), (3, 4), (5, 0), (5, 2), (5, 3), (5, 4) })
            Check(PlacementTileAt(Screen(TileCenter(row, col)), out int r, out int c) && (r, c) == (row, col), $"{TileName(row, col)} is reachable with the list open");
        Check(_hud.Dock.Size.X <= GameHud.DockWidth + 1 && list.Root.Size.X <= PresenceList.Width + 1, "the dock and the card keep their widths");
        Check(list.Root.Visible && list.Root.GetGlobalRect().Position.Y > _hud.TopInset, "the card sits below the strip");
        KeyPress(Key.H);
        await Frames(2);
        Check(!list.Root.Visible, "H hides the card with the dock");
        KeyPress(Key.H);
        await Frames(2);
        Check(list.Root.Visible, "H shows it again");
        await Shot("day");

        // A future server's rows: only the remote area scrolls, and the card keeps its footprint.
        var rows = new[]
        {
            new PresenceRow("a1", "Ash of Fen", PlayerIdentity.Colors[3].Color, "Market · E3"),
            new PresenceRow("b2", "Corwin", PlayerIdentity.Colors[1].Color, "tile C4"),
            new PresenceRow("c3", "Maren of the western road", PlayerIdentity.Colors[4].Color, "Siege Workshop · D2"),
            new PresenceRow("d4", "Soren", PlayerIdentity.Colors[0].Color, "tile A1"),
            new PresenceRow("e5", "Runa", PlayerIdentity.Colors[2].Color, "Farm · E5"),
        };
        ShowRemotePlayers(rows[..2]);
        await Frames(2);
        Check(list.OthersCount == 2 && !list.PlaceholderVisible, "remote rows replace the placeholder");
        var scroll = (ScrollContainer)list.Root.FindChild("RemotePlayersScroll", owned: false);
        Check(!scroll.GetVScrollBar().Visible, "two remote rows fit without scrolling");
        float twoRowHeight = list.Root.Size.Y;
        ShowRemotePlayers(rows);
        await Frames(3);
        Check(list.OthersCount == rows.Length && scroll.GetVScrollBar().Visible
            && Mathf.IsEqualApprox(list.Root.Size.Y, twoRowHeight, 1f), "additional rows scroll within the same card height");
        for (int tab = 0; tab < 8; tab++)
        {
            _hud.ShowTab(tab);
            await Frames(2);
            Check(DockClearOfBoard(), $"dock with a full players list stays off the board (tab {tab})");
        }
        _hud.ShowTab(_playerTab);
        ApplySharedTime(new Godot.Collections.Dictionary { ["day"] = 7, ["time"] = 3f });
        _sky.SetWeather(Weather.Snow);
        _player.Rename("Sable Ashwarden");
        await Frames(30);
        Check(_hud.ClockText == "Day 7 · 00:00" && _hud.ClockTag == "SERVER"
            && conditions.Visible && conditions.Text == "Night · Snow" && StripFits(), "the snowy-night strip fits with a long player name");
        await Shot("night_remote");
        float cameraSize = _camera.Size;
        GetViewport().PushInput(new InputEventMouseButton
        {
            ButtonIndex = MouseButton.WheelDown,
            Position = scroll.GetGlobalRect().GetCenter(),
            Pressed = true,
        });
        await Frames(2);
        Check(scroll.ScrollVertical > 0 && _camera.Size == cameraSize, "the wheel scrolls players without zooming the board");
        UseLocalTime();
        ShowRemotePlayers(System.Array.Empty<PresenceRow>());
        await Frames(1);
        Check(list.OthersCount == 0 && list.PlaceholderVisible, "clearing remote rows brings the placeholder back");

        // Open / close: the button, then F2.
        var toggle = (Button)_hud.Root.FindChild("PresenceToggle", recursive: true, owned: false);
        await Frames(2); // let the card shrink back after the remote rows go
        float openHeight = list.Root.Size.Y, dockHeight = _hud.Dock.Size.Y;
        Click(toggle.GetGlobalRect().GetCenter());
        await Frames(2);
        Check(!list.Open && toggle.Text == "Show" && list.Root.Size.Y < openHeight, "the button folds the list");
        Check(Mathf.IsEqualApprox(_hud.Dock.Size.Y, dockHeight, 1f), "folding the list leaves the dock as it was");
        await Shot("closed");
        int routed = _keysRouted;
        KeyPress(Key.F2);
        await Frames(2);
        Check(list.Open && _keysRouted == routed + 1 && Mathf.IsEqualApprox(list.Root.Size.Y, openHeight, 1f), "F2 opens it again at the same size");
        _nameEdit.GrabFocus();
        KeyPress(Key.F2);
        await Frames(1);
        Check(list.Open, "F2 types nothing and stays put while the name box has focus");
        _nameEdit.ReleaseFocus();

        // ---- every board shortcut still reaches the board (exports F7–F10 are left out: they write files and are slow)
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        await Frames(10);
        var keys = new (Key Key, bool Shift)[]
        {
            (Key.F2, false), (Key.F2, false),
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
        Check(list.Open, "F2 twice leaves the list open");
        Check(_hud.ClockText == _clock.Text && _hud.ClockText.StartsWith("Day "), "the clock still shows after load and the shortcuts");
        DirAccess.RemoveAbsolute(_savePath);
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(_player.Path));

        GD.Print(passed ? "Shared check passed" : "Shared check FAILED");
        GetTree().Quit(passed ? 0 : 1);
    }
}
