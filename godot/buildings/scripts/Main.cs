using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Entry point. Builds a 6x6 tile board with every building type from the live game (walls and a gate on the rim),
/// units for scale,
/// a marching scout, combat poses and clash effects, fire / omen world events, tile props (well, market stall,
/// campfire, boundary banners), a dawn → day → dusk → night cycle, fireflies / leaves, an isometric camera,
/// the sky/weather controller, a short skirmish encounter (K), unit selection (V / click), and the board interface
/// (<see cref="GameHud"/>: top status strip, tabbed command dock, key help) plus two info cards (selection, encounter).
/// F5 / F6 save and load the board (MainSave.cs). The player's name, colour and presence marker live in MainPlayer.cs.
/// Opened from the main menu (scenes/menu.tscn); the Menu button goes back.
/// Everything is built in code so the .tscn stays tiny and merge-friendly.
/// </summary>
public partial class Main : Node3D
{
    public const float TileSize = 2f;

    // Row-major 6x6 layout, north (row 0) to south. Grove / Meadow / Field are scenery and are not exported.
    // The Keep sits at row 2, col 2, which is the world origin; the board centre is (1, 0, 1).
    // Walls and the Gate hold the north and west rim (the far side from the default camera, so they never hide the board).
    public const int Rows = 6, Cols = 6;
    private const int OriginRow = 2, OriginCol = 2;
    public static readonly Vector3 BoardCenter = new(1f, 0f, 1f);
    private static readonly string[,] Layout =
    {
        { "WallsCorner", "Walls", "Walls",   "Walls",        "Walls",         "Watchtower" },
        { "Gate",      "Chapel", "Cottage", "Academy",      "Mint",          "LumberCamp" },
        { "Walls",     "Grove",  "Keep",    "Barracks",     "Market",        "Sawmill"    },
        { "Infirmary", "Grove",  "Meadow",  "Field",        "Field",         "Quarry"     },
        { "Granary",   "Farm",   "Stables", "ArcheryRange", "SiegeWorkshop", "MasonYard"  },
        { "Grove",     "Meadow", "Grove",   "Field",        "Grove",         "GoldMine"   },
    };

    /// <summary>Rim pieces on the west edge turn so their wall runs along the board edge (their gate faces out).</summary>
    private static readonly Dictionary<(int, int), float> TileYaw = new() { [(1, 0)] = 90f, [(2, 0)] = 90f };

    /// <summary>One building on the board (Walls appear several times; each segment has its own wear and events).</summary>
    private readonly record struct Placed(Node3D Node, int Row, int Col);

    private readonly List<Node3D> _buildings = new();
    private readonly List<Placed> _placed = new();
    private readonly List<Unit> _units = new();
    private SkyController _sky;
    private IsoCamera _camera;
    private Ambient _ambient;
    private MarchPath _march;
    private AmbientMotes _motes;
    private Node3D _selectRing;
    private Node3D _exportHolder;
    private int _selected; // index into _placed (set to the Keep in BuildBoard)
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
    private Button _phaseButton, _playButton, _motesButton, _pauseButton, _viewButton;
    private Button _encounterButton;
    private Button[] _weatherButtons;
    private CanvasLayer _ui;
    private GameHud _hud; // top strip + command dock (H hides the dock) + key help (F1)

    // Encounter (K) and the selection / encounter info panels.
    private Encounter _encounter;
    private int _encounterCount;
    private bool _unitSelected;          // the selection panel shows a unit (V / click) instead of the Tab building
    private Unit _selUnit;
    private int _selUnitIndex = -1;
    private Node3D _unitMarker;
    private HudPanel _selectionPanel, _encounterPanel;
    private float _hudTimer;
    private bool _leaving;

    // Living board (Life tab): ambient walkers, building activity events, market hours.
    private readonly List<LoopWalk> _walkers = new();
    private bool _walkersOn = true;
    private enum MarketMode { Auto, Open, Closed }
    private MarketMode _marketMode = MarketMode.Auto;
    private bool? _marketOpenShown;
    private Button _walkersButton, _bellButton, _sawmillButton, _bustleButton, _marketButton, _focusButton;

    // Selection highlight and focus (Z): pulsing tile ring + fill, a floating gold marker over the selection.
    private StandardMaterial3D _selectMat, _tileFillMat, _focusMarkerMat, _unitMarkerMat;
    private MeshInstance3D _tileFill;
    private Node3D _focusMarker;
    private float _markerHeight = 1f;
    private float _selectFlash;          // 1 right after a new selection, fades to 0 (marker drops in, ring flares)
    private Unit _follow;                // Z on a unit: the camera keeps it centred until you pan, press Home or reselect
    private bool _wasCameraFocused;
    private readonly Dictionary<Unit, string> _unitRole = new();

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
        SpawnWalkers();
        BuildUnitMarker();
        BuildSelectionRing();

        _exportHolder = new Node3D { Name = "ExportHolder" };
        AddChild(_exportHolder);

        _camera = new IsoCamera { Name = "IsoCamera" };
        AddChild(_camera);

        InitPlayer();
        BuildUi();
        _lastWeather = _sky.Weather;
        WeatherFx.Apply(GetTree(), _sky.Weather, instant: true);
        _sky.Changed += OnSkyChanged;
        _march.Changed += RefreshUi;
        RefreshUi();
        InitLogin();
        InitHero();

        var args = OS.GetCmdlineUserArgs();
        // Batch mode: `Godot --path godot/buildings -- --export` writes every building and every unit
        // in all three wear stages, then quits.
        if (args.Contains("--export"))
            CallDeferred(MethodName.BatchExport);
        // `Godot --path godot/buildings -- --shots` saves one PNG per time of day (dawn, day, dusk, night), then quits.
        else if (args.Contains("--shots"))
            CallDeferred(MethodName.BatchShots);
        // `Godot --path godot/buildings -- --skirmish` plays two encounters (clear day, snowy night) and saves
        // skirmish_*.png with the panels showing, then quits.
        else if (args.Contains("--skirmish"))
            CallDeferred(MethodName.BatchSkirmish);
        // `Godot --path godot/buildings -- --gallery` saves a close-up of every building kind in each wear stage and a
        // line-up of every unit kind (at ease, ready, mid-attack) as gallery_*.png, then quits.
        else if (args.Contains("--gallery"))
            CallDeferred(MethodName.BatchGallery);
        // `-- --ui` (started from the menu, which saves ui_menu.png / ui_gallery_*.png first) saves the board
        // interface at day and at night with a skirmish and the key help open, then quits.
        else if (args.Contains("--ui"))
            CallDeferred(MethodName.BatchUi);
        // `-- --build` shows build mode: ghost on a free / blocked tile, construction, finished building; then quits.
        else if (args.Contains("--build"))
            CallDeferred(MethodName.BatchBuild);
        // `-- --train` shows train mode: unit ghost on a free / blocked tile, training, trained unit; checks the keys; quits.
        else if (args.Contains("--train"))
            CallDeferred(MethodName.BatchTrain);
        // `-- --stores` checks the store strip, building actions and the bridge export, saves stores_*.png; quits.
        else if (args.Contains("--stores"))
            CallDeferred(MethodName.BatchStores);
        // `-- --save` round-trips the board through user://board_save_check.json and checks play after a load; quits.
        else if (args.Contains("--save"))
            CallDeferred(MethodName.BatchSave);
        // `-- --player` checks the player identity, the presence marker and every shortcut's routing; quits.
        else if (args.Contains("--player"))
            CallDeferred(MethodName.BatchPlayer);
        // `-- --shared` checks the shared clock, the players list, the dock staying off the board and every shortcut; quits.
        else if (args.Contains("--shared"))
            CallDeferred(MethodName.BatchShared);
        // `-- --login` checks the Sign in panel, Discord placeholder, the locked staff tools and the server hooks; quits.
        else if (args.Contains("--login"))
            CallDeferred(MethodName.BatchLogin);
        // `-- --hero` checks the Hero tab, live ticks, save / load and the offline summary against the pure core; quits.
        else if (args.Contains("--hero"))
            CallDeferred(MethodName.BatchHero);
        // `-- --gear` checks gear sets, sidegrades and the mastery pool on Skills & gear against the pure core; quits.
        else if (args.Contains("--gear"))
            CallDeferred(MethodName.BatchGear);
        // `-- --guild` checks the guild kingdom, its modifiers on the hero, the guild hold and read-only visits; quits.
        else if (args.Contains("--guild"))
            CallDeferred(MethodName.BatchGuild);
        // `-- --raid` checks asynchronous PvP raids (declare, march, service resolution, replay, loot once); quits.
        else if (args.Contains("--raid"))
            CallDeferred(MethodName.BatchRaid);
        // `-- --research` checks research trees (start paid on confirmation, service clock, claim then bonus); quits.
        else if (args.Contains("--research"))
            CallDeferred(MethodName.BatchResearch);
        // `-- --bridge` (or `-- --bridge=Farm`) writes one building to exports/bridge/<Kind>.glb + .json, then quits.
        else if (args.Any(a => a.StartsWith("--bridge")))
            CallDeferred(MethodName.BatchBridge);
        else
        {
            var veil = UiTheme.FadeVeil(_hud.Root, 1f);
            var fade = CreateTween();
            fade.TweenProperty(veil, "color:a", 0f, 0.24);
            fade.TweenCallback(Callable.From(veil.QueueFree));
        }
    }

    private async void BatchUi()
    {
        string dir = ExportDir();
        async Task Frames(int n)
        {
            for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Seconds(float s) // frame rate can be uncapped in batch runs: wait real time
        {
            for (float t = 0f; t < s; t += (float)GetProcessDeltaTime()) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/ui_{name}.png";
            GetViewport().GetTexture().GetImage().SavePng(path);
            GD.Print($"Saved {path}");
        }
        _sky.JumpTo(DayPhase.Day);
        await Frames(60);
        await Shot("board_day");
        // Living board: Life tab open, the Chapel selected and ringing, camera focused on it.
        _hud.ShowTab(3);
        _selected = _placed.FindIndex(p => p.Node.Name == "Chapel");
        _unitSelected = false;
        MoveSelectRing();
        RingBell();
        FocusSelection();
        await Seconds(1.5f);
        await Shot("board_life_focus");
        SelectUnit(_walkers[^1].Unit);
        FocusSelection();
        await Seconds(2f);
        await Shot("board_life_walker");
        _camera.ResetView();
        _hud.ShowTab(2);
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        ToggleEncounter();
        await Frames(240);
        SelectUnit(_encounter.Combatants[0].Unit);
        await Frames(20);
        await Shot("board_night_skirmish");
        _hud.ToggleHelp();
        await Frames(5);
        await Shot("board_keys");
        GetTree().Quit();
    }

    /// <summary>Back to the title screen (the Menu button on the top strip).</summary>
    private async void GoToMenu()
    {
        if (_leaving) return;
        _leaving = true;
        SaveHeroOnLeave();
        SaveGuildOnLeave();
        var veil = UiTheme.FadeVeil(_hud.Root, 0f);
        var fade = CreateTween();
        fade.TweenProperty(veil, "color:a", 1f, 0.16);
        await ToSignal(fade, Tween.SignalName.Finished);
        GetTree().ChangeSceneToFile(MainMenu.MenuScene);
    }

    private async void BatchGallery()
    {
        _ui.Visible = false;
        _selectRing.Visible = false;
        _unitMarker.Visible = false;
        _focusMarker.Visible = false;
        foreach (var w in _walkers) w.Active = false; // close-ups show the buildings alone
        string dir = ExportDir();
        async Task Frames(int n)
        {
            for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/gallery_{name}.png";
            GetViewport().GetTexture().GetImage().SavePng(path);
            GD.Print($"Saved {path}");
        }

        // Buildings: one close-up per kind and wear stage (the plain wall segment, not the corner piece).
        var seen = new HashSet<string>();
        foreach (var p in _placed)
        {
            if (p.Node.HasMeta("variant") || !seen.Add(p.Node.Name)) continue;
            _camera.Target = TileCenter(p.Row, p.Col) + new Vector3(0f, 0.35f, 0f);
            _camera.Size = 3.1f;
            _camera.Refresh();
            foreach (var stage in new[] { WearStage.Clean, WearStage.Worn, WearStage.Damaged })
            {
                Wear.Apply(p.Node, stage);
                await Frames(12);
                await Shot($"{p.Node.Name}_{stage.ToString().ToLower()}");
            }
            Wear.Apply(p.Node, WearStage.Clean);
        }

        // Units: every kind in a row on the open field, shot at ease, in the ready stance and mid-attack.
        var lineup = new Node3D { Name = "Lineup" };
        AddChild(lineup);
        var kinds = UnitFactory.Kinds;
        var row = new List<Unit>();
        const int perGroup = 5;
        for (int i = 0; i < kinds.Length; i++)
        {
            var u = UnitFactory.Create(kinds[i]);
            int grp = i / perGroup, k = i % perGroup;
            // Groups sit in the two field tiles, one group per corner of the field, so close-ups don't overlap.
            u.Position = new Vector3(1.4f + (grp % 2) * 2.2f + k * 0.36f, 0f, grp < 2 ? 1.5f : 2.55f);
            lineup.AddChild(u);
            WeatherFx.ApplyTo(u);
            row.Add(u);
        }
        await Frames(10);
        foreach (var (state, act) in new[] { ("idle", 0), ("ready", 1), ("attack", 2) })
        {
            if (act == 1) foreach (var u in row) u.SetReady(true);
            if (act == 2)
            {
                foreach (var u in row) u.Attack();
                await Frames(14); // around the strike frame of most clips
            }
            else await Frames(30);
            for (int grp = 0; grp * perGroup < row.Count; grp++)
            {
                if (act == 2 && grp > 0)
                {
                    foreach (var u in row) u.Attack();
                    await Frames(14);
                }
                var first = row[grp * perGroup].Position;
                _camera.Target = first + new Vector3(0.72f, 0.18f, 0f);
                _camera.Size = 1.35f;
                _camera.Refresh();
                await Frames(1);
                await Shot($"units{grp + 1}_{state}");
                if (act == 2) await Frames(70);
            }
        }
        lineup.QueueFree();
        GetTree().Quit();
    }

    private async void BatchSkirmish()
    {
        string dir = ExportDir();
        async Task Frames(int n)
        {
            for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/skirmish_{name}.png";
            GetViewport().GetTexture().GetImage().SavePng(path);
            GD.Print($"Saved {path}");
        }
        foreach (var (phase, weather, tag) in new[] { (DayPhase.Day, Weather.Clear, "day"), (DayPhase.Night, Weather.Snow, "night_snow") })
        {
            _sky.JumpTo(phase);
            _sky.SetWeather(weather);
            await Frames(60);
            ToggleEncounter();
            await Frames(30);
            SelectUnit(_encounter.Combatants[0].Unit);
            float t = 0f;
            bool midShot = false;
            while (_encounter.State != EncounterState.Over && t < 90f)
            {
                await Frames(1);
                t += (float)GetProcessDeltaTime();
                if (!midShot && _encounter.State == EncounterState.Fighting && _encounter.Exchanges >= 3)
                {
                    midShot = true;
                    // Close-up on the fight, then back to the normal framing.
                    var (target, size) = (_camera.Target, _camera.Size);
                    _camera.Target = new Vector3(2.9f, 0.15f, 2.15f);
                    _camera.Size = 3.6f;
                    _camera.SnapRotate(0);
                    await Frames(2);
                    await Shot($"{tag}_fight");
                    _camera.Target = target;
                    _camera.Size = size;
                    _camera.SnapRotate(0);
                }
            }
            GD.Print($"Encounter #{_encounter.Number} ({tag}): {_encounter.StatusText} in {t:0.0}s");
            await Frames(40);
            await Shot($"{tag}_over");
            ToggleEncounter();
            await Frames(40);
        }
        GetTree().Quit();
    }

    private async void BatchShots()
    {
        _ui.Visible = false;
        _selectRing.Visible = false;
        _unitMarker.Visible = false;
        _focusMarker.Visible = false;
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

    public override void _Input(InputEvent e)
    {
        ReleaseNameFocusOnClick(e);
        if ((_placing || _training) && !_hud.HelpOpen && e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
        {
            if (_placing) StopPlacing();
            if (_training) StopTraining();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            if (TextFieldFocused || LoginOpen) return;
            if (!_staff && IsStaffKey(key.Keycode))
            {
                _staffKeysBlocked++; // testing shortcut: staff only (MainLogin)
                GetViewport().SetInputAsHandled();
                return;
            }
            if (Visiting && !VisitAllowsKey(key.Keycode))
            {
                VisitRefuses(); // a visited hold is read-only: board shortcuts do nothing (MainVisit)
                GetViewport().SetInputAsHandled();
                return;
            }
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
                case Key.Home: _camera.ResetView(); break;
                case Key.H: _hud.ToggleDock(); break;
                case Key.F1: _hud.ToggleHelp(); break;
                case Key.F2: _hud.Players.Toggle(); break;
                case Key.Escape when _hud.HelpOpen: _hud.CloseHelp(); break;
                case Key.Escape when HeroSummaryOpen: CloseHeroSummary(); break;
                case Key.Escape when Visiting: LeaveVisit(); break;
                case Key.Escape when _placing: StopPlacing(); break;
                case Key.Escape when _training: StopTraining(); break;
                case Key.A: TogglePlacing(); break;
                case Key.Bracketleft: CycleBuildKind(-1); break;
                case Key.Bracketright: CycleBuildKind(1); break;
                case Key.I: ToggleTraining(); break;
                case Key.Comma: CycleTrainKind(-1); break;
                case Key.Period: CycleTrainKind(1); break;
                case Key.Backspace when _training: RemoveLastTrained(); break;
                case Key.Backspace: RemoveLastPlaced(); break;
                case Key.Up or Key.Down or Key.Left or Key.Right: break; // held keys pan in _Process
                case Key.Tab: SelectNext(key.ShiftPressed ? -1 : 1); break;
                case Key.Escape when _unitSelected: ClearUnitSelection(); break;
                case Key.G when key.ShiftPressed: CycleWearAll(); break;
                case Key.G: CycleWearSelected(); break;
                case Key.M: _march.MarchNext(); break;
                case Key.R: ToggleReady(); break;
                case Key.C: Clash(); break;
                case Key.U: CycleUnitWear(); break;
                case Key.K: ToggleEncounter(); break;
                case Key.V: SelectNextUnit(key.ShiftPressed ? -1 : 1); break;
                case Key.F when key.ShiftPressed: ClearFires(); break;
                case Key.F: ToggleFire(); break;
                case Key.O when key.ShiftPressed: NextUnitOmen(); break;
                case Key.O: ToggleTileOmen(); break;
                case Key.Space: _ambient.Paused = !_ambient.Paused; RefreshUi(); break;
                case Key.Z: FocusSelection(); break;
                case Key.X: ToggleWalkers(); break;
                case Key.B: RingBell(); break;
                case Key.J when key.ShiftPressed: BusyHold(); break;
                case Key.J: BustleSelected(); break;
                case Key.Equal or Key.Plus or Key.KpAdd: ChangeAllStores(StoreStep); break;
                case Key.Minus or Key.KpSubtract: ChangeAllStores(-StoreStep); break;
                case Key.Key5: RunBuildingAction(0); break;
                case Key.Key6: RunBuildingAction(1); break;
                case Key.Key7: PressHeroSkill(GameCore.ActiveSkill.QuickStrike); break;
                case Key.Key8: PressHeroSkill(GameCore.ActiveSkill.Guard); break;
                case Key.Key9: PressHeroSkill(GameCore.ActiveSkill.SecondWind); break;
                case Key.Key0: RallyHero(); break;
                case Key.F5: SaveBoard(); break;
                case Key.F6: LoadBoard(); break;
                case Key.F7: ExportBridge(); break;
                case Key.F8: ExportUnits(); break;
                case Key.F9: ExportGltf(); break;
                case Key.F10: SaveScreenshot(); break;
                default: return;
            }
            _keysRouted++;
            GetViewport().SetInputAsHandled();
        }
        else if (LoginOpen) return;
        else if (e is InputEventMouseButton { Pressed: true } mb)
        {
            if (mb.ButtonIndex == MouseButton.WheelUp) _camera.ZoomBy(0.9f);
            else if (mb.ButtonIndex == MouseButton.WheelDown) _camera.ZoomBy(1.1f);
            else if (mb.ButtonIndex == MouseButton.Left && Visiting) VisitPickAt(mb.Position);
            else if (mb.ButtonIndex == MouseButton.Left && _placing) TryPlaceAt(mb.Position);
            else if (mb.ButtonIndex == MouseButton.Left && _training) TryTrainAt(mb.Position);
            else if (mb.ButtonIndex == MouseButton.Left) PickAt(mb.Position);
        }
        else if (e is InputEventMouseMotion motion && (motion.ButtonMask & MouseButtonMask.Middle) != 0)
        {
            // Middle-drag pans: the board follows the mouse (screen-up is foreshortened by the iso pitch).
            float k = _camera.UnitsPerPixel();
            _camera.Pan(new Vector2(-motion.Relative.X, motion.Relative.Y / Mathf.Sin(Mathf.DegToRad(35.264f))), k);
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

    private static Vector3 TileCenter(int row, int col) => new((col - OriginCol) * TileSize, 0f, (row - OriginRow) * TileSize);

    // ---------------------------------------------------------------- board

    private void BuildBoard()
    {
        var board = new Node3D { Name = "Board" };
        AddChild(board);

        board.AddChild(new MeshInstance3D
        {
            Name = "Base",
            Mesh = new BoxMesh { Size = new Vector3(Cols * TileSize + 0.2f, 0.3f, Rows * TileSize + 0.2f), Material = Palette.Get("board") },
            Position = BoardCenter + new Vector3(0f, -0.25f, 0f),
        });

        for (int row = 0; row < Rows; row++)
        for (int col = 0; col < Cols; col++)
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
            if (TileYaw.TryGetValue((row, col), out float yaw)) piece.RotationDegrees = new Vector3(0f, yaw, 0f);
            tile.AddChild(piece);
            if (System.Array.IndexOf(BuildingFactory.Kinds, (string)piece.Name) >= 0)
            {
                _buildings.Add(piece);
                _placed.Add(new Placed(piece, row, col));
                if (kind == "Keep") _selected = _placed.Count - 1;
            }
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
        Put("MarketStall", new Vector3(-2.3f, 0f, 5.9f), 15f); // south meadow, below the Farm (the Market has its own stalls)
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

        Unit Place(string kind, Vector3 at, float yawDeg, string role)
        {
            var u = UnitFactory.Create(kind);
            u.Position = at;
            u.RotationDegrees = new Vector3(0f, yawDeg, 0f);
            units.AddChild(u);
            u.Player?.Advance(_units.Count * 0.53);
            _units.Add(u);
            _unitRole[u] = role;
            return u;
        }

        // Spearmen guard the Keep gate, an archer on the south wall walk, another in the meadow.
        Place("Spearman", new Vector3(-0.31f, 0f, 0.86f), 0f, "guards the Keep gate");
        Place("Spearman", new Vector3(0.31f, 0f, 0.86f), 0f, "guards the Keep gate");
        Place("Archer", new Vector3(-0.36f, 0.35f, 0.63f), 0f, "on the Keep wall walk");
        Place("Archer", new Vector3(-0.42f, 0f, 2.45f), 35f, "watches the meadow");
        // A militiaman waits at the cottage door; another patrols the lane between the Infirmary and the Farm.
        Place("Militia", new Vector3(0.24f, 0f, -1.5f), 15f, "waits at the Cottage door");
        var patroller = Place("Militia", new Vector3(-3.6f, 0f, 3.0f), 90f, "patrols Infirmary ↔ Farm lane");
        units.AddChild(new Patrol { Name = "Patrol", Unit = patroller, A = new Vector3(-3.6f, 0f, 3.0f), B = new Vector3(-1.3f, 0f, 3.0f) });

        // Added for scale: two skirmishers in the meadow (one pacing), a knight riding the lane south of the archery range,
        // and a catapult in the south-west grove aimed north across it.
        Place("Skirmisher", new Vector3(0.62f, 0f, 2.55f), -25f, "stands in the meadow");
        var skirm = Place("Skirmisher", new Vector3(-0.85f, 0f, 1.75f), 90f, "paces below the Keep");
        units.AddChild(new Patrol { Name = "SkirmisherPatrol", Unit = skirm, A = new Vector3(-0.85f, 0f, 1.75f), B = new Vector3(-0.25f, 0f, 1.75f), Pause = 2.2f });
        var knight = Place("Knight", new Vector3(1.4f, 0f, 5.0f), 90f, "rides the south lane");
        units.AddChild(new Patrol { Name = "KnightPatrol", Unit = knight, A = new Vector3(1.4f, 0f, 5.0f), B = new Vector3(3.6f, 0f, 5.0f), Pause = 2.5f });
        Place("Catapult", new Vector3(-1.4f, 0f, 2.05f), 180f, "emplaced in the west grove");

        // New units, each near the building that trains or houses them:
        // a halberdier and a warden inside the west Gate, a banner bearer by the Keep gate, a champion and an ironclad
        // sparring in the Barracks ring, a lancer and a dune lancer in the Stables paddock, a ranger on the archery line,
        // and a horse archer riding the west lane.
        Place("Halberdier", new Vector3(-3.55f, 0f, -2.28f), -90f, "holds the Gate");
        Place("Warden", new Vector3(-3.55f, 0f, -1.72f), -90f, "holds the Gate");
        Place("Banner", new Vector3(0.62f, 0f, 0.92f), 0f, "colour guard at the Keep");
        Place("Champion", new Vector3(2.28f, 0f, 0.56f), 90f, "spars in the Barracks ring");
        Place("Ironclad", new Vector3(2.6f, 0f, 0.56f), -90f, "spars in the Barracks ring");
        Place("Lancer", new Vector3(-0.2f, 0f, 4.55f), 90f, "in the Stables paddock");
        Place("DuneLancer", new Vector3(0.32f, 0f, 4.62f), 200f, "in the Stables paddock");
        Place("Ranger", new Vector3(1.45f, 0f, 4.05f), 90f, "on the archery line");
        var horseArcher = Place("HorseArcher", new Vector3(-3f, 0f, 2.3f), 180f, "rides the west lane");
        units.AddChild(new Patrol { Name = "HorseArcherPatrol", Unit = horseArcher, A = new Vector3(-3f, 0f, 2.3f), B = new Vector3(-3f, 0f, 4.7f), Pause = 2f });

        // The scout rides a loop of routes around the board, posting at each stop. Lanes follow the gaps between tiles.
        var scout = Place("Scout", new Vector3(0f, 0f, 2.7f), 180f, "march");
        _march = new MarchPath { Name = "MarchPath", Unit = scout };
        _march.Routes.Add(new("Keep gate", new[] { new Vector3(0f, 0f, 2.0f), new Vector3(0f, 0f, 1.25f) }));
        _march.Routes.Add(new("Quarry", new[] { new Vector3(0.9f, 0f, 1.0f), new Vector3(3.0f, 0f, 1.0f), new Vector3(4.95f, 0f, 1.0f), new Vector3(4.95f, 0f, 2.4f), new Vector3(5.3f, 0f, 2.65f) }));
        _march.Routes.Add(new("Lumber camp", new[] { new Vector3(4.95f, 0f, 2.4f), new Vector3(4.95f, 0f, 1.0f), new Vector3(4.95f, 0f, -0.95f), new Vector3(5.4f, 0f, -1.2f), new Vector3(6.0f, 0f, -1.15f) }));
        _march.Routes.Add(new("Meadow", new[] { new Vector3(4.95f, 0f, -0.95f), new Vector3(4.95f, 0f, 1.0f), new Vector3(3.0f, 0f, 1.0f), new Vector3(1.05f, 0f, 1.05f), new Vector3(0.5f, 0f, 1.6f), new Vector3(0f, 0f, 2.7f) }));
        AddChild(_march);
    }

    // ---------------------------------------------------------------- living board (Life tab)

    private Node3D Building(string kind) => _placed.FirstOrDefault(p => p.Node.Name == kind).Node;

    private bool IsDamaged(string kind) => Building(kind) is Node3D b && Wear.Get(b) == WearStage.Damaged;

    /// <summary>
    /// Ambient walkers on fixed loops along the lanes (no randomness): a villager carrying water between the Well, the
    /// Farm and the market stall; a guard walking the inside of the west Gate between the north and west walls; a porter
    /// between the Cottage and the Market; a woodcutter bringing logs from the Lumber Camp to the Sawmill (each delivery
    /// makes the Sawmill busy for a few seconds). X hides / shows them. They are not part of R / C / skirmish.
    /// </summary>
    private void SpawnWalkers()
    {
        var life = new Node3D { Name = "Life" };
        AddChild(life);

        LoopWalk Walker(string kind, string route, params LoopWalk.Point[] pts)
        {
            var u = UnitFactory.CreateLife(kind) ?? UnitFactory.Create(kind);
            u.Name = $"Walker{kind}";
            life.AddChild(u);
            u.Player?.Advance(_walkers.Count * 0.41);
            var w = new LoopWalk { Name = $"Walk{kind}", Unit = u, Route = route };
            w.Points.AddRange(pts);
            w.Arrived += OnWalkerArrived;
            life.AddChild(w);
            _walkers.Add(w);
            return w;
        }
        static LoopWalk.Point P(float x, float z) => new(new Vector3(x, 0f, z));
        static LoopWalk.Point S(float x, float z, string stop, float pause, float lookX, float lookZ) =>
            new(new Vector3(x, 0f, z), stop, pause, new Vector3(lookX, 0f, lookZ));

        var villager = Walker("Villager", "Well ↔ Farm ↔ market stall",
            S(-0.82f, 1.16f, "the Well", 3f, -0.56f, 1.33f),
            P(-1.05f, 1.3f), P(-1.05f, 5.0f),
            S(-1.75f, 5.02f, "the Farm", 2.5f, -2f, 4.2f),
            P(-1.6f, 6.2f),
            S(-2.2f, 6.24f, "the market stall", 2.5f, -2.3f, 5.9f),
            P(-1.6f, 6.2f), P(-1.05f, 5.0f), P(-1.05f, 1.3f));
        villager.SnowScale = 0.72f;
        villager.HaltReason = () => IsDamaged("Farm") ? "halted (Farm damaged)" : null;

        var guard = Walker("Spearman", "Gate watch: north wall ↔ west wall",
            S(-3.1f, -2.0f, "the Gate", 2.5f, -4f, -2f),
            S(-3.05f, -3.12f, "the north wall", 1.6f, -3.05f, -4f),
            P(-3.05f, -2.0f),
            S(-3.05f, 0.85f, "the west wall", 1.6f, -4f, 0.85f));
        guard.HaltReadyStance = true;
        guard.HaltReason = () => IsDamaged("Gate") ? "on alert (Gate damaged)" : null;

        LoopWalk porter = null;
        porter = Walker("Porter", "Cottage ↔ Market",
            S(0.55f, -1.15f, "the Cottage", 2.5f, 0.3f, -1.6f),
            P(0.6f, -1.0f), P(3.0f, -1.0f), P(3.15f, -0.25f),
            S(3.6f, -0.22f, "the Market", 3f, 3.65f, -0.6f),
            P(3.15f, -0.25f), P(3.0f, -1.0f), P(0.6f, -1.0f));
        porter.SnowScale = 0.72f;
        porter.HaltReason = () => IsDamaged("Market") ? "halted (Market damaged)"
            : IsDamaged("Cottage") ? "halted (Cottage damaged)"
            : !MarketOpenNow && porter.CurrentStop == "the Cottage" ? "resting at the Cottage (Market closed)"
            : null;

        var woodcutter = Walker("Woodcutter", "Lumber Camp → Sawmill",
            S(6.3f, -1.16f, "the Lumber Camp", 3f, 6.3f, -1.6f),
            P(6.1f, -0.95f), P(6.1f, 0.72f),
            S(6.2f, 0.8f, "the Sawmill", 2.5f, 6.35f, 0.45f),
            P(6.1f, 0.72f), P(6.1f, -0.95f));
        woodcutter.SnowScale = 0.72f;
        woodcutter.HaltReason = () => IsDamaged("Sawmill") ? "halted (Sawmill damaged)"
            : IsDamaged("LumberCamp") ? "halted (Lumber Camp damaged)"
            : null;
    }

    private void OnWalkerArrived(LoopWalk w, string stop)
    {
        // A log delivered: the saw runs flat out for a few seconds.
        if (stop == "the Sawmill" && !IsDamaged("Sawmill")) _ambient.Boost(Building("Sawmill"), 4f);
    }

    private void ToggleWalkers()
    {
        _walkersOn = !_walkersOn;
        foreach (var w in _walkers)
        {
            w.Active = _walkersOn;
            if (_walkersOn) Wear.Apply(w.Unit, _unitWear);
        }
        if (!_walkersOn && _selUnit != null && _walkers.Any(w => w.Unit == _selUnit)) ClearUnitSelection();
        RefreshUi();
    }

    /// <summary>B: the Chapel bell peals now (nothing if the Chapel is damaged: its bell is stopped).</summary>
    private void RingBell()
    {
        _ambient.Boost(Building("Chapel"), 5f);
        RefreshUi();
    }

    private void SawmillRush()
    {
        _ambient.Boost(Building("Sawmill"), 8f);
        RefreshUi();
    }

    /// <summary>J: the selected building bustles for 8 s (machines faster, swings wider, bell peals, sawdust flies).</summary>
    private void BustleSelected()
    {
        _ambient.Boost(SelectedBuilding, 8f);
        RefreshUi();
    }

    /// <summary>Shift+J: every building bustles at once.</summary>
    private void BusyHold()
    {
        foreach (var b in _buildings) _ambient.Boost(b, 8f);
        RefreshUi();
    }

    private void CycleMarket()
    {
        _marketMode = (MarketMode)(((int)_marketMode + 1) % 3);
        ApplyMarket();
        RefreshUi();
    }

    /// <summary>Auto: open at dawn and by day, closed at dusk and night (or when damaged). Open / Closed force it while intact.</summary>
    private bool MarketOpenNow => !IsDamaged("Market") && _marketMode switch
    {
        MarketMode.Open => true,
        MarketMode.Closed => false,
        _ => DayCycle.Phase is DayPhase.Dawn or DayPhase.Day,
    };

    private void ApplyMarket()
    {
        if (Building("Market") == null) return;
        bool open = MarketOpenNow;
        if (_marketOpenShown == open) return;
        _marketOpenShown = open;
        // Every Market follows the same hours (build mode can place more than one).
        foreach (var p in _placed.Where(p => p.Node.Name == "Market"))
        {
            p.Node.GetNode<Node3D>("MarketOpen").Visible = open;
            p.Node.GetNode<Node3D>("MarketClosed").Visible = !open;
        }
        RefreshUi();
    }

    // ---------------------------------------------------------------- focus (Z)

    private static float UnitHeight(Unit u) =>
        UnitFactory.Mounted(u.Kind) ? 0.65f : u.Kind == "Catapult" ? 0.54f : u.Kind is "Champion" or "Ironclad" ? 0.52f : 0.48f;

    private static Vector3 UnitFocusPoint(Unit u) => u.GlobalPosition + new Vector3(0f, 0.2f, 0f);

    /// <summary>Z: glide the camera to the selection. A unit is followed until you pan, press Home or pick something else.</summary>
    private void FocusSelection()
    {
        if (_unitSelected && _selUnit != null && IsInstanceValid(_selUnit))
        {
            _follow = _selUnit;
            _camera.FocusOn(UnitFocusPoint(_selUnit), UnitFactory.Mounted(_selUnit.Kind) || _selUnit.Kind == "Catapult" ? 3.2f : 2.7f, follow: true);
        }
        else
        {
            var b = SelectedBuilding;
            if (b == null) return;
            _follow = null;
            var p = _placed[_selected];
            float y = Mathf.Clamp(LocalBounds(b).GetCenter().Y, 0.2f, 0.65f);
            _camera.FocusOn(TileCenter(p.Row, p.Col) + new Vector3(0f, y, 0f), b.Name == "Keep" ? 5.2f : 4.3f, follow: false);
        }
        RefreshUi();
    }

    /// <summary>Called whenever the selection changes: the marker drops in again and any follow or focus ends.</summary>
    private void OnSelectionChanged()
    {
        _selectFlash = 1f;
        _pointTile = null;
        _presenceMoved = true;
        if (_follow != null && (!_unitSelected || _follow != _selUnit))
            _follow = null;
        if (_camera != null && _camera.Focused)
            _camera.CancelFocus();
        if (_unitSelected && _selUnit != null && IsInstanceValid(_selUnit)) _markerHeight = UnitHeight(_selUnit) + 0.12f;
        else if (SelectedBuilding is Node3D b) _markerHeight = LocalBounds(b).End.Y + 0.22f;
    }

    // ---------------------------------------------------------------- wear selection

    private void BuildSelectionRing()
    {
        _selectRing = new Node3D { Name = "SelectRing" };
        _selectRing.SetMeta("fx", true);
        AddChild(_selectRing);
        var mat = _selectMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = new Color(1f, 0.85f, 0.35f, 0.75f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        };
        // Four bars hugging the tile edge, plus raised corner posts so the selected tile reads from any facing.
        foreach (var (size, pos) in new[]
                 {
                     (new Vector3(1.9f, 0.03f, 0.05f), new Vector3(0f, 0.015f, -0.95f)),
                     (new Vector3(1.9f, 0.03f, 0.05f), new Vector3(0f, 0.015f, 0.95f)),
                     (new Vector3(0.05f, 0.03f, 1.9f), new Vector3(-0.95f, 0.015f, 0f)),
                     (new Vector3(0.05f, 0.03f, 1.9f), new Vector3(0.95f, 0.015f, 0f)),
                 })
            _selectRing.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = mat }, Position = pos, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        foreach (var (x, z) in new[] { (-0.95f, -0.95f), (0.95f, -0.95f), (-0.95f, 0.95f), (0.95f, 0.95f) })
            _selectRing.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.09f, 0.14f, 0.09f), Material = mat }, Position = new Vector3(x, 0.07f, z), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // A faint gold wash over the tile, pulsing with the ring.
        _tileFillMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = new Color(1f, 0.85f, 0.35f, 0.1f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        };
        _tileFill = new MeshInstance3D
        {
            Name = "TileFill",
            Mesh = new PlaneMesh { Size = new Vector2(1.86f, 1.86f), Material = _tileFillMat },
            Position = new Vector3(0f, 0.006f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        _selectRing.AddChild(_tileFill);

        // Floating marker over the selection: a slowly turning gold diamond with a dark bronze collar so it pops over snow.
        _focusMarker = new Node3D { Name = "FocusMarker" };
        _focusMarker.SetMeta("fx", true);
        AddChild(_focusMarker);
        var markMat = _focusMarkerMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = new Color(HudPanel.Gold, 0.96f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        };
        _focusMarker.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.06f, BottomRadius = 0f, Height = 0.13f, RadialSegments = 4, Rings = 1, Material = markMat },
            Position = new Vector3(0f, 0.065f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        _focusMarker.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0f, BottomRadius = 0.06f, Height = 0.05f, RadialSegments = 4, Rings = 1, Material = markMat },
            Position = new Vector3(0f, 0.155f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        _focusMarker.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.068f, BottomRadius = 0.068f, Height = 0.014f, RadialSegments = 4, Rings = 1, Material = Palette.Get("keep_gate") },
            Position = new Vector3(0f, 0.13f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        MoveSelectRing();
    }

    private Node3D SelectedBuilding => _placed.Count == 0 ? null : _placed[_selected].Node;

    /// <summary>Panel name of the selected building; repeated kinds (wall segments) get their number.</summary>
    private string SelectedName
    {
        get
        {
            var b = SelectedBuilding;
            if (b == null) return "-";
            string kind = b.Name;
            int total = _placed.Count(p => p.Node.Name == kind);
            string name = BuildingFactory.Display(kind);
            if (total < 2) return name;
            int n = _placed.Take(_selected + 1).Count(p => p.Node.Name == kind);
            return $"{name} {n}/{total}";
        }
    }

    private void SelectNext(int dir)
    {
        _selected = Mathf.PosMod(_selected + dir, _placed.Count);
        _unitSelected = false;
        MoveSelectRing();
        RefreshUi();
    }

    // ---------------------------------------------------------------- unit selection

    /// <summary>Board units plus the encounter's units (fallen ones included until the encounter is dismissed).</summary>
    private List<Unit> AllUnits()
    {
        var list = new List<Unit>(_units);
        if (_walkersOn) list.AddRange(_walkers.Select(w => w.Unit));
        if (_encounter != null && IsInstanceValid(_encounter))
            list.AddRange(_encounter.Combatants.Select(c => c.Unit).Where(u => IsInstanceValid(u)));
        return list;
    }

    private void BuildUnitMarker()
    {
        _unitMarker = new Node3D { Name = "UnitMarker", Visible = false };
        _unitMarker.SetMeta("fx", true);
        AddChild(_unitMarker);
        var mat = _unitMarkerMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(HudPanel.Gold, 0.88f),
        };
        _unitMarker.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.125f, OuterRadius = 0.158f, Rings = 24, RingSegments = 4, Material = mat },
            Scale = new Vector3(1f, 0.15f, 1f),
            Position = new Vector3(0f, 0.014f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    private void SelectUnit(Unit u)
    {
        _selUnit = u;
        _unitSelected = u != null;
        _selUnitIndex = u == null ? -1 : AllUnits().IndexOf(u);
        OnSelectionChanged();
        RefreshUi();
    }

    private void SelectNextUnit(int dir)
    {
        var all = AllUnits();
        if (all.Count == 0) return;
        int i = _selUnit != null && IsInstanceValid(_selUnit) ? all.IndexOf(_selUnit) : _selUnitIndex;
        i = i < 0 ? (dir > 0 ? 0 : all.Count - 1) : Mathf.PosMod(i + dir, all.Count);
        SelectUnit(all[i]);
    }

    private void ClearUnitSelection()
    {
        _selUnit = null;
        _unitSelected = false;
        OnSelectionChanged();
        RefreshUi();
    }

    /// <summary>
    /// Left click: the nearest unit within 30 px of the cursor, else the building whose tile is under the cursor, else
    /// (an empty tile) only the presence marker moves there.
    /// Units have no colliders, so this projects their positions to the screen instead of ray-casting.
    /// Clicks on the control panel never get here (the GUI handles them first).
    /// </summary>
    private void PickAt(Vector2 screen)
    {
        Unit best = null;
        float bestD = 30f;
        foreach (var u in AllUnits())
        {
            if (!u.Visible) continue;
            var p = u.GlobalPosition + new Vector3(0f, 0.18f, 0f);
            if (_camera.IsPositionBehind(p)) continue;
            float d = _camera.UnprojectPosition(p).DistanceTo(screen);
            if (d < bestD) { bestD = d; best = u; }
        }
        if (best != null)
        {
            SelectUnit(best);
            return;
        }

        if (!TileAt(screen, out int row, out int col)) return;
        int idx = _placed.FindIndex(p => p.Row == row && p.Col == col);
        if (idx < 0)
        {
            PointAtTile(row, col); // empty tile: only the presence marker moves
            return;
        }
        _selected = idx;
        _unitSelected = false;
        MoveSelectRing();
        RefreshUi();
    }

    private void MoveSelectRing()
    {
        var p = _placed[_selected];
        _selectRing.Position = TileCenter(p.Row, p.Col);
        if (_focusMarker != null) OnSelectionChanged();
    }

    private void CycleWearSelected()
    {
        var b = SelectedBuilding;
        if (b == null) return;
        Wear.Apply(b, Wear.Next(Wear.Get(b)));
        ApplyMarket();
        RefreshUi();
    }

    private void CycleWearAll()
    {
        var next = Wear.Next(Wear.Get(SelectedBuilding ?? _buildings[0]));
        foreach (var b in _buildings) Wear.Apply(b, next);
        ApplyMarket();
        RefreshUi();
    }

    // ---------------------------------------------------------------- combat

    private void ToggleReady()
    {
        _combatReady = !_combatReady;
        foreach (var u in _units)
        {
            if (_drills.TryGetValue(u, out var site)) site.ReadyAfterTraining = _combatReady;
            else u.SetReady(_combatReady);
        }
        RefreshUi();
    }

    /// <summary>Every unit attacks once, slightly out of step: melee hits spark, ranged units loose a shot.</summary>
    private void Clash()
    {
        foreach (var u in _units)
        {
            if (_drills.ContainsKey(u)) continue;
            var unit = u;
            GetTree().CreateTimer(_rng.RandfRange(0f, 0.35f)).Timeout += () =>
            {
                if (IsInstanceValid(unit) && !unit.IsQueuedForDeletion()) unit.Attack();
            };
        }
    }

    private void CycleUnitWear()
    {
        _unitWear = Wear.Next(_unitWear);
        foreach (var u in AllUnits()) Wear.Apply(u, _unitWear);
        if (_encounter != null && IsInstanceValid(_encounter)) _encounter.UnitWear = _unitWear;
        RefreshUi();
    }

    // ---------------------------------------------------------------- encounter

    /// <summary>K: start a skirmish, or stop (dismiss) the one on the board, whether it is still running or over.</summary>
    private void ToggleEncounter()
    {
        if (_encounter != null && IsInstanceValid(_encounter))
        {
            if (_selUnit != null && _encounter.Contains(_selUnit)) ClearUnitSelection();
            _encounter.Changed -= RefreshUi;
            _encounter.Dismiss();
            _encounter = null;
        }
        else
        {
            _encounterCount++;
            _encounter = new Encounter(_encounterCount) { Name = "Encounter", UnitWear = _unitWear };
            _encounter.Changed += RefreshUi;
            AddChild(_encounter);
        }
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
            var (row, col) = (_placed[_selected].Row, _placed[_selected].Col);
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
            float h = UnitFactory.Mounted(u.Kind) ? 0.65f : u.Kind == "Catapult" ? 0.54f : u.Kind is "Champion" or "Ironclad" ? 0.52f : 0.48f;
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

        _hud = new GameHud(layer, GoToMenu);

        Button BoardTool(Container parent, System.Action action, string shortcut, string text = "") =>
            Btn(parent, () => { if (!VisitRefuses()) action(); }, shortcut, text);

        // Staff tabs (World, Board, Units, Life, Tools, Server) hold the testing tools: hidden unless staff (MainLogin).
        // World: time of day, weather, fireflies.
        var world = _hud.AddTab("World", staff: true);
        var timeRow = GameHud.Row(world);
        _phaseButton = Btn(timeRow, () => _sky.StepPhase(1), "T (Shift+T back)");
        _playButton = Btn(timeRow, () => _sky.TogglePlay(), "Y");
        _dayNightButton = Btn(timeRow, () => _sky.ToggleDayNight(), "N");
        _weatherButton = Btn(world, () => _sky.CycleWeather(), "W");
        var weatherRow = GameHud.Row(world);
        _weatherButtons = new[]
        {
            Btn(weatherRow, () => _sky.SetWeather(Weather.Clear), "1", "Clear"),
            Btn(weatherRow, () => _sky.SetWeather(Weather.Rain), "2", "Rain"),
            Btn(weatherRow, () => _sky.SetWeather(Weather.Snow), "3", "Snow"),
        };
        foreach (var b in _weatherButtons)
        {
            b.ToggleMode = true;
            b.Alignment = HorizontalAlignment.Center;
        }
        _motesButton = Btn(world, ToggleMotes, "L");

        // Board: building selection, wear, events, animations.
        var board = _hud.AddTab("Board", staff: true);
        var selRow = GameHud.Row(board);
        BoardTool(selRow, () => SelectNext(-1), "Shift+Tab", "◂ Prev").SizeFlagsStretchRatio = 0.45f;
        BoardTool(selRow, () => SelectNext(1), "Tab", "Next building ▸");
        BoardTool(selRow, FocusSelection, "Z", "Focus").SizeFlagsStretchRatio = 0.5f;
        var wearRow = GameHud.Row(board);
        _wearButton = BoardTool(wearRow, CycleWearSelected, "G");
        _wearButton.SizeFlagsStretchRatio = 0.62f;
        _wearAllButton = BoardTool(wearRow, CycleWearAll, "Shift+G", "All wear ▸");
        _wearAllButton.SizeFlagsStretchRatio = 0.38f;
        _fireButton = BoardTool(board, ToggleFire, "F (Shift+F puts out all)");
        _omenButton = BoardTool(board, ToggleTileOmen, "O");
        _pauseButton = BoardTool(board, () => { _ambient.Paused = !_ambient.Paused; RefreshUi(); }, "Space");

        // Units: skirmish first, then selection, stance, wear, omen.
        var units = _hud.AddTab("Units", staff: true);
        _encounterButton = BoardTool(units, ToggleEncounter, "K");
        var unitRow = GameHud.Row(units);
        BoardTool(unitRow, () => SelectNextUnit(-1), "Shift+V", "◂ Prev").SizeFlagsStretchRatio = 0.45f;
        BoardTool(unitRow, () => SelectNextUnit(1), "V (or click a unit)", "Next unit ▸");
        BoardTool(unitRow, FocusSelection, "Z (follows the unit)", "Focus").SizeFlagsStretchRatio = 0.5f;
        _readyButton = BoardTool(units, ToggleReady, "R");
        var fightRow = GameHud.Row(units);
        BoardTool(fightRow, Clash, "C", "Clash").SizeFlagsStretchRatio = 0.6f;
        _unitWearButton = BoardTool(fightRow, CycleUnitWear, "U");
        _unitOmenButton = BoardTool(units, NextUnitOmen, "Shift+O");

        // Life: ambient walkers, building activity events, market hours, focus.
        var life = _hud.AddTab("Life", staff: true);
        _walkersButton = BoardTool(life, ToggleWalkers, "X");
        var eventRow = GameHud.Row(life);
        _bellButton = BoardTool(eventRow, RingBell, "B", "Ring bell");
        _sawmillButton = BoardTool(eventRow, SawmillRush, "button only", "Sawmill rush");
        var bustleRow = GameHud.Row(life);
        _bustleButton = BoardTool(bustleRow, BustleSelected, "J");
        _bustleButton.SizeFlagsStretchRatio = 0.62f;
        var busyAllBtn = BoardTool(bustleRow, BusyHold, "Shift+J", "Busy all ▸");
        busyAllBtn.SizeFlagsStretchRatio = 0.38f;
        busyAllBtn.TooltipText = "Shortcut: Shift+J — every building bustles for 8 s";
        _marketButton = BoardTool(life, CycleMarket, "button only");
        _focusButton = BoardTool(life, FocusSelection, "Z");

        // Tools: scout, camera, export.
        var tools = _hud.AddTab("Tools", staff: true);
        BuildSaveUi(tools);
        tools.AddChild(new HSeparator());
        var viewRow = GameHud.Row(tools);
        BoardTool(viewRow, () => _march.MarchNext(), "M · March to next stop", "March scout");
        _viewButton = Btn(viewRow, () => { _camera.ToggleProjection(); RefreshUi(); }, "P · Switch camera projection");
        var camRow = GameHud.Row(tools);
        Btn(camRow, () => _camera.SnapRotate(-1), "Q", "◂ Turn");
        Btn(camRow, () => _camera.SnapRotate(1), "E", "Turn ▸");
        Btn(camRow, () => _camera.ResetView(), "Home", "Reset");
        var exportRow = GameHud.Row(tools);
        BoardTool(exportRow, ExportGltf, "F9 · Export building GLBs", "Buildings").SizeFlagsStretchRatio = 1.2f;
        BoardTool(exportRow, ExportUnits, "F8 · Export unit GLBs", "Units").SizeFlagsStretchRatio = 0.85f;
        Btn(exportRow, SaveScreenshot, "F10 · Save a screenshot", "PNG").SizeFlagsStretchRatio = 0.7f;
        _bridgeButton = BoardTool(exportRow, () => ExportBridge(), "F7", "Bridge");
        _bridgeButton.SizeFlagsStretchRatio = 1.25f;
        foreach (var child in exportRow.GetChildren())
            if (child is Button button) button.Alignment = HorizontalAlignment.Center;

        // Build: placement mode (ghost, click to place, construction), building choice, undo.
        BuildBuildTab();

        _selectionPanel = new HudPanel(_hud.PanelRoot, "SelectionPanel", HudPanel.Corner.BottomRight, "Selected", 244f);
        _encounterPanel = new HudPanel(_hud.PanelRoot, "EncounterPanel", HudPanel.Corner.TopRight, "Encounter", 258f);
        _encounterPanel.Body.AddThemeFontSizeOverride("normal_font_size", UiTheme.Small);
        _encounterPanel.Body.AddThemeConstantOverride("table_v_separation", 0);
        _encounterPanel.Body.AddThemeConstantOverride("line_separation", -1);

        // Stores: gain / spend, building actions (also on the Selected card).
        BuildStoresUi();

        // You: player name and colour (also the chip on the top strip), Discord link and Sign out.
        BuildPlayerUi();
        BuildAccountUi();
        BuildServerAccountUi(); // MainAccount: game server sign-in (the token guild and raid calls carry)

        // Staff ▸ Server: Oracle server hooks and shared-time overrides.
        BuildServerTab();

        // Hero: skills, gear, idle combat log and the "While you were away" card (MainHero, pure core in godot/core).
        // Added after Server so the staff tab order stays the same. Then the Sign in panel on top of everything.
        BuildHeroUi();
        // Guild: the local guild kingdom and kingdom visiting (MainGuild / MainVisit). Last player tab, so indices stay.
        BuildGuildUi();
        // Research: personal research trees on the same service (MainResearch). After Guild, so earlier tab indices stay.
        BuildResearchUi();
        BuildLoginUi();
    }

    /// <summary>A dock button: fills its row, clips long text, keeps keyboard focus off (so the board keys keep working).</summary>
    private static Button Btn(Container parent, System.Action onPressed, string shortcut, string text = "")
    {
        var b = UiTheme.Button(parent, text, onPressed, shortcut, fill: true);
        b.ClipText = true;
        b.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        return b;
    }

    private void RefreshUi()
    {
        if (_dayNightButton == null) return;
        _phaseButton.Text = $"{_sky.Phase} ▸";
        _playButton.Text = _sky.Playing ? "Pause" : "Play";
        _dayNightButton.Text = _sky.IsNight ? "Day" : "Night";
        _motesButton.Text = $"Fireflies & leaves: {(_motes.Enabled ? "on" : "off")}";
        string walk = _sky.Weather switch { Weather.Snow => " · units slowed", Weather.Rain => " · units a bit slower", _ => "" };
        _weatherButton.Text = $"Weather: {_sky.Weather}{walk}  ▸";
        for (int i = 0; i < _weatherButtons.Length; i++) _weatherButtons[i].SetPressedNoSignal((int)_sky.Weather == i);
        var sel = SelectedBuilding;
        string selName = SelectedName;
        _wearButton.Text = $"Wear: {(sel == null ? "-" : Wear.Get(sel).ToString().ToLower())} ▸";
        _pauseButton.Text = _ambient.Paused ? "Resume building animations" : "Pause building animations";
        _readyButton.Text = $"Stance: {(_combatReady ? "ready" : "at ease")} — toggle";
        _unitWearButton.Text = $"Unit wear: {_unitWear.ToString().ToLower()}";
        _encounterButton.Text = _encounter == null ? "Start skirmish" : _encounter.State == EncounterState.Over ? "Clear skirmish" : "Stop skirmish";
        bool burning = sel != null && _fires.ContainsKey(sel);
        _fireButton.Text = $"{(burning ? "Put out" : "Set")} fire: {selName}{(_fires.Count > 0 ? $"  ({_fires.Count} burning)" : "")}";
        bool omened = sel != null && _tileOmens.ContainsKey(sel);
        _omenButton.Text = $"{(omened ? "Clear" : "Show")} omen: {selName}";
        _unitOmenButton.Text = _omenUnit >= 0 && _omenUnit < _units.Count
            ? $"Unit omen: {UnitFactory.Display(_units[_omenUnit].Kind)} ({_omenUnit + 1}/{_units.Count}) ▸"
            : "Omen over a unit ▸";
        _viewButton.Text = _camera.IsOrthographic ? "Orthographic" : "Perspective";
        _walkersButton.Text = $"Ambient walkers: {(_walkersOn ? "on" : "off")} ({_walkers.Count})";
        var chapel = Building("Chapel");
        _bellButton.Text = chapel != null && Wear.Get(chapel) == WearStage.Damaged ? "Bell down" : "Ring bell";
        _sawmillButton.Text = IsDamaged("Sawmill") ? "Sawmill down" : "Sawmill rush";
        _bustleButton.Text = $"Bustle: {selName}";
        string hours = IsDamaged("Market") ? "closed (damaged)"
            : _marketMode == MarketMode.Auto ? $"auto ({(MarketOpenNow ? "open" : "closed")})" : _marketMode.ToString().ToLower();
        _marketButton.Text = $"Market hours: {hours} ▸";
        _focusButton.Text = _unitSelected && _selUnit != null && IsInstanceValid(_selUnit)
            ? (_follow == _selUnit ? $"Following: {UnitFactory.Display(_selUnit.Kind)}" : $"Focus & follow: {UnitFactory.Display(_selUnit.Kind)}")
            : (_camera.Focused ? $"Focused: {selName}" : $"Focus camera: {selName}");
        if (_march != null)
            _hud.ScoutStatus.Text = $"Scout: {_march.Current}{(string.IsNullOrEmpty(_march.Destination) ? "" : $" → {_march.Destination}")}" +
                                    (_ambient.Paused ? "  ·  animations paused" : "");
        RefreshBuildUi();
        RefreshStoresUi();
        RefreshPanels();
    }

    public override void _Process(double delta)
    {
        UpdateServerTime(); // MainTime: one shared real-time sample for everything this frame
        if (_selectionPanel == null) return;
        // Arrow keys pan the camera across the board (speed scales with zoom).
        if (!LoginOpen && !_hud.HelpOpen && !TextFieldFocused)
        {
            var pan = new Vector2(
                (Input.IsKeyPressed(Key.Right) ? 1f : 0f) - (Input.IsKeyPressed(Key.Left) ? 1f : 0f),
                (Input.IsKeyPressed(Key.Up) ? 1f : 0f) - (Input.IsKeyPressed(Key.Down) ? 1f : 0f));
            if (pan != Vector2.Zero)
            {
                pan = pan.Normalized();
                pan.Y /= Mathf.Sin(Mathf.DegToRad(35.264f));
                _camera.Pan(pan, (float)delta * (_camera.IsOrthographic ? _camera.Size : 12f) * 0.55f);
            }
        }
        // The selected-unit marker follows its unit; a freed unit (dismissed encounter) drops the selection.
        if (_unitSelected && (_selUnit == null || !IsInstanceValid(_selUnit))) ClearUnitSelection();
        UpdatePlacement();
        UpdateTraining();
        float dt = (float)delta;
        float wave = Mathf.Sin(Time.GetTicksMsec() * 0.006f);
        _selectFlash = Mathf.MoveToward(_selectFlash, 0f, dt * 2.5f);
        bool unitSel = _unitSelected && _selUnit.Visible && _ui.Visible;
        _unitMarker.Visible = unitSel && !_drills.ContainsKey(_selUnit);
        if (_unitMarker.Visible)
        {
            var p = _selUnit.GlobalPosition;
            _unitMarker.GlobalPosition = new Vector3(p.X, Mathf.Max(p.Y, 0f), p.Z);
            float baseScale = UnitFactory.Mounted(_selUnit.Kind) ? 1.45f : _selUnit.Kind == "Catapult" ? 1.65f : 1f;
            float pulse = baseScale * (1f + 0.08f * wave + 0.5f * _selectFlash);
            _unitMarker.Scale = new Vector3(pulse, 1f, pulse);
        }

        // Tile ring + fill pulse (bright on the selected building, dimmed while a unit is the selection);
        // the floating marker bobs over whatever is selected and drops in on a new selection.
        Color selGold = WeatherFx.Current == Weather.Snow && DayCycle.Darkness < 0.5f
            ? new Color(1f, 0.72f, 0.12f)
            : new Color(1f, 0.85f, 0.35f).Lerp(new Color(1f, 0.92f, 0.50f), DayCycle.Darkness);
        var selectedTile = _placed[_selected];
        bool previewOverSelection = _hover == (selectedTile.Row, selectedTile.Col);
        _unitMarkerMat.AlbedoColor = new Color(selGold, 0.88f);
        _selectMat.AlbedoColor = new Color(selGold, previewOverSelection ? 0f
            : unitSel ? 0.3f : Mathf.Clamp(0.68f + 0.22f * wave + 0.3f * _selectFlash, 0f, 1f));
        _tileFillMat.AlbedoColor = new Color(selGold, unitSel || previewOverSelection ? 0f : 0.08f + 0.05f * wave + 0.15f * _selectFlash);
        _focusMarkerMat.AlbedoColor = new Color(selGold, 0.96f);
        _focusMarker.Visible = _ui.Visible && (unitSel || (!_unitSelected && !previewOverSelection && SelectedBuilding != null));
        if (_focusMarker.Visible)
        {
            Vector3 basePos = unitSel ? _selUnit.GlobalPosition : _selectRing.GlobalPosition;
            float drop = 0.6f * _selectFlash * _selectFlash;
            float bob = 0.04f * Mathf.Sin(Time.GetTicksMsec() * 0.004f);
            _focusMarker.GlobalPosition = new Vector3(basePos.X, Mathf.Max(basePos.Y, 0f) + _markerHeight + bob + drop, basePos.Z);
            _focusMarker.Rotation = new Vector3(0f, Time.GetTicksMsec() * 0.0015f, 0f);
            float s = (unitSel ? 0.72f : 1.18f) * _camera.EffectiveViewHeight / IsoCamera.HomeSize * 1.6f;
            s = Mathf.Clamp(s, unitSel ? 0.48f : 0.72f, 1.85f);
            _focusMarker.Scale = Vector3.One * s;
        }

        // Z on a unit: keep it centred while it walks; panning, Home or a new selection ends the follow.
        if (_follow != null)
        {
            if (!IsInstanceValid(_follow) || !_follow.Visible || !_camera.Focusing)
            {
                _follow = null;
                RefreshUi();
            }
            else _camera.UpdateFocus(UnitFocusPoint(_follow));
        }
        if (_wasCameraFocused != _camera.Focused)
        {
            _wasCameraFocused = _camera.Focused;
            RefreshUi();
        }
        ApplyMarket();

        // Live numbers (speed under weather, hit points); the HUD applies the day/night card tint for every panel.
        var vp = GetViewport().GetVisibleRect().Size;
        _clock.Advance(DayCycle.Time);
        _hud.Update(delta, vp, _clock, $"{_sky.Phase}{(_sky.Playing ? " ▸" : "")} · {_sky.Weather}");
        // Like loading a save, catch up the hero against its prior snapshot before publishing completed halls.
        UpdateHero(delta);
        UpdateGuild(delta);
        UpdateRaids(delta);
        UpdateResearch(delta);
        UpdateNotices();
        UpdateKingdom(delta);
        _hudTimer -= (float)delta;
        if (_hudTimer <= 0f)
        {
            _hudTimer = 0.2f;
            RefreshStoresUi();
            RefreshPanels();
        }
        _selectionPanel.Place(vp);
        _encounterPanel.Place(vp, _hud.TopInset);
        UpdatePresence(dt);
        UpdateVisit(); // last: keeps your own board hidden while you look at another hold
    }

    // ---------------------------------------------------------------- info panels

    /// <summary>Display-only placeholder roles for the selection panel (not game data; the sim owns real numbers).</summary>
    private static readonly Dictionary<string, string> BuildingRole = new()
    {
        ["Farm"] = "Role: food",
        ["Cottage"] = "Role: housing",
        ["LumberCamp"] = "Role: wood",
        ["Quarry"] = "Role: stone",
        ["Keep"] = "Role: garrison & defence",
        ["GoldMine"] = "Role: gold",
        ["Granary"] = "Role: bulk food",
        ["Sawmill"] = "Role: bulk wood",
        ["MasonYard"] = "Role: bulk stone",
        ["Market"] = "Role: trade",
        ["Mint"] = "Role: coin",
        ["Barracks"] = "Role: cheaper training",
        ["Stables"] = "Role: cavalry & knights",
        ["ArcheryRange"] = "Role: archers & skirmishers",
        ["Academy"] = "Role: study (horse lore, siege craft)",
        ["SiegeWorkshop"] = "Role: siege engines",
        ["Watchtower"] = "Role: combat power & vision",
        ["Chapel"] = "Role: tithe",
        ["Infirmary"] = "Role: wounded beds",
        ["Walls"] = "Role: rim wall segment",
        ["Gate"] = "Role: rim gate (wall HP)",
    };

    /// <summary>Buildings whose moving parts stop when damaged (saws, wheels, cranes, press, bell).</summary>
    private static readonly HashSet<string> Machines = new() { "LumberCamp", "Quarry", "Sawmill", "MasonYard", "GoldMine", "Mint", "SiegeWorkshop", "Chapel" };

    /// <summary>Board coordinate for the panels: column letter A–F (west to east) + row number 1–6 (north to south).</summary>
    private static string TileName(int row, int col) =>
        row < 0 || row >= Rows || col < 0 || col >= Cols ? "off board" : $"{(char)('A' + col)}{row + 1}";

    private static string Condition(WearStage s) => s switch { WearStage.Worn => "70%", WearStage.Damaged => "35%", _ => "100%" };

    private static string AttackText(Unit u) => u.Strike switch
    {
        StrikeKind.Arrow => $"bow, range {u.Range:0.00}",
        StrikeKind.Javelin => $"javelin, range {u.Range:0.00}",
        StrikeKind.Stone => $"stone, range {u.Range:0.00}",
        _ => $"melee, reach {(UnitFactory.Mounted(u.Kind) ? Encounter.MountedMeleeReach : Encounter.MeleeReach):0.00}",
    };

    private static string TeamHex(Team t) => HudPanel.Hex(t == Team.Player ? Encounter.PlayerColor : Encounter.HostileColor);

    private void RefreshPanels()
    {
        if (_selectionPanel == null) return;
        if (Visiting)
        {
            RefreshVisitPanel(); // MainVisit: the Selected card shows the visited hold
            return;
        }
        string dim = HudPanel.Hex(HudPanel.Dim), gold = HudPanel.Hex(HudPanel.Gold);
        var enc = _encounter != null && IsInstanceValid(_encounter) ? _encounter : null;

        // ---- selection
        string sel;
        var selectedUnit = _unitSelected && IsInstanceValid(_selUnit) ? _selUnit : null;
        if (selectedUnit != null && _drills.TryGetValue(selectedUnit, out var drill))
        {
            var p = selectedUnit.GlobalPosition;
            string tile = TileName(Mathf.RoundToInt(p.Z / TileSize) + OriginRow, Mathf.RoundToInt(p.X / TileSize) + OriginCol);
            _selectionPanel.SetHeader("Selected", $"[color=#{dim}]{(_training ? "I / Esc stop placing" : "Z focus · Esc")}[/color]");
            sel = $"[b][color=#{gold}]{UnitFactory.Display(selectedUnit.Kind)}[/color][/b]  [color=#{dim}]tile {tile}[/color]\n" +
                  TrainingProgressText(drill, gold, dim);
        }
        else if (selectedUnit != null)
        {
            var u = selectedUnit;
            var c = enc?.Find(u);
            var walker = _walkers.FirstOrDefault(w => w.Unit == u);
            string side = c != null ? $"[color=#{TeamHex(c.Team)}]{c.Team.ToString().ToLower()}[/color]"
                : walker != null ? $"[color=#{dim}]{(walker.Unit.Kind == "Spearman" ? "walking guard" : "townsfolk")}[/color]"
                : $"[color=#{dim}]board unit[/color]";
            float weatherK = WeatherFx.WalkSpeed * (walker != null && WeatherFx.Current == Weather.Snow ? walker.SnowScale : 1f);
            float speed = u.BaseSpeed * weatherK;
            string slowed = weatherK < 0.99f ? $" [color=#{dim}](×{weatherK:0.00} {WeatherFx.Current.ToString().ToLower()})[/color]" : "";
            string state = c != null
                ? $"HP [color=#{TeamHex(c.Team)}]{Encounter.PipText(c.Down ? 0 : c.Hp, c.MaxHp)}[/color]  {c.Action}"
                : $"Stance: {(u.Attacking ? "attacking" : u.CombatReady ? "ready" : "at ease")}{(u.Walking ? ", walking" : "")}";
            // What it is up to: walker route and stop, the scout's march, or its board post.
            string doing;
            if (walker != null) doing = $"Route: {walker.Route}\nNow: {walker.Doing}";
            else if (c != null) doing = "";
            else if (_unitRole.GetValueOrDefault(u) == "march" && _march != null)
                doing = $"Duty: march — {_march.Current.ToString().ToLower()}{(string.IsNullOrEmpty(_march.Destination) ? "" : $" → {_march.Destination}")}";
            else doing = $"Duty: {_unitRole.GetValueOrDefault(u, "-")}";
            var gp = u.GlobalPosition;
            string tile = TileName(Mathf.RoundToInt(gp.Z / TileSize) + OriginRow, Mathf.RoundToInt(gp.X / TileSize) + OriginCol);
            bool following = _follow == u;
            _selectionPanel.SetHeader("Selected", $"[color=#{dim}]{(_training ? "training · I / Esc stop" : $"{(following ? "following · " : "")}Z focus · Esc")}[/color]");
            string tail;
            if (walker != null && walker.Unit.Kind != "Spearman")
            {
                string carries = walker.Unit.Kind switch
                {
                    "Villager" => "water bucket",
                    "Porter" => "grain sack & staff",
                    "Woodcutter" => "timber log & axe",
                    _ => "tools",
                };
                tail = $"[color=#{dim}]Carries: {carries}[/color]";
            }
            else
            {
                tail = $"Attack: {AttackText(u)}\n{state}";
            }
            sel = $"[b][color=#{gold}]{UnitFactory.Display(u.Kind)}[/color][/b]  {side}  [color=#{dim}]tile {tile}[/color]\n" +
                  TrainedText(u, dim) +
                  (doing == "" ? "" : doing + "\n") +
                  $"Wear: {Wear.Get(u).ToString().ToLower()}  ·  Speed: {speed:0.00}{slowed}\n" +
                  tail;
        }
        else
        {
            var b = SelectedBuilding;
            string kind = b?.Name ?? "";
            string name = SelectedName;
            bool constructing = b != null && _sites.ContainsKey(b);
            var stage = b == null ? WearStage.Clean : Wear.Get(b);
            var flags = new List<string>();
            if (b != null && _fires.ContainsKey(b)) flags.Add("[color=#ff9a55]on fire[/color]");
            if (b != null && _tileOmens.ContainsKey(b)) flags.Add("[color=#c9a2ff]omen overhead[/color]");
            bool machines = Machines.Contains(kind);
            var lines = b == null ? new List<string>() : BuildPanelLines(b, gold, dim).ToList();
            if (!constructing)
            {
                lines.Add($"Wear: {stage.ToString().ToLower()}  ·  {Condition(stage)}{(machines && stage == WearStage.Damaged ? $" [color=#{dim}](machines stopped)[/color]" : "")}");
                lines.Add(BuildingRole.GetValueOrDefault(kind, ""));
            }
            if (b != null && !constructing)
            {
                // Activity: moving parts running / busy / stopped / paused, and whether its lights are lit.
                var bits = new List<string>();
                if (_ambient.HasMotion(b))
                {
                    float busy = _ambient.BoostLeft(b);
                    if (_ambient.Paused) bits.Add("paused");
                    else if (machines && stage == WearStage.Damaged) bits.Add("stopped");
                    else
                    {
                        string paceNote = "";
                        if (machines)
                        {
                            var notes = new List<string>();
                            if (stage == WearStage.Worn) notes.Add("worn");
                            if (WeatherFx.Current == Weather.Snow) notes.Add("snow");
                            if (notes.Count > 0) paceNote = $" [color=#{dim}]({string.Join(", ", notes)})[/color]";
                        }
                        bits.Add((busy > 0f ? $"[color=#{gold}]bustling {busy:0}s[/color]" : "running") + paceNote);
                    }
                }
                if (_ambient.HasLights(b)) bits.Add(DayCycle.Darkness > 0.35f ? "lights lit" : "lights dim by day");
                if (bits.Count > 0) lines.Add($"Activity: {string.Join(" · ", bits)}");
                if (kind == "Chapel")
                    lines.Add(stage == WearStage.Damaged ? $"Bell: [color=#{dim}]silent (damaged)[/color]"
                        : _ambient.Paused ? $"Bell: [color=#{dim}]paused[/color]"
                        : _ambient.BellRinging(b, out float next) ? $"Bell: [color=#{gold}]ringing[/color]"
                        : $"Bell: next peal in {next:0}s  [color=#{dim}]B rings it[/color]");
                if (kind == "Market")
                    lines.Add(stage == WearStage.Damaged
                        ? $"Stalls: [color=#e0a070]closed (damaged)[/color]"
                        : $"Stalls: {(MarketOpenNow ? "[color=#8fd18a]open[/color]" : "[color=#e0a070]closed[/color]")}  [color=#{dim}]{(_marketMode == MarketMode.Auto ? "auto: open dawn & day" : "forced")}[/color]");

                // Who is on this tile right now (board units, walkers, skirmishers).
                var p = _placed[_selected];
                var here = AllUnits().Where(u => u.Visible
                    && Mathf.Abs(u.GlobalPosition.X - TileCenter(p.Row, p.Col).X) < TileSize / 2f
                    && Mathf.Abs(u.GlobalPosition.Z - TileCenter(p.Row, p.Col).Z) < TileSize / 2f)
                    .Select(u => UnitFactory.Display(u.Kind)).ToList();
                if (here.Count > 0)
                    lines.Add($"On tile: {string.Join(", ", here.Take(3))}{(here.Count > 3 ? $" +{here.Count - 3}" : "")}");
            }
            if (flags.Count > 0) lines.Add(string.Join(", ", flags));
            string tileName = b == null ? "" : TileName(_placed[_selected].Row, _placed[_selected].Col);
            _selectionPanel.SetHeader("Selected", $"[color=#{dim}]{(_placing ? "placing · A / Esc stop" : _training ? "training · I / Esc stop" : $"{(_camera.Focused ? "focused · " : "")}Tab · V · Z focus")}[/color]");
            sel = $"[b][color=#{gold}]{name}[/color][/b]  [color=#{dim}]building · tile {tileName}[/color]\n" +
                  string.Join("\n", lines.Where(l => l != ""));
        }
        _selectionPanel.SetText(sel);

        // ---- encounter
        // Skirmishes are a staff tool (K): a player only sees the card while one is running.
        _encounterPanel.Visible = enc != null || _staff;
        if (enc == null)
        {
            _encounterPanel.SetHeader("Encounter", $"[color=#{dim}]K start[/color]");
            _encounterPanel.SetText($"[color=#{dim}]Press [color=#{gold}]K[/color] to start a 4 v 4 skirmish.[/color]");
            return;
        }
        int pAlive = enc.Combatants.Count(c => c.Team == Team.Player && !c.Down);
        int hAlive = enc.Combatants.Count(c => c.Team == Team.Hostile && !c.Down);
        string pCol = TeamHex(Team.Player), hCol = TeamHex(Team.Hostile);
        string statusCol = enc.State == EncounterState.Over && enc.Winner is Team w ? TeamHex(w) : gold;
        string encounterKey = !_staff ? "" : enc.State == EncounterState.Over ? "K clear · " : "K stop · ";
        _encounterPanel.SetHeader($"Encounter #{enc.Number}", $"[color=#{dim}]{encounterKey}[/color][b][color=#{pCol}]{pAlive}[/color][/b] [color=#{dim}]vs[/color] [b][color=#{hCol}]{hAlive}[/color][/b]");
        var sb = new System.Text.StringBuilder();
        sb.Append($"[b][color=#{statusCol}]{enc.StatusText}[/color][/b]\n");
        sb.Append("[table=3]");
        foreach (var c in enc.Combatants)
        {
            string col = TeamHex(c.Team);
            bool picked = c.Unit == _selUnit;
            string mark = picked ? "▸ " : "";
            string kindName = UnitFactory.Display(c.Unit.Kind);
            string name = c.Down ? $"[color=#{dim}]{mark}{kindName}[/color]" : $"[color=#{col}]{mark}{kindName}[/color]";
            if (picked) name = $"[u]{name}[/u]";
            string hp = $"[color=#{col}]{Encounter.PipText(c.Down ? 0 : c.Hp, c.MaxHp)}[/color]";
            string act = c.Down ? $"[color=#{dim}]down[/color]" : c.Action;
            sb.Append($"[cell]{name}[/cell][cell]{hp}[/cell][cell]{act}[/cell]");
        }
        sb.Append("[/table]\n");
        if (WeatherFx.Current != Weather.Clear)
            sb.Append($"[color=#{dim}]{WeatherFx.Current}: {WeatherFx.WalkSpeed * 100f:0}% speed · {Encounter.RangedHitChance * 100f:0}% ranged hit[/color]");
        else
            sb.Append($"[color=#{dim}]V / click inspect[/color]");
        _encounterPanel.SetText(sb.ToString());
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
        int written = 0, kinds = 0;
        var done = new HashSet<string>();
        foreach (var building in _buildings)
        {
            // One file per kind: the plain wall segment stands for all of them (the corner piece is a board variant).
            if (building.HasMeta("variant") || !done.Add(building.Name)) continue;
            kinds++;
            var stage = Wear.Get(building);
            string suffix = stage == WearStage.Clean ? "" : $"_{stage.ToString().ToLower()}";
            var copy = (Node3D)building.Duplicate();
            if (WriteGlb(copy, $"{dir}/{building.Name}{suffix}.glb")) written++;
        }
        _sky.ReapplyMaterials();
        _hud.Status.Text = $"Exported {written}/{kinds} building .glb to\n{dir}";
        GD.Print(_hud.Status.Text);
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
        // Encounter team rings (the coloured base under each skirmish unit), one file per side.
        int rings = 0;
        foreach (var team in new[] { Team.Player, Team.Hostile })
        {
            var holder = new Node3D { Name = $"TeamRing_{team}" };
            var (ring, _) = Encounter.MakeRing(team, fx: false);
            holder.AddChild(ring);
            if (WriteGlb(holder, $"{dir}/TeamRing_{team}.glb")) rings++;
        }
        _sky.ReapplyMaterials();
        _hud.Status.Text = $"Exported {written}/{UnitFactory.Kinds.Length} unit .glb ({stage}; idle, walk, ready, attack) + {rings} team rings to\n{dir}";
        GD.Print(_hud.Status.Text);
    }

    private bool WriteGlb(Node3D node, string path, System.Action<Node3D> readPreparedModel = null)
    {
        node.Transform = Transform3D.Identity;
        _exportHolder.AddChild(node);
        StripForExport(node);
        readPreparedModel?.Invoke(node);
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
        _unitMarker.Visible = false;
        HideGhost();
        HideUnitGhost();
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var err = GetViewport().GetTexture().GetImage().SavePng(path);
        _ui.Visible = true;
        _selectRing.Visible = true;
        _hud.Status.Text = err == Error.Ok ? $"Saved {path}" : $"PNG save failed: {err}";
        GD.Print(_hud.Status.Text);
    }
}
