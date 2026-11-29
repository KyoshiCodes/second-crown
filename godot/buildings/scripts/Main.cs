using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Entry point. Builds a 3x3 tile board with the five prototype buildings, units for scale,
/// a marching scout, combat poses and clash effects, fire / omen world events, tile props (well, market stall,
/// campfire, boundary banners), a dawn → day → dusk → night cycle, fireflies / leaves, an isometric camera,
/// the sky/weather controller and a small control panel.
/// Everything is built in code so the .tscn stays tiny and merge-friendly.
/// </summary>
public partial class Main : Node3D
{
    public const float TileSize = 2f;

    // Row-major 3x3 layout. Grove/Meadow are scenery and are not exported.
    private static readonly string[,] Layout =
    {
        { "Farm",  "Cottage", "LumberCamp" },
        { "Grove", "Keep",    "Quarry"     },
        { "Grove", "Meadow",  "Grove"      },
    };

    private readonly List<Node3D> _buildings = new();
    private readonly List<Unit> _units = new();
    private SkyController _sky;
    private IsoCamera _camera;
    private Ambient _ambient;
    private MarchPath _march;
    private AmbientMotes _motes;
    private Node3D _selectRing;
    private Node3D _exportHolder;
    private int _selected = 4; // Keep
    private Weather _lastWeather;
    private WearStage _unitWear = WearStage.Clean;
    private bool _combatReady;
    private readonly Dictionary<Node3D, FireEvent> _fires = new();
    private readonly Dictionary<Node3D, OmenEvent> _tileOmens = new();
    private OmenEvent _unitOmen;
    private int _omenUnit = -1;
    private readonly RandomNumberGenerator _rng = new() { Seed = 5 };

    private Button _dayNightButton, _weatherButton, _wearButton, _wearAllButton;
    private Button _readyButton, _unitWearButton, _fireButton, _omenButton, _unitOmenButton;
    private Button _phaseButton, _playButton, _motesButton;
    private Label _status, _marchStatus;
    private CanvasLayer _ui;

    public override void _Ready()
    {
        Palette.Init();

        _sky = new SkyController { Name = "Sky" };
        AddChild(_sky);

        BuildBoard();

        _ambient = new Ambient { Name = "Ambient" };
        AddChild(_ambient);
        foreach (var b in _buildings)
        {
            Wear.Apply(b, WearStage.Clean);
            _ambient.Register(b);
        }
        BuildProps();

        _motes = new AmbientMotes { Name = "AmbientMotes" };
        AddChild(_motes);

        var effects = new Node3D { Name = "Effects" };
        AddChild(effects);
        Effects.Root = effects;

        SpawnUnits();
        BuildSelectionRing();

        _exportHolder = new Node3D { Name = "ExportHolder" };
        AddChild(_exportHolder);

        _camera = new IsoCamera { Name = "IsoCamera" };
        AddChild(_camera);

        BuildUi();
        _lastWeather = _sky.Weather;
        WeatherFx.Apply(GetTree(), _sky.Weather, instant: true);
        _sky.Changed += OnSkyChanged;
        _march.Changed += RefreshUi;
        RefreshUi();

        // Batch mode: `Godot --path godot/buildings -- --export` writes every building and every unit
        // in all three wear stages, then quits.
        if (OS.GetCmdlineUserArgs().Contains("--export"))
            CallDeferred(MethodName.BatchExport);
        // `Godot --path godot/buildings -- --shots` saves one PNG per time of day (dawn, day, dusk, night), then quits.
        else if (OS.GetCmdlineUserArgs().Contains("--shots"))
            CallDeferred(MethodName.BatchShots);
    }

    private async void BatchShots()
    {
        _ui.Visible = false;
        _selectRing.Visible = false;
        string dir = ExportDir();
        foreach (var phase in new[] { DayPhase.Dawn, DayPhase.Day, DayPhase.Dusk, DayPhase.Night })
        {
            _sky.JumpTo(phase);
            for (int i = 0; i < 90; i++) // let flames, motes and fades settle
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/time_{phase.ToString().ToLower()}.png";
            GetViewport().GetTexture().GetImage().SavePng(path);
            GD.Print($"Saved {path}");
        }
        GetTree().Quit();
    }

    private void BatchExport()
    {
        foreach (var stage in new[] { WearStage.Worn, WearStage.Damaged, WearStage.Clean })
        {
            foreach (var b in _buildings) Wear.Apply(b, stage);
            ExportGltf();
            _unitWear = stage;
            ExportUnits();
        }
        GetTree().Quit();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            switch (key.Keycode)
            {
                case Key.N: _sky.ToggleDayNight(); break;
                case Key.T: _sky.StepPhase(key.ShiftPressed ? -1 : 1); break;
                case Key.Y: _sky.TogglePlay(); break;
                case Key.L: ToggleMotes(); break;
                case Key.W: _sky.CycleWeather(); break;
                case Key.Key1: _sky.SetWeather(Weather.Clear); break;
                case Key.Key2: _sky.SetWeather(Weather.Rain); break;
                case Key.Key3: _sky.SetWeather(Weather.Snow); break;
                case Key.Q: _camera.SnapRotate(-1); break;
                case Key.E: _camera.SnapRotate(1); break;
                case Key.P: _camera.ToggleProjection(); RefreshUi(); break;
                case Key.Tab: SelectNext(key.ShiftPressed ? -1 : 1); break;
                case Key.G when key.ShiftPressed: CycleWearAll(); break;
                case Key.G: CycleWearSelected(); break;
                case Key.M: _march.MarchNext(); break;
                case Key.R: ToggleReady(); break;
                case Key.C: Clash(); break;
                case Key.U: CycleUnitWear(); break;
                case Key.F when key.ShiftPressed: ClearFires(); break;
                case Key.F: ToggleFire(); break;
                case Key.O when key.ShiftPressed: NextUnitOmen(); break;
                case Key.O: ToggleTileOmen(); break;
                case Key.Space: _ambient.Paused = !_ambient.Paused; RefreshUi(); break;
                case Key.F8: ExportUnits(); break;
                case Key.F9: ExportGltf(); break;
                case Key.F10: SaveScreenshot(); break;
                default: return;
            }
            GetViewport().SetInputAsHandled();
        }
        else if (e is InputEventMouseButton { Pressed: true } mb)
        {
            if (mb.ButtonIndex == MouseButton.WheelUp) _camera.ZoomBy(0.9f);
            else if (mb.ButtonIndex == MouseButton.WheelDown) _camera.ZoomBy(1.1f);
        }
    }

    private void OnSkyChanged()
    {
        if (_sky.Weather != _lastWeather)
        {
            _lastWeather = _sky.Weather;
            WeatherFx.Apply(GetTree(), _sky.Weather, instant: false);
        }
        RefreshUi();
    }

    private static Vector3 TileCenter(int row, int col) => new((col - 1) * TileSize, 0f, (row - 1) * TileSize);

    // ---------------------------------------------------------------- board

    private void BuildBoard()
    {
        var board = new Node3D { Name = "Board" };
        AddChild(board);

        board.AddChild(new MeshInstance3D
        {
            Name = "Base",
            Mesh = new BoxMesh { Size = new Vector3(6.2f, 0.3f, 6.2f), Material = Palette.Get("board") },
            Position = new Vector3(0f, -0.25f, 0f),
        });

        for (int row = 0; row < 3; row++)
        for (int col = 0; col < 3; col++)
        {
            var tile = new Node3D { Name = $"Tile_{row}_{col}", Position = TileCenter(row, col) };
            board.AddChild(tile);

            tile.AddChild(new MeshInstance3D
            {
                Name = "Ground",
                Mesh = new BoxMesh
                {
                    Size = new Vector3(TileSize - 0.1f, 0.2f, TileSize - 0.1f),
                    Material = Palette.Get((row + col) % 2 == 0 ? "grass" : "grass_alt"),
                },
                Position = new Vector3(0f, -0.1f, 0f),
            });

            string kind = Layout[row, col];
            var piece = BuildingFactory.Create(kind);
            if (piece == null) continue;
            tile.AddChild(piece);
            if (System.Array.IndexOf(BuildingFactory.Kinds, kind) >= 0)
                _buildings.Add(piece);
        }
    }

    // ---------------------------------------------------------------- props

    /// <summary>
    /// Tile props, placed in the gaps between buildings and units so they read at the same scale:
    /// a well in the meadow under the Keep's south wall, a campfire in the open south-east corner of the west grove,
    /// a market stall in the south-east grove, and boundary banners on the meadow's south corners.
    /// </summary>
    private void BuildProps()
    {
        var props = new Node3D { Name = "Props" };
        AddChild(props);

        void Put(string kind, Vector3 at, float yawDeg, string name = null)
        {
            var p = PropFactory.Create(kind);
            if (name != null) p.Name = name;
            p.Position = at;
            p.RotationDegrees = new Vector3(0f, yawDeg, 0f);
            props.AddChild(p);
            _ambient.Register(p);
        }

        Put("Well", new Vector3(-0.56f, 0f, 1.33f), 15f);
        Put("Campfire", new Vector3(-1.42f, 0f, 0.66f), 180f);
        Put("MarketStall", new Vector3(2.58f, 0f, 1.98f), -20f);
        Put("BoundaryBanner", new Vector3(-0.92f, 0f, 2.88f), 0f, "BoundaryBannerW");
        Put("BoundaryBanner", new Vector3(0.92f, 0f, 2.88f), 180f, "BoundaryBannerE");
    }

    private void ToggleMotes()
    {
        _motes.Enabled = !_motes.Enabled;
        RefreshUi();
    }

    // ---------------------------------------------------------------- units

    private void SpawnUnits()
    {
        var units = new Node3D { Name = "Units" };
        AddChild(units);

        Unit Place(string kind, Vector3 at, float yawDeg)
        {
            var u = UnitFactory.Create(kind);
            u.Position = at;
            u.RotationDegrees = new Vector3(0f, yawDeg, 0f);
            units.AddChild(u);
            u.Player?.Advance(_units.Count * 0.53);
            _units.Add(u);
            return u;
        }

        // Spearmen guard the Keep gate, an archer on the south wall walk, another in the meadow.
        Place("Spearman", new Vector3(-0.31f, 0f, 0.86f), 0f);
        Place("Spearman", new Vector3(0.31f, 0f, 0.86f), 0f);
        Place("Archer", new Vector3(-0.36f, 0.35f, 0.63f), 0f);
        Place("Archer", new Vector3(-0.42f, 0f, 2.45f), 35f);
        // A militiaman waits at the cottage door; another patrols between the Farm and the Keep.
        Place("Militia", new Vector3(0.24f, 0f, -1.5f), 15f);
        var patroller = Place("Militia", new Vector3(-2.7f, 0f, -1.0f), 90f);
        units.AddChild(new Patrol { Name = "Patrol", Unit = patroller, A = new Vector3(-2.7f, 0f, -1.0f), B = new Vector3(-1.25f, 0f, -1.0f) });

        // Added for scale: two skirmishers in the meadow (one pacing), a knight riding the south edge,
        // and a catapult in the south-west grove aimed north across it.
        Place("Skirmisher", new Vector3(0.62f, 0f, 2.55f), -25f);
        var skirm = Place("Skirmisher", new Vector3(-0.85f, 0f, 1.75f), 90f);
        units.AddChild(new Patrol { Name = "SkirmisherPatrol", Unit = skirm, A = new Vector3(-0.85f, 0f, 1.75f), B = new Vector3(-0.25f, 0f, 1.75f), Pause = 2.2f });
        var knight = Place("Knight", new Vector3(1.35f, 0f, 2.75f), 90f);
        units.AddChild(new Patrol { Name = "KnightPatrol", Unit = knight, A = new Vector3(1.35f, 0f, 2.75f), B = new Vector3(2.35f, 0f, 2.75f), Pause = 2.5f });
        Place("Catapult", new Vector3(-1.4f, 0f, 2.05f), 180f);

        // The scout rides a loop of routes around the board, posting at each stop.
        var scout = Place("Scout", new Vector3(0f, 0f, 2.7f), 180f);
        _march = new MarchPath { Name = "MarchPath", Unit = scout };
        _march.Routes.Add(new("Keep gate", new[] { new Vector3(0f, 0f, 2.0f), new Vector3(0f, 0f, 1.25f) }));
        _march.Routes.Add(new("Quarry", new[] { new Vector3(0.9f, 0f, 1.1f), new Vector3(1.6f, 0f, 0.85f), new Vector3(2.0f, 0f, 0.7f) }));
        _march.Routes.Add(new("Lumber camp", new[] { new Vector3(1.05f, 0f, 0.5f), new Vector3(1.05f, 0f, -0.9f), new Vector3(1.4f, 0f, -1.2f), new Vector3(2.0f, 0f, -1.15f) }));
        _march.Routes.Add(new("Meadow", new[] { new Vector3(1.05f, 0f, -0.9f), new Vector3(1.05f, 0f, 0.9f), new Vector3(0.5f, 0f, 1.6f), new Vector3(0f, 0f, 2.7f) }));
        AddChild(_march);
    }

    // ---------------------------------------------------------------- wear selection

    private static readonly (int Row, int Col)[] BuildingTiles = { (0, 0), (0, 1), (0, 2), (1, 2), (1, 1) }; // matches Kinds order

    private void BuildSelectionRing()
    {
        _selectRing = new Node3D { Name = "SelectRing" };
        AddChild(_selectRing);
        var mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = new Color(1f, 0.85f, 0.35f, 0.75f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        };
        // Four thin bars hugging the tile edge.
        foreach (var (size, pos) in new[]
                 {
                     (new Vector3(1.9f, 0.02f, 0.04f), new Vector3(0f, 0.01f, -0.95f)),
                     (new Vector3(1.9f, 0.02f, 0.04f), new Vector3(0f, 0.01f, 0.95f)),
                     (new Vector3(0.04f, 0.02f, 1.9f), new Vector3(-0.95f, 0.01f, 0f)),
                     (new Vector3(0.04f, 0.02f, 1.9f), new Vector3(0.95f, 0.01f, 0f)),
                 })
            _selectRing.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = mat }, Position = pos, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        MoveSelectRing();
    }

    private Node3D SelectedBuilding => _buildings.FirstOrDefault(b => b.Name == BuildingFactory.Kinds[_selected]);

    private void SelectNext(int dir)
    {
        _selected = Mathf.PosMod(_selected + dir, BuildingFactory.Kinds.Length);
        MoveSelectRing();
        RefreshUi();
    }

    private void MoveSelectRing()
    {
        var (row, col) = BuildingTiles[_selected];
        _selectRing.Position = TileCenter(row, col);
    }

    private void CycleWearSelected()
    {
        var b = SelectedBuilding;
        if (b == null) return;
        Wear.Apply(b, Wear.Next(Wear.Get(b)));
        RefreshUi();
    }

    private void CycleWearAll()
    {
        var next = Wear.Next(Wear.Get(SelectedBuilding ?? _buildings[0]));
        foreach (var b in _buildings) Wear.Apply(b, next);
        RefreshUi();
    }

    // ---------------------------------------------------------------- combat

    private void ToggleReady()
    {
        _combatReady = !_combatReady;
        foreach (var u in _units) u.SetReady(_combatReady);
        RefreshUi();
    }

    /// <summary>Every unit attacks once, slightly out of step: melee hits spark, ranged units loose a shot.</summary>
    private void Clash()
    {
        foreach (var u in _units)
        {
            var unit = u;
            GetTree().CreateTimer(_rng.RandfRange(0f, 0.35f)).Timeout += () =>
            {
                if (IsInstanceValid(unit)) unit.Attack();
            };
        }
    }

    private void CycleUnitWear()
    {
        _unitWear = Wear.Next(_unitWear);
        foreach (var u in _units) Wear.Apply(u, _unitWear);
        RefreshUi();
    }

    // ---------------------------------------------------------------- world events

    /// <summary>Bounds of a building's visible, non-fx meshes in its own space.</summary>
    private static Aabb LocalBounds(Node3D building)
    {
        var inv = building.GlobalTransform.AffineInverse();
        Aabb? box = null;
        void Visit(Node n)
        {
            foreach (var c in n.GetChildren())
            {
                if (c is not Node3D n3 || n3.HasMeta("fx") || !n3.Visible) continue;
                if (c is MeshInstance3D mi && mi.Mesh != null)
                {
                    var b = inv * mi.GlobalTransform * mi.GetAabb();
                    box = box?.Merge(b) ?? b;
                }
                Visit(c);
            }
        }
        Visit(building);
        return box ?? new Aabb(Vector3.Zero, Vector3.One);
    }

    private void ToggleFire()
    {
        var b = SelectedBuilding;
        if (b == null) return;
        if (_fires.Remove(b, out var fire))
        {
            fire.End();
        }
        else
        {
            var box = LocalBounds(b);
            var c = box.GetCenter();
            // On the upper roof line, pulled toward the middle so it reads from every facing.
            fire = new FireEvent
            {
                Name = "Fire",
                Size = b.Name == "Keep" ? 1.3f : 1f,
                Position = new Vector3(c.X * 0.5f, box.End.Y * 0.62f, c.Z * 0.5f + 0.1f),
            };
            b.AddChild(fire);
            _fires[b] = fire;
        }
        RefreshUi();
    }

    private void ClearFires()
    {
        foreach (var f in _fires.Values)
            if (IsInstanceValid(f)) f.End();
        _fires.Clear();
        RefreshUi();
    }

    private void ToggleTileOmen()
    {
        var b = SelectedBuilding;
        if (b == null) return;
        if (_tileOmens.Remove(b, out var omen))
        {
            omen.End();
        }
        else
        {
            float h = LocalBounds(b).End.Y + 0.35f;
            var (row, col) = BuildingTiles[_selected];
            omen = new OmenEvent { Name = $"Omen_{b.Name}", Height = h, Position = TileCenter(row, col) + new Vector3(0f, h, 0f) };
            AddChild(omen);
            _tileOmens[b] = omen;
        }
        RefreshUi();
    }

    /// <summary>Moves the unit omen to the next unit; after the last unit it goes away.</summary>
    private void NextUnitOmen()
    {
        if (_unitOmen != null && IsInstanceValid(_unitOmen)) _unitOmen.End();
        _unitOmen = null;
        _omenUnit++;
        if (_omenUnit >= _units.Count)
        {
            _omenUnit = -1;
        }
        else
        {
            var u = _units[_omenUnit];
            float h = u.Kind is "Scout" or "Knight" ? 0.65f : u.Kind == "Catapult" ? 0.54f : 0.48f;
            _unitOmen = new OmenEvent { Name = "UnitOmen", Height = h + u.Position.Y, RadiusScale = 0.68f, Position = new Vector3(0f, h, 0f) };
            u.AddChild(_unitOmen);
        }
        RefreshUi();
    }

    // ---------------------------------------------------------------- UI

    private void BuildUi()
    {
        var layer = _ui = new CanvasLayer { Name = "UI" };
        AddChild(layer);

        var panel = new PanelContainer { Position = new Vector2(12f, 12f) };
        layer.AddChild(panel);

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 5);
        panel.AddChild(box);

        box.AddChild(new Label { Text = "Second Crown — building & unit prototypes" });
        // Time of day on one row: phase step, play / pause, quick day-night flip.
        var timeRow = new HBoxContainer();
        box.AddChild(timeRow);
        _phaseButton = AddButton(timeRow, () => _sky.StepPhase(1));
        _playButton = AddButton(timeRow, () => _sky.TogglePlay());
        _dayNightButton = AddButton(timeRow, () => _sky.ToggleDayNight());
        var weatherRow = new HBoxContainer();
        box.AddChild(weatherRow);
        _weatherButton = AddButton(weatherRow, () => _sky.CycleWeather());
        _motesButton = AddButton(weatherRow, ToggleMotes);
        AddButton(box, () => SelectNext(1)).Text = "Select next building  [Tab]";
        _wearButton = AddButton(box, CycleWearSelected);
        _wearAllButton = AddButton(box, CycleWearAll);
        AddButton(box, () => _march.MarchNext()).Text = "March scout to next stop  [M]";
        _readyButton = AddButton(box, ToggleReady);
        AddButton(box, Clash).Text = "Clash: every unit attacks  [C]";
        _unitWearButton = AddButton(box, CycleUnitWear);
        _fireButton = AddButton(box, ToggleFire);
        _omenButton = AddButton(box, ToggleTileOmen);
        _unitOmenButton = AddButton(box, NextUnitOmen);
        AddButton(box, ExportGltf).Text = "Export buildings glTF  [F9]";
        AddButton(box, ExportUnits).Text = "Export units glTF  [F8]";
        AddButton(box, SaveScreenshot).Text = "Save PNG  [F10]";
        box.AddChild(new Label
        {
            Text = "Q / E rotate 90°   Wheel zoom   P ortho / persp\n1 2 3 weather   Shift+T previous time of day\nShift+Tab select previous   Shift+F put out all fires\nSpace pause building animations",
            Modulate = new Color(1f, 1f, 1f, 0.75f),
        });

        _marchStatus = new Label { Modulate = new Color(1f, 0.92f, 0.7f) };
        box.AddChild(_marchStatus);
        _status = new Label { Modulate = new Color(1f, 1f, 1f, 0.75f) };
        box.AddChild(_status);
    }

    private static Button AddButton(Container parent, System.Action onPressed)
    {
        // FocusMode None keeps keyboard shortcuts (incl. Tab) working after a click.
        var b = new Button { FocusMode = Control.FocusModeEnum.None, Alignment = HorizontalAlignment.Left };
        b.Pressed += onPressed;
        parent.AddChild(b);
        return b;
    }

    private void RefreshUi()
    {
        if (_dayNightButton == null) return;
        _phaseButton.Text = $"Time: {_sky.Phase} — next  [T]";
        _playButton.Text = _sky.Playing ? "Pause cycle  [Y]" : "Play cycle  [Y]";
        _dayNightButton.Text = _sky.IsNight ? "Day  [N]" : "Night  [N]";
        _motesButton.Text = $"Fireflies & leaves: {(_motes.Enabled ? "on" : "off")}  [L]";
        string walk = _sky.Weather switch { Weather.Snow => " (units slowed)", Weather.Rain => " (units slowed a bit)", _ => "" };
        _weatherButton.Text = $"Weather: {_sky.Weather}{walk} — cycle  [W]";
        var sel = SelectedBuilding;
        string selName = BuildingFactory.Kinds[_selected];
        _wearButton.Text = $"{selName}: {(sel == null ? "-" : Wear.Get(sel).ToString().ToLower())} — cycle wear  [G]";
        _wearAllButton.Text = "Cycle wear on all buildings  [Shift+G]";
        _readyButton.Text = $"Combat stance: {(_combatReady ? "ready" : "at ease")} — toggle  [R]";
        _unitWearButton.Text = $"Units: {_unitWear.ToString().ToLower()} — cycle unit wear  [U]";
        bool burning = sel != null && _fires.ContainsKey(sel);
        _fireButton.Text = $"{(burning ? "Put out" : "Set")} fire on {selName}  [F]{(_fires.Count > 0 ? $"  ({_fires.Count} burning)" : "")}";
        bool omened = sel != null && _tileOmens.ContainsKey(sel);
        _omenButton.Text = $"{(omened ? "Clear" : "Show")} omen over {selName}  [O]";
        _unitOmenButton.Text = _omenUnit >= 0 && _omenUnit < _units.Count
            ? $"Omen on {_units[_omenUnit].Kind} ({_omenUnit + 1}/{_units.Count}) — next  [Shift+O]"
            : "Omen over a unit — next  [Shift+O]";
        if (_march != null)
            _marchStatus.Text = $"Scout: {_march.Current}{(string.IsNullOrEmpty(_march.Destination) ? "" : $" → {_march.Destination}")}" +
                                (_ambient.Paused ? "\nBuilding animations paused" : "");
        if (string.IsNullOrEmpty(_status.Text) || _status.Text.StartsWith("View:"))
            _status.Text = $"View: {(_camera.IsOrthographic ? "orthographic" : "low perspective")}";
    }

    // ---------------------------------------------------------------- export

    private static string ExportDir()
    {
        // res:// is writable when run from the editor; exported builds fall back to user://.
        string dir = OS.HasFeature("editor") ? "res://exports" : "user://exports";
        string abs = ProjectSettings.GlobalizePath(dir);
        DirAccess.MakeDirRecursiveAbsolute(abs);
        return abs;
    }

    /// <summary>
    /// Writes one .glb per building with base (clear-weather) colours, in its current wear stage
    /// (Farm.glb, Farm_worn.glb, Farm_damaged.glb). Weather props, particles and hidden parts are
    /// stripped and animated parts go back to their rest pose. The grime overlay is not exported.
    /// </summary>
    private void ExportGltf()
    {
        string dir = ExportDir();
        Palette.ApplyWeather(Weather.Clear);
        int written = 0;
        foreach (var building in _buildings)
        {
            var stage = Wear.Get(building);
            string suffix = stage == WearStage.Clean ? "" : $"_{stage.ToString().ToLower()}";
            var copy = (Node3D)building.Duplicate();
            if (WriteGlb(copy, $"{dir}/{building.Name}{suffix}.glb")) written++;
        }
        _sky.ReapplyMaterials();
        _status.Text = $"Exported {written}/{_buildings.Count} building .glb to\n{dir}";
        GD.Print(_status.Text);
    }

    /// <summary>
    /// Writes one .glb per unit kind (Militia.glb ... Catapult.glb) with its "idle", "walk", "ready" and
    /// "attack" animations, in the current unit wear stage (Knight_worn.glb, Knight_damaged.glb).
    /// </summary>
    private void ExportUnits()
    {
        string dir = ExportDir();
        Palette.ApplyWeather(Weather.Clear);
        string stage = _unitWear.ToString().ToLower();
        string suffix = _unitWear == WearStage.Clean ? "" : $"_{stage}";
        int written = 0;
        foreach (var kind in UnitFactory.Kinds)
        {
            var unit = UnitFactory.Create(kind);
            Wear.Apply(unit, _unitWear);
            if (WriteGlb(unit, $"{dir}/{kind}{suffix}.glb")) written++;
        }
        _sky.ReapplyMaterials();
        _status.Text = $"Exported {written}/{UnitFactory.Kinds.Length} unit .glb ({stage}; idle, walk, ready, attack) to\n{dir}";
        GD.Print(_status.Text);
    }

    private bool WriteGlb(Node3D node, string path)
    {
        node.Transform = Transform3D.Identity;
        _exportHolder.AddChild(node);
        StripForExport(node);
        var doc = new GltfDocument();
        var state = new GltfState();
        bool ok = doc.AppendFromScene(node, state) == Error.Ok && doc.WriteToFilesystem(state, path) == Error.Ok;
        _exportHolder.RemoveChild(node);
        node.Free();
        return ok;
    }

    private static void StripForExport(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is Node3D n && (n.HasMeta("fx") || !n.Visible))
            {
                node.RemoveChild(n);
                n.Free();
                continue;
            }
            if (child is MeshInstance3D mi) mi.MaterialOverlay = null;
            if (child is Node3D r && r.HasMeta("rest")) r.Transform = r.GetMeta("rest").AsTransform3D();
            StripForExport(child);
        }
    }

    /// <summary>Saves the current view as a PNG with the control panel and selection outline hidden.</summary>
    private async void SaveScreenshot()
    {
        string stamp = Time.GetDatetimeStringFromSystem().Replace(":", "-");
        string path = $"{ExportDir()}/board_{stamp}.png";
        _ui.Visible = false;
        _selectRing.Visible = false;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var err = GetViewport().GetTexture().GetImage().SavePng(path);
        _ui.Visible = true;
        _selectRing.Visible = true;
        _status.Text = err == Error.Ok ? $"Saved {path}" : $"PNG save failed: {err}";
        GD.Print(_status.Text);
    }
}
