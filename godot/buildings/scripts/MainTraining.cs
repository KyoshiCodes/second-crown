using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Train mode (I, or Build ▸ Train units): a see-through ghost of the chosen unit follows the mouse over the board,
/// green on an empty tile and red where a building, prop or unit already stands; a left click puts a copy of that unit
/// on the tile centre, which goes through a short training state (<see cref="TrainingSite"/>) and then becomes a normal
/// board unit (selectable, follows stance R, clash C, wear U). , / . choose the unit, Backspace (while training)
/// dismisses the last one trained, Esc or a right click leaves train mode. Build mode (A) and train mode take turns.
/// Prototype only: free, instant, not saved, and not part of the sim.
/// </summary>
public partial class Main
{
    /// <summary>One unit trained in train mode, newest last (Backspace while training dismisses the newest).</summary>
    private readonly record struct TrainedRecord(Unit Unit, int Row, int Col, double FinishedAt);

    private bool _training;
    private bool _trainSection;             // the Build tab shows Train units instead of Buildings
    private int _trainKind = 1;             // index into UnitFactory.Kinds (Spearman)
    private Node3D _unitGhost;
    private string _unitGhostKind;
    private string _trainNote = "";
    private readonly List<TrainedRecord> _trained = new();
    private readonly Dictionary<Unit, TrainingSite> _drills = new();
    private Control _buildingsBox, _trainBox;
    private Button _segBuild, _segTrain, _trainButton, _undoTrainButton;
    private Label _trainKindLabel, _trainStatus, _trainHint;

    private static string TrainKind(int index) => UnitFactory.Kinds[index];
    private string TrainKindNow => TrainKind(_trainKind);

    // ---------------------------------------------------------------- dock

    private void BuildTrainSection(VBoxContainer page)
    {
        var train = new VBoxContainer { Visible = false };
        train.AddThemeConstantOverride("separation", 3);
        page.AddChild(train);
        _trainBox = train;

        var kindRow = GameHud.Row(train);
        var previous = UiTheme.Button(kindRow, "◂", () => CycleTrainKind(-1), ", (previous unit)");
        _trainKindLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        kindRow.AddChild(_trainKindLabel);
        var next = UiTheme.Button(kindRow, "▸", () => CycleTrainKind(1), ". (next unit)");
        foreach (var arrow in new[] { previous, next })
        {
            arrow.CustomMinimumSize = new Vector2(34f, 0f);
            arrow.Alignment = HorizontalAlignment.Center;
        }

        var actions = GameHud.Row(train);
        _trainButton = Btn(actions, ToggleTraining, "I (Esc / right-click exits)");
        _trainButton.ToggleMode = true;
        _undoTrainButton = Btn(actions, RemoveLastTrained, "Backspace while training", "Dismiss last");
        _trainButton.Alignment = _undoTrainButton.Alignment = HorizontalAlignment.Center;

        _trainStatus = UiTheme.Caption();
        _trainHint = UiTheme.Caption();
        _trainHint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _trainHint.CustomMinimumSize = new Vector2(0f, 30f);
        train.AddChild(_trainStatus);
        train.AddChild(_trainHint);
    }

    /// <summary>The Buildings / Train units switch at the top of the Build tab.</summary>
    private void ShowBuildSection(bool units)
    {
        _trainSection = units;
        RefreshUi();
    }

    private void RefreshTrainUi()
    {
        if (_trainButton == null) return;
        _trainButton.Text = _training ? "Stop training" : "Start training";
        _trainButton.SetPressedNoSignal(_training);
        _trainKindLabel.Text = $"{UnitFactory.Display(TrainKindNow)}  ({_trainKind + 1}/{UnitFactory.Kinds.Length})";
        _undoTrainButton.Disabled = _trained.Count == 0;
        _undoTrainButton.TooltipText = _trained.Count == 0 ? "No trained units to dismiss"
            : $"Backspace while training · Dismiss {UnitFactory.Display(_trained[^1].Unit.Kind)} from {TileName(_trained[^1].Row, _trained[^1].Col)}";
        RefreshTrainStatus();
    }

    private void RefreshTrainStatus()
    {
        if (_trainStatus == null) return;
        if (_training && _hover is (int row, int col))
        {
            bool free = _hoverBlock == null;
            _trainStatus.Text = $"{TileName(row, col)} · {(free ? "Free tile" : "Blocked")}";
            _trainStatus.AddThemeColorOverride("font_color", free ? GhostOk : GhostBlocked.Lightened(0.2f));
            _trainHint.Text = free ? $"Left-click to train a {UnitFactory.Display(TrainKindNow)}." : _hoverBlock + ".";
            return;
        }

        _trainStatus.Text = _training ? "Choose a tile" : $"Training off · {_trained.Count} trained";
        _trainStatus.AddThemeColorOverride("font_color", _training ? UiTheme.Gold : UiTheme.Dim);
        _trainHint.Text = _trainNote != "" ? _trainNote
            : _training ? "Move the pointer onto an empty tile. Esc stops training."
            : "I to start · , / . to choose a unit";
    }

    // ---------------------------------------------------------------- mode

    private void ToggleTraining()
    {
        if (_training) StopTraining();
        else StartTraining();
    }

    private void StartTraining()
    {
        if (_placing) StopPlacing();
        _training = true;
        _trainNote = "";
        _trainSection = true;
        _hud.ShowTab(_buildPage);
        EnsureUnitGhost();
        RefreshUi();
    }

    private void StopTraining()
    {
        _training = false;
        _hover = null;
        HideUnitGhost();
        RefreshUi();
    }

    /// <summary>, / .: previous / next unit to train (also while not training, so you can pick first).</summary>
    private void CycleTrainKind(int dir)
    {
        _trainKind = Mathf.PosMod(_trainKind + dir, UnitFactory.Kinds.Length);
        _trainNote = "";
        _trainSection = true;
        if (_training) EnsureUnitGhost();
        _hud.ShowTab(_buildPage);
        RefreshUi();
    }

    private void HideUnitGhost()
    {
        if (_unitGhost != null) _unitGhost.Visible = false;
        if (_ghostFrame != null && !_placing) _ghostFrame.Visible = false;
    }

    // ---------------------------------------------------------------- ghost

    /// <summary>(Re)builds the unit ghost: the real model in its idle pose, every mesh in the shared see-through colour.</summary>
    private void EnsureUnitGhost()
    {
        EnsureGhostFrame();
        if (_unitGhost != null && _unitGhostKind == TrainKindNow) return;
        _unitGhost?.QueueFree();
        _unitGhostKind = TrainKindNow;
        _unitGhost = UnitFactory.Create(TrainKindNow);
        _unitGhost.Name = "UnitGhost";
        _unitGhost.Visible = false;
        _unitGhost.SetMeta("fx", true);
        Wear.Apply(_unitGhost, WearStage.Clean);
        Ghostify(_unitGhost);
        AddChild(_unitGhost);
    }

    /// <summary>Units face the camera when they arrive, so the new soldier reads straight away.</summary>
    private float ArrivalYaw => _camera.YawDegrees;

    /// <summary>Per frame while training: the unit ghost and the tile frame follow the tile under the mouse.</summary>
    private void UpdateTraining()
    {
        if (!_training || _unitGhost == null) return;
        var mouse = _mouseOverride ?? GetViewport().GetMousePosition();
        (int, int)? hover = PlacementTileAt(mouse, out int r, out int c) ? (r, c) : null;
        string block = hover != null ? BlockReason(r, c) : null;
        if (hover != _hover || block != _hoverBlock)
        {
            _hover = hover;
            _hoverBlock = block;
            RefreshTrainStatus();
        }
        bool show = hover != null;
        _ghostFrame.Visible = show;
        _unitGhost.Visible = show;
        if (!show) return;

        var (row, col) = hover.Value;
        TintGhost(block == null);
        _unitGhost.Position = _ghostFrame.Position = TileCenter(row, col);
        _unitGhost.RotationDegrees = new Vector3(0f, ArrivalYaw, 0f);
    }

    // ---------------------------------------------------------------- train / dismiss

    /// <summary>Left click while training: train on the tile under the mouse, or say why not.</summary>
    private void TryTrainAt(Vector2 screen)
    {
        if (!PlacementTileAt(screen, out int row, out int col)) return;
        string block = BlockReason(row, col);
        if (block != null)
        {
            _hover = (row, col);
            _hoverBlock = block;
            RefreshTrainStatus();
            return;
        }
        TrainUnit(TrainKindNow, row, col);
    }

    private void TrainUnit(string kind, int row, int col)
    {
        var units = GetNode<Node3D>("Units");
        var u = UnitFactory.Create(kind);
        u.Name = $"Trained{kind}{_trained.Count + 1}";
        u.Position = TileCenter(row, col);
        u.RotationDegrees = new Vector3(0f, ArrivalYaw, 0f);
        units.AddChild(u);
        Wear.Apply(u, _unitWear);
        u.SetReady(_combatReady); // the training site restores this stance when it finishes
        _units.Add(u);
        _unitRole[u] = $"trained on {TileName(row, col)}";
        _trained.Add(new TrainedRecord(u, row, col, 0));

        var site = new TrainingSite { Name = $"Training{_trained.Count}", Unit = u, Position = u.Position };
        site.Finished += OnTrainingFinished;
        units.AddChild(site);
        _drills[u] = site;

        // The new unit becomes the selection, so the Selected panel shows it training.
        _trainNote = $"Training {UnitFactory.Display(kind)} on {TileName(row, col)}.";
        SelectUnit(u);
        UpdateTraining();
        RefreshUi();
    }

    private void OnTrainingFinished(TrainingSite site)
    {
        var u = site.Unit;
        _drills.Remove(u);
        if (!IsInstanceValid(u)) return;
        int index = _trained.FindIndex(x => x.Unit == u);
        if (index >= 0) _trained[index] = _trained[index] with { FinishedAt = Time.GetTicksMsec() / 1000.0 };
        _trainNote = $"{UnitFactory.Display(u.Kind)} trained on {TileName(_trained[index].Row, _trained[index].Col)}.";
        RefreshUi();
    }

    /// <summary>Backspace while training (or Dismiss last): take away the newest trained unit, finished or still training.</summary>
    private void RemoveLastTrained()
    {
        if (_trained.Count == 0)
        {
            _trainNote = "No units trained yet.";
            RefreshUi();
            return;
        }
        var rec = _trained[^1];
        _trained.RemoveAt(_trained.Count - 1);
        var u = rec.Unit;
        if (_drills.Remove(u, out var site) && IsInstanceValid(site))
        {
            site.Finished -= OnTrainingFinished;
            site.SetProcess(false);
            site.QueueFree();
        }
        int idx = _units.IndexOf(u);
        if (idx >= 0)
        {
            _units.RemoveAt(idx);
            // A unit omen over this unit goes with it; later indexes shift down by one.
            if (_omenUnit == idx) { _unitOmen = null; _omenUnit = -1; }
            else if (_omenUnit > idx) _omenUnit--;
        }
        _unitRole.Remove(u);
        if (_follow == u) _follow = null;
        if (_selUnit == u) ClearUnitSelection();
        Effects.Clash(u.GlobalPosition + new Vector3(0f, 0.04f, 0f), 0.7f, sparks: false);
        _trainNote = $"Dismissed {UnitFactory.Display(u.Kind)} from {TileName(rec.Row, rec.Col)}.";
        u.Visible = false; // frees at the end of the frame; hidden now so the tile reads as free straight away
        u.QueueFree();
        UpdateTraining();
        RefreshUi();
    }

    // ---------------------------------------------------------------- selected panel

    /// <summary>Extra Selected-panel lines for a unit trained in train mode: training progress, then when it finished.</summary>
    private IEnumerable<string> TrainPanelLines(Unit u, string gold, string dim)
    {
        int i = _trained.FindIndex(x => x.Unit == u);
        if (i < 0) yield break;
        var rec = _trained[i];
        if (_drills.TryGetValue(u, out var site) && IsInstanceValid(site))
        {
            int pct = Mathf.Min(99, Mathf.FloorToInt(site.Progress * 100f));
            int filled = pct * 8 / 100;
            yield return $"[color=#{gold}]In training[/color]  {pct}%";
            yield return $"[color=#{gold}]{new string('■', filled)}[/color][color=#{dim}]{new string('□', 8 - filled)}  {site.Step}[/color]";
        }
        else
        {
            int age = (int)(Time.GetTicksMsec() / 1000.0 - rec.FinishedAt);
            string ago = age < 5 ? "just now" : age < 60 ? $"{age}s ago" : $"{age / 60} min ago";
            yield return $"[color=#8fd18a]Trained[/color]  [color=#{dim}]{ago} · #{i + 1} of {_trained.Count}[/color]";
        }
    }

    // ---------------------------------------------------------------- batch preview

    /// <summary>
    /// `-- --train`: previews train mode by day and snowy night, then checks the controls, the training lifecycle,
    /// dismissal, and that the build keys and the other board keys still work.
    /// </summary>
    private async void BatchTrain()
    {
        string dir = ExportDir();
        bool passed = true;
        void Check(bool condition, string description)
        {
            if (condition) return;
            GD.PushError($"Train check failed: {description}");
            passed = false;
        }
        async Task Seconds(float s)
        {
            for (float t = 0f; t < s; t += (float)GetProcessDeltaTime()) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/train_{name}.png";
            var error = GetViewport().GetTexture().GetImage().SavePng(path);
            Check(error == Error.Ok, $"save {path}: {error}");
            if (error == Error.Ok) GD.Print($"Saved {path}");
        }
        void KeyPress(Key key, bool shift = false)
        {
            GetViewport().PushInput(new InputEventKey { Keycode = key, Pressed = true, ShiftPressed = shift });
            GetViewport().PushInput(new InputEventKey { Keycode = key, Pressed = false, ShiftPressed = shift });
        }
        void Click(Vector2 screen, MouseButton button = MouseButton.Left)
        {
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = button, Position = screen, Pressed = true });
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = button, Position = screen, Pressed = false });
        }
        Vector2 ScreenTile(int row, int col) => _camera.UnprojectPosition(TileCenter(row, col));
        void Hover(int row, int col) => _mouseOverride = ScreenTile(row, col);

        _sky.JumpTo(DayPhase.Day);
        _trainKind = System.Array.IndexOf(UnitFactory.Kinds, "Spearman");

        // Keys: I enters, . / , choose, A and I hand over to each other.
        KeyPress(Key.I);
        Check(_training && _buildPage.Visible && _trainBox.Visible && !_buildingsBox.Visible, "I enters training and opens Build ▸ Train units");
        KeyPress(Key.Period);
        Check(TrainKindNow == "Archer", ". advances the unit choice");
        KeyPress(Key.Comma);
        Check(TrainKindNow == "Spearman", ", returns to the previous unit");
        KeyPress(Key.A);
        Check(_placing && !_training && _buildingsBox.Visible, "A switches from training to build placement");
        KeyPress(Key.I);
        Check(_training && !_placing && _trainBox.Visible, "I switches back to training");

        Hover(3, 3);
        await Seconds(0.5f);
        Check(_unitGhost.Visible && _unitGhost.Position.IsEqualApprox(TileCenter(3, 3)) && _ghostFrame.Visible,
            "the unit ghost and frame sit on D4");
        Check(_trainStatus.Text.Contains("Free tile"), "the dock reports a free tile");
        await Shot("ghost_free");

        Hover(2, 3);
        await Seconds(0.2f);
        Click(_mouseOverride.Value);
        Check(_hoverBlock?.Contains("Barracks") == true && _trained.Count == 0, "clicking the Barracks tile is blocked");
        Check(BlockReason(3, 1)?.Contains("Catapult") == true, "a tile with a unit on it is blocked");
        await Shot("ghost_blocked");

        Hover(3, 3);
        Click(_mouseOverride.Value);
        var spear = _trained.Count == 1 ? _trained[0].Unit : null;
        Check(spear != null && spear.Kind == "Spearman" && _selUnit == spear && _unitSelected, "a click trains a Spearman and selects it");
        Check(_drills.ContainsKey(spear) && _units.Contains(spear), "the new unit is training and on the board");
        await Seconds(1.2f);
        RefreshPanels();
        Check(_selectionPanel.Body.Text.Contains("In training") && _selectionPanel.Body.Text.Contains("Drilling"),
            "Selected shows training progress and step");
        await Shot("training");
        await Seconds(2.0f);
        RefreshPanels();
        Check(!_drills.ContainsKey(spear) && spear.Visible, "training finishes");
        Check(_selectionPanel.Body.Text.Contains("Trained") && _selectionPanel.Body.Text.Contains("trained on D4"),
            "Selected switches to the trained state");
        Check(BlockReason(3, 3)?.Contains("Spearman") == true, "the trained unit occupies its tile");
        await Shot("trained");

        // Stance follows R once trained.
        KeyPress(Key.R);
        Check(spear.CombatReady, "R puts the trained unit in the ready stance");
        KeyPress(Key.R);

        // Snowy night: a Knight (chosen with .) on D6, dismissed mid-training.
        KeyPress(Key.N);
        KeyPress(Key.Key3);
        while (TrainKindNow != "Knight") KeyPress(Key.Period);
        Hover(5, 3);
        await Seconds(2.8f);
        Check(DayCycle.Phase == DayPhase.Night && WeatherFx.Current == Weather.Snow, "N and 3 switch to snowy night");
        await Shot("night_ghost");
        Click(_mouseOverride.Value);
        await Seconds(0.9f);
        await Shot("night_training");
        KeyPress(Key.Backspace);
        Check(_trained.Count == 1 && _drills.Count == 0 && BlockReason(5, 3) == null && !_unitSelected,
            "Backspace while training dismisses the training Knight and frees its tile");

        // Esc leaves training; the build keys and the other board keys still work.
        KeyPress(Key.Escape);
        Check(!_training && !_unitGhost.Visible, "Esc stops training");
        KeyPress(Key.A);
        Hover(3, 4);
        await Seconds(0.2f);
        Click(_mouseOverride.Value);
        Check(_built.Count == 1 && _trained.Count == 1, "build placement still places a building");
        KeyPress(Key.Backspace);
        Check(_built.Count == 0 && _trained.Count == 1, "Backspace outside training still removes the building");
        KeyPress(Key.Escape);
        Check(!_placing, "Esc stops build placement");
        KeyPress(Key.Tab);
        Check(!_unitSelected, "Tab selects a building");
        KeyPress(Key.V);
        Check(_unitSelected, "V selects a unit");
        KeyPress(Key.Escape);
        Check(!_unitSelected, "Esc clears the unit selection");
        KeyPress(Key.I);
        Click(_hud.Dock.GetGlobalRect().GetCenter(), MouseButton.Right);
        Check(!_training, "right-click stops training");
        _mouseOverride = null;
        KeyPress(Key.I);
        KeyPress(Key.Backspace);
        Check(_trained.Count == 0 && BlockReason(3, 3) == null && _undoTrainButton.Disabled, "the last trained unit can be dismissed too");
        KeyPress(Key.Escape);
        if (passed) GD.Print("Train checks passed: controls, ghost, training, dismiss and existing keys.");
        GetTree().Quit(passed ? 0 : 1);
    }
}
