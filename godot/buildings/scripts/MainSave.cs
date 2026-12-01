using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Save and load for the prototype board (partial <see cref="Main"/>). F5 / Tools ▸ Save board writes one JSON file;
/// F6 / Tools ▸ Load board reads it back. Nothing here is game data and nothing talks to packages/sim or the server.
///
/// What is saved: buildings placed in build mode (kind, tile, construction progress, wear), units trained in train
/// mode (kind, tile, training progress), the four stores, time of day (exact, plus whether the cycle plays), weather,
/// the wear of every default building, unit wear and the board stance (R).
/// What is not: camera, selection, fires / omens, the skirmish, walkers, the scout's march, cooldowns, market mode.
///
/// The board always opens as the default board; loading is explicit. The file is read and checked in full before
/// anything on the board changes, so a missing, damaged or newer file leaves the board as it was.
/// File: user://board_save.json (on Windows %APPDATA%\Godot\app_userdata\Second Crown Buildings\board_save.json).
/// `-- --save` checks the round trip (and that construction, training, placement and skirmish still work after a load)
/// against its own temporary file in the batch output folder.
/// </summary>
public partial class Main
{
    private const int SaveVersion = 1;
    private const string DefaultSavePath = "user://board_save.json";
    private string _savePath = DefaultSavePath;

    private sealed record SavedBuilding(string Kind, int Row, int Col, float Progress, WearStage Wear);
    private sealed record SavedUnit(string Kind, int Row, int Col, float Progress, float? Yaw);
    private sealed record SavedWear(int Row, int Col, WearStage Wear);
    private sealed record BoardSave(
        Dictionary<string, int> Stores, float Time, Weather Weather, bool Playing, WearStage UnitWear, bool CombatReady,
        List<SavedWear> Wear, List<SavedBuilding> Buildings, List<SavedUnit> Units);

    private sealed class SaveFormatException : System.Exception
    {
        public SaveFormatException(string message, string title = "Save file is damaged") : base(message) => Title = title;
        public string Title { get; }
    }

    /// <summary>Absolute path of the save file on this machine (shown in tooltips and messages).</summary>
    private string SaveFileOnDisk => ProjectSettings.GlobalizePath(_savePath);
    private VBoxContainer _saveTools;
    private Button _saveButton, _loadButton;

    // ---------------------------------------------------------------- UI

    /// <summary>Tools tab: Save board (F5) and Load board (F6).</summary>
    private void BuildSaveUi(VBoxContainer tools)
    {
        _saveTools = tools;
        var row = GameHud.Row(tools);
        _saveButton = Btn(row, () => SaveBoard(), "F5", "Save board · F5");
        _loadButton = Btn(row, () => LoadBoard(), "F6", "Load board · F6");
        _saveButton.Alignment = _loadButton.Alignment = HorizontalAlignment.Center;
        _saveButton.TooltipText = $"F5 · Save buildings, units, stores, time and weather to\n{SaveFileOnDisk}";
        _loadButton.TooltipText = $"F6 · Replace the current board using\n{SaveFileOnDisk}";
    }

    /// <summary>Toast under the top strip, the dock status line and the console.</summary>
    private void ReportSave(string title, string message, bool? ok, string diagnostic = null)
    {
        _hud.Toast(title, message, ok);
        _hud.Status.Text = title;
        string log = $"{title} · {message}\n{SaveFileOnDisk}";
        if (ok == false) GD.PushWarning($"{log}\n{diagnostic}");
        else GD.Print(log);
    }

    // ---------------------------------------------------------------- save

    /// <summary>The board as the save file's JSON object (also the "board" part of a visit card, MainVisit).</summary>
    private Godot.Collections.Dictionary BoardSaveData()
    {
        var stores = new Godot.Collections.Dictionary();
        foreach (var s in GameHud.StoreNames) stores[s] = _hud.Get(s);

        var builtNodes = _built.Select(r => r.Node).ToHashSet();
        var wear = new Godot.Collections.Array();
        foreach (var p in _placed.Where(p => !builtNodes.Contains(p.Node)))
            wear.Add(new Godot.Collections.Dictionary
            {
                ["row"] = p.Row, ["col"] = p.Col, ["kind"] = (string)p.Node.Name, ["wear"] = Wear.Get(p.Node).ToString().ToLower(),
            });

        var buildings = new Godot.Collections.Array();
        foreach (var r in _built)
        {
            float progress = _sites.TryGetValue(r.Node, out var site) && IsInstanceValid(site) ? site.Progress : 1f;
            buildings.Add(new Godot.Collections.Dictionary
            {
                ["kind"] = (string)r.Node.Name, ["row"] = r.Row, ["col"] = r.Col,
                ["progress"] = progress, ["wear"] = Wear.Get(r.Node).ToString().ToLower(),
            });
        }

        var units = new Godot.Collections.Array();
        foreach (var r in _trained)
        {
            float progress = _drills.TryGetValue(r.Unit, out var drill) && IsInstanceValid(drill) ? drill.Progress : 1f;
            units.Add(new Godot.Collections.Dictionary
            {
                ["kind"] = r.Unit.Kind, ["row"] = r.Row, ["col"] = r.Col, ["progress"] = progress,
                ["yaw"] = r.Unit.RotationDegrees.Y,
            });
        }

        var data = new Godot.Collections.Dictionary
        {
            ["version"] = SaveVersion,
            ["savedAt"] = Time.GetDatetimeStringFromSystem(),
            ["stores"] = stores,
            ["sky"] = new Godot.Collections.Dictionary
            {
                ["time"] = DayCycle.Time, ["phase"] = _sky.Phase.ToString().ToLower(),
                ["weather"] = _sky.Weather.ToString().ToLower(), ["playing"] = _sky.Playing,
            },
            ["unitWear"] = _unitWear.ToString().ToLower(),
            ["combatReady"] = _combatReady,
            ["wear"] = wear,
            ["buildings"] = buildings,
            ["units"] = units,
        };
        return data;
    }

    /// <summary>F5: writes the board to the save file. Returns false (and says why) if the file could not be written.</summary>
    private bool SaveBoard()
    {
        if (VisitRefuses()) return false;
        if (_researchSpending || _guildDonating || _guildReportingStores)
        {
            _hud.Toast(_researchSpending ? "Research payment pending" : _guildDonating ? "Donation pending" : "Store report pending",
                "Save after the service replies.", null);
            return false;
        }
        var data = BoardSaveData();

        // Write next to the save first, then swap it in, so a failed write never leaves half a file behind.
        string path = SaveFileOnDisk;
        string tmp = $"{path}.{System.Guid.NewGuid():N}.tmp";
        try
        {
            System.IO.Directory.CreateDirectory(path.GetBaseDir());
            System.IO.File.WriteAllText(tmp, Json.Stringify(data, "  "));
            System.IO.File.Move(tmp, path, overwrite: true);
        }
        catch (System.Exception e) when (e is System.IO.IOException or System.UnauthorizedAccessException)
        {
            ReportSave("Could not save", "Check file access and try again.", false, e.Message);
            return false;
        }
        finally
        {
            if (FileAccess.FileExists(tmp)) DirAccess.RemoveAbsolute(tmp);
        }
        ReportSave("Board saved", Counted(), true);
        return true;
    }

    // ---------------------------------------------------------------- load

    /// <summary>
    /// F6: reads the save file and restores the board. Returns false (and says why) when there is no save or it cannot
    /// be read; the board is not touched in that case.
    /// </summary>
    private bool LoadBoard()
    {
        if (VisitRefuses()) return false;
        if (_researchSpending || _guildDonating || _guildReportingStores)
        {
            _hud.Toast(_researchSpending ? "Research payment pending" : _guildDonating ? "Donation pending" : "Store report pending",
                "Load after the service replies.", null);
            return false;
        }
        string path = SaveFileOnDisk;
        if (!FileAccess.FileExists(path))
        {
            ReportSave("No save yet", "Press F5 to save this board.", null);
            return false;
        }
        string text;
        using (var f = FileAccess.Open(path, FileAccess.ModeFlags.Read))
        {
            if (f == null)
            {
                ReportSave("Could not open save", "Check file access and try again.", false, FileAccess.GetOpenError().ToString());
                return false;
            }
            text = f.GetAsText();
        }
        var json = new Json();
        if (json.Parse(text) != Error.Ok)
        {
            ReportSave("Save file is damaged", "Your current board is still open.", false, $"Line {json.GetErrorLine()}: {json.GetErrorMessage()}");
            return false;
        }
        BoardSave save;
        try
        {
            save = ReadSave(json.Data);
        }
        catch (SaveFormatException e)
        {
            ReportSave(e.Title, "Your current board is still open.", false, e.Message);
            return false;
        }
        ApplySave(save);
        ReportSave("Board loaded", Counted(), true);
        return true;
    }

    /// <summary>Checks and converts the parsed JSON; throws <see cref="SaveFormatException"/> on anything unexpected.</summary>
    private BoardSave ReadSave(Variant root)
    {
        var d = Obj(root, "save");
        int version = Int(Field(d, "version"), "version");
        if (version > SaveVersion)
            throw new SaveFormatException($"version {version} is newer than this build reads ({SaveVersion})", "Save needs a newer build");
        if (version < 1) throw new SaveFormatException($"unknown version {version}");

        var storesIn = Obj(Field(d, "stores"), "stores");
        var stores = new Dictionary<string, int>();
        foreach (var s in GameHud.StoreNames)
        {
            int amount = Int(Field(storesIn, s), $"stores.{s}");
            if (amount < 0) throw new SaveFormatException($"'stores.{s}' cannot be negative");
            stores[s] = amount;
        }

        var sky = Obj(Field(d, "sky"), "sky");
        float time = (float)(Num(Field(sky, "time"), "sky.time") % 4d);
        var weather = Enum<Weather>(Field(sky, "weather"), "sky.weather");
        bool playing = sky.TryGetValue("playing", out var pl) && Bool(pl, "sky.playing");

        var unitWear = d.TryGetValue("unitWear", out var uw) ? Enum<WearStage>(uw, "unitWear") : WearStage.Clean;
        bool ready = d.TryGetValue("combatReady", out var cr) && Bool(cr, "combatReady");

        var builtNodes = _built.Select(r => r.Node).ToHashSet();
        var defaultTiles = _placed.Where(p => !builtNodes.Contains(p.Node)).Select(p => (p.Row, p.Col)).ToHashSet();
        var wornTiles = new HashSet<(int, int)>();
        var wear = new List<SavedWear>();
        if (d.TryGetValue("wear", out var wv))
            foreach (var item in Arr(wv, "wear"))
            {
                var w = Obj(item, "wear[]");
                var (row, col) = Tile(w, "wear");
                if (!defaultTiles.Contains((row, col)) || !wornTiles.Add((row, col)))
                    throw new SaveFormatException($"unexpected wear entry at {TileName(row, col)}");
                wear.Add(new SavedWear(row, col, Enum<WearStage>(Field(w, "wear"), "wear.wear")));
            }

        var occupied = new HashSet<(int, int)>(defaultTiles);
        (int Row, int Col) ClaimTile(Godot.Collections.Dictionary item, string what)
        {
            var (row, col) = Tile(item, what);
            if (!occupied.Add((row, col)) || PropAtTile(row, col) != null)
                throw new SaveFormatException($"more than one occupant at {TileName(row, col)}");
            return (row, col);
        }
        var buildings = new List<SavedBuilding>();
        foreach (var item in Arr(Field(d, "buildings"), "buildings"))
        {
            var b = Obj(item, "buildings[]");
            string kind = Str(Field(b, "kind"), "buildings.kind");
            if (!BuildKinds.Contains(kind)) throw new SaveFormatException($"'{kind}' is not a building build mode can place");
            var (row, col) = ClaimTile(b, "buildings");
            float progress = ReadProgress(b, "buildings.progress");
            var stage = b.TryGetValue("wear", out var bw) ? Enum<WearStage>(bw, "buildings.wear") : WearStage.Clean;
            buildings.Add(new SavedBuilding(kind, row, col, progress, stage));
        }

        var units = new List<SavedUnit>();
        foreach (var item in Arr(Field(d, "units"), "units"))
        {
            var u = Obj(item, "units[]");
            string kind = Str(Field(u, "kind"), "units.kind");
            if (!UnitFactory.Kinds.Contains(kind)) throw new SaveFormatException($"'{kind}' is not a unit kind");
            var (row, col) = ClaimTile(u, "units");
            float? yaw = u.TryGetValue("yaw", out var yv) ? (float)(Num(yv, "units.yaw") % 360d) : null;
            units.Add(new SavedUnit(kind, row, col, ReadProgress(u, "units.progress"), yaw));
        }
        return new BoardSave(stores, time, weather, playing, unitWear, ready, wear, buildings, units);
    }

    /// <summary>Replaces the board's placed buildings, trained units, stores, sky and wear with the validated save.</summary>
    private void ApplySave(BoardSave save)
    {
        // Leave any tool, drop the skirmish and transient events, forget the selection.
        if (_placing) StopPlacing();
        if (_training) StopTraining();
        if (_encounter != null && IsInstanceValid(_encounter)) ToggleEncounter();
        ClearFires();
        foreach (var omen in _tileOmens.Values) if (IsInstanceValid(omen)) omen.End();
        _tileOmens.Clear();
        if (_unitOmen != null && IsInstanceValid(_unitOmen)) _unitOmen.End();
        _unitOmen = null;
        _omenUnit = -1;
        _follow = null;
        if (_unitSelected) ClearUnitSelection();
        _lastAction.Clear();

        while (_built.Count > 0) RemoveNewestBuilt(fx: false);
        while (_trained.Count > 0) RemoveNewestTrained(fx: false);

        _lastWeather = save.Weather;
        WeatherFx.Apply(GetTree(), save.Weather, instant: true);
        _sky.Restore(save.Time, save.Weather, save.Playing);
        _clock.Jump(DayCycle.Time);

        // Stance and unit wear first, so the units trained below start in them.
        if (_combatReady != save.CombatReady) ToggleReady();
        _unitWear = save.UnitWear;
        foreach (var u in AllUnits()) Wear.Apply(u, _unitWear);

        foreach (var w in save.Wear)
        {
            var p = _placed.FirstOrDefault(x => x.Row == w.Row && x.Col == w.Col);
            if (p.Node != null) Wear.Apply(p.Node, w.Wear);
        }

        foreach (var b in save.Buildings)
        {
            var node = PlaceBuilding(b.Kind, b.Row, b.Col, b.Progress, select: false);
            Wear.Apply(node, b.Wear);
        }
        foreach (var u in save.Units) TrainUnit(u.Kind, u.Row, u.Col, u.Progress, select: false, yaw: u.Yaw);

        foreach (var (store, amount) in save.Stores) _hud.Set(store, amount);
        _storesNote.Text = "";

        _marketOpenShown = null;
        ApplyMarket();
        _buildNote = _trainNote = "";
        _selected = Mathf.Max(0, _placed.FindIndex(p => p.Node.Name == "Keep"));
        _unitSelected = false;
        MoveSelectRing();
        PublishKingdom();
        RefreshUi();
    }

    private string Counted() =>
        $"{_built.Count} placed building{(_built.Count == 1 ? "" : "s")} · {_trained.Count} recruited unit{(_trained.Count == 1 ? "" : "s")}";

    // ---------------------------------------------------------------- JSON helpers

    private static Variant Field(Godot.Collections.Dictionary d, string key) =>
        d.TryGetValue(key, out var v) ? v : throw new SaveFormatException($"missing '{key}'");

    private static Godot.Collections.Dictionary Obj(Variant v, string what) =>
        v.VariantType == Variant.Type.Dictionary ? v.AsGodotDictionary() : throw new SaveFormatException($"'{what}' should be an object");

    private static Godot.Collections.Array Arr(Variant v, string what) =>
        v.VariantType == Variant.Type.Array ? v.AsGodotArray() : throw new SaveFormatException($"'{what}' should be a list");

    private static double Num(Variant v, string what)
    {
        if (v.VariantType is Variant.Type.Float or Variant.Type.Int)
        {
            double number = v.AsDouble();
            if (double.IsFinite(number)) return number;
        }
        throw new SaveFormatException($"'{what}' should be a finite number");
    }

    private static int Int(Variant v, string what)
    {
        double number = Num(v, what);
        if (number < int.MinValue || number > int.MaxValue || number != System.Math.Truncate(number))
            throw new SaveFormatException($"'{what}' should be a whole number in range");
        return (int)number;
    }

    private static float ReadProgress(Godot.Collections.Dictionary item, string what)
    {
        double progress = item.TryGetValue("progress", out var v) ? Num(v, what) : 1d;
        if (progress < 0d || progress > 1d) throw new SaveFormatException($"'{what}' should be between 0 and 1");
        return (float)progress;
    }

    private static bool Bool(Variant v, string what) =>
        v.VariantType == Variant.Type.Bool ? v.AsBool() : throw new SaveFormatException($"'{what}' should be true or false");

    private static string Str(Variant v, string what) =>
        v.VariantType == Variant.Type.String ? v.AsString() : throw new SaveFormatException($"'{what}' should be text");

    private static T Enum<T>(Variant v, string what) where T : struct, System.Enum =>
        System.Enum.TryParse<T>(Str(v, what), true, out var value) && System.Enum.IsDefined(value)
            ? value : throw new SaveFormatException($"'{what}' has an unknown value '{v}'");

    private static (int Row, int Col) Tile(Godot.Collections.Dictionary d, string what)
    {
        int row = Int(Field(d, "row"), $"{what}.row"), col = Int(Field(d, "col"), $"{what}.col");
        if (row < 0 || row >= Rows || col < 0 || col >= Cols) throw new SaveFormatException($"{what} tile ({row}, {col}) is off the board");
        return (row, col);
    }

    // ---------------------------------------------------------------- batch check

    /// <summary>
    /// `-- --save`: round-trips a board through a separate check file, then checks that construction, training,
    /// placement, skirmish and the other board keys still work after a load, and that a damaged file is refused.
    /// </summary>
    private async void BatchSave()
    {
        string dir = ExportDir();
        _savePath = $"{dir}/board_save_check_{System.Guid.NewGuid():N}.json";
        bool passed = true;
        void Check(bool condition, string description)
        {
            if (condition) return;
            GD.PushError($"Save check failed: {description}");
            passed = false;
        }
        async Task Seconds(float s)
        {
            for (float t = 0f; t < s; t += (float)GetProcessDeltaTime()) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/save_{name}.png";
            var error = GetViewport().GetTexture().GetImage().SavePng(path);
            Check(error == Error.Ok, $"save {path}: {error}");
            if (error == Error.Ok) GD.Print($"Saved {path}");
        }
        void KeyPress(Key key, bool shift = false)
        {
            GetViewport().PushInput(new InputEventKey { Keycode = key, Pressed = true, ShiftPressed = shift });
            GetViewport().PushInput(new InputEventKey { Keycode = key, Pressed = false, ShiftPressed = shift });
        }
        void Click(Vector2 at)
        {
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = true });
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = false });
        }
        void ClickTile(int row, int col)
        {
            _mouseOverride = _camera.UnprojectPosition(TileCenter(row, col));
            Click(_mouseOverride.Value);
        }
        void Select(string kind)
        {
            _selected = _placed.FindIndex(p => p.Node.Name == kind);
            _unitSelected = false;
            MoveSelectRing();
            RefreshUi();
        }
        bool SceneryShown(int row, int col) =>
            GetNode<Node3D>($"Board/Tile_{row}_{col}").GetChildren().OfType<Node3D>()
                .Any(n => n.Name != "Ground" && n.Visible && !_buildings.Contains(n) && !n.HasMeta("fx"));
        Node3D BuiltAt(int row, int col) => _built.FirstOrDefault(r => r.Row == row && r.Col == col).Node;

        _sky.JumpTo(DayPhase.Day);
        _hud.ShowTab(_saveTools);
        await Seconds(0.3f);

        // No save yet: the normal board and its six free tiles are ready for play.
        int food0 = _hud.Get("Food");
        int startingBuildings = _placed.Count;
        KeyPress(Key.F6);
        Check(_hud.ToastText == "No save yet" && _built.Count == 0 && _trained.Count == 0
              && _placed.Count == startingBuildings && _hud.Get("Food") == food0 && WeatherFx.Current == Weather.Clear,
            "F6 without a save reports it and keeps the default board");
        Check(_hud.Dock.Size.X <= GameHud.DockWidth + 1 && _saveButton.IsVisibleInTree() && _loadButton.IsVisibleInTree(),
            "both save buttons fit the Tools dock");
        foreach (var (row, col) in new[] { (3, 3), (3, 4), (5, 0), (5, 2), (5, 3), (5, 4) })
            Check(PlacementTileAt(_camera.UnprojectPosition(TileCenter(row, col)), out int r, out int c)
                  && (r, c) == (row, col) && BlockReason(row, col) == null, $"{TileName(row, col)} is free with the Tools dock open");
        Click(_saveButton.GetGlobalRect().GetCenter());
        Check(FileAccess.FileExists(SaveFileOnDisk) && _hud.ToastText == "Board saved", "the Tools button saves the default board");
        await Shot("day_saved");
        var dock = _hud.Dock.GetGlobalRect();
        Check(!TileAt(new Vector2(dock.End.X - 1f, dock.Position.Y + 1f), out _, out _)
            && _selectionPanel.Panel.Size.Y < 260f, "the Tools dock and Selected card clear the default board");

        // Build a board with finished pieces and active sites.
        _buildKind = System.Array.IndexOf(BuildKinds, "Chapel");
        KeyPress(Key.A);
        await Seconds(0.2f);
        ClickTile(3, 3);
        _trainKind = System.Array.IndexOf(UnitFactory.Kinds, "Spearman");
        KeyPress(Key.I);
        await Seconds(0.2f);
        ClickTile(3, 4);
        await Seconds(3.8f);
        Check(_built.Count == 1 && _sites.Count == 0 && _trained.Count == 1 && _drills.Count == 0, "Chapel built and Spearman trained");
        KeyPress(Key.Escape);
        _mouseOverride = null;

        // Stores, sky, wear and stance.
        KeyPress(Key.Equal);
        KeyPress(Key.Equal);
        KeyPress(Key.Key3);
        KeyPress(Key.N);
        await Seconds(2.3f);
        Select("Farm");
        KeyPress(Key.G);
        KeyPress(Key.U);
        KeyPress(Key.R);
        Check(DayCycle.Phase == DayPhase.Night && WeatherFx.Current == Weather.Snow, "snowy night before saving");

        _buildKind = System.Array.IndexOf(BuildKinds, "Mint");
        KeyPress(Key.A);
        await Seconds(0.2f);
        ClickTile(5, 3);
        _trainKind = System.Array.IndexOf(UnitFactory.Kinds, "Knight");
        KeyPress(Key.I);
        await Seconds(0.2f);
        ClickTile(5, 0);
        await Seconds(1.0f);
        KeyPress(Key.Escape);
        _mouseOverride = null;
        Check(_sites.Count == 1 && _drills.Count == 1, "the save has both a construction site and a drill");
        if (_sites.Count != 1 || _drills.Count != 1)
        {
            DirAccess.RemoveAbsolute(SaveFileOnDisk);
            GetTree().Quit(1);
            return;
        }

        _sky.Restore(3.15f, Weather.Snow, playing: true);
        var storesAtSave = GameHud.StoreNames.ToDictionary(s => s, s => _hud.Get(s));
        foreach (var (store, amount) in storesAtSave) _hud.Set(store, amount);
        float timeAtSave = DayCycle.Time;
        float mintProgress = _sites.Values.Single().Progress;
        float knightProgress = _drills.Values.Single().Progress;
        var mintScale = BuiltAt(5, 3).Scale;
        var spearTransform = _trained[0].Unit.GlobalTransform;

        KeyPress(Key.H);
        KeyPress(Key.F5);
        Check(FileAccess.FileExists(SaveFileOnDisk) && _hud.ToastText == "Board saved" && !_hud.Dock.Visible,
            "F5 replaces the save and confirms it with the dock hidden");
        await Shot("saved");
        KeyPress(Key.H);
        string savedText = FileAccess.GetFileAsString(SaveFileOnDisk);
        if (System.OperatingSystem.IsWindows())
        {
            using (System.IO.File.Open(SaveFileOnDisk, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.Read))
                Check(!SaveBoard() && _hud.ToastText == "Could not save", "saving reports a locked destination");
            Check(FileAccess.GetFileAsString(SaveFileOnDisk) == savedText, "a failed replacement leaves the previous save intact");
        }

        // Change everything.
        KeyPress(Key.Backspace);
        KeyPress(Key.Backspace);
        KeyPress(Key.I);
        KeyPress(Key.Backspace);
        KeyPress(Key.Backspace);
        KeyPress(Key.Escape);
        KeyPress(Key.Key1);
        _sky.JumpTo(DayPhase.Day);
        KeyPress(Key.Minus);
        Select("Farm");
        KeyPress(Key.G);
        KeyPress(Key.U);
        KeyPress(Key.R);
        KeyPress(Key.K);
        KeyPress(Key.Q);
        _hud.ShowTab(_saveTools);
        await Seconds(0.3f);
        Check(_built.Count == 0 && _trained.Count == 0 && SceneryShown(3, 3) && _encounter != null, "board changed before loading");

        // Load twice in a row (the second load replaces the first's nodes on the same tiles in one frame).
        Click(_loadButton.GetGlobalRect().GetCenter());
        Check(_hud.ToastText == "Board loaded", "the Tools button loads the board");
        KeyPress(Key.F6);
        Check(_hud.ToastText == "Board loaded", "F6 confirms the load");
        Check(_encounter == null, "loading clears the skirmish");
        var chapel = BuiltAt(3, 3);
        var mint = BuiltAt(5, 3);
        Check(_built.Count == 2 && chapel?.Name == "Chapel" && !_sites.ContainsKey(chapel) && _ambient.HasMotion(chapel),
            "the Chapel comes back finished with its bell running");
        Check(mint?.Name == "Mint" && _sites.TryGetValue(mint, out var mintSite) && Mathf.Abs(mintSite.Progress - mintProgress) < 0.01f
              && mint.Scale.IsEqualApprox(mintScale), "the Mint immediately restores its saved construction pose");
        Check(_hiddenScenery.TryGetValue((3, 3), out var hidden) && !_buildings.Contains(hidden) && !SceneryShown(3, 3),
            "the loaded Chapel hides its tile's scenery (and remembers the scenery, not a building)");
        var spear = _trained.Count == 2 ? _trained[0].Unit : null;
        var knight = _trained.Count == 2 ? _trained[1].Unit : null;
        Check(spear?.Kind == "Spearman" && spear.Name == "TrainedSpearman1" && !_drills.ContainsKey(spear)
              && spear.GlobalTransform.IsEqualApprox(spearTransform), "the Spearman keeps its name, tile and facing after both loads");
        Check(knight?.Kind == "Knight" && _drills.TryGetValue(knight, out var drill) && Mathf.Abs(drill.Progress - knightProgress) < 0.01f,
            "the Knight resumes its saved drill");
        Check(GameHud.StoreNames.All(s => _hud.Get(s) == storesAtSave[s]), "stores match the save");
        Check(WeatherFx.Current == Weather.Snow && _sky.Weather == Weather.Snow && Mathf.Abs(DayCycle.Time - timeAtSave) < 0.01f
              && DayCycle.Phase == DayPhase.Night && _sky.Playing, "weather, exact time and cycle state match the save");
        Check(Wear.Get(Building("Farm")) == WearStage.Worn && _unitWear == WearStage.Worn && _combatReady && spear != null && spear.CombatReady,
            "building wear, unit wear and stance match the save");
        await Seconds(0.3f);
        KeyPress(Key.Home);
        await Shot("loaded");

        // Construction finishes after a load.
        await Seconds(3.2f);
        Check(mint != null && !_sites.ContainsKey(mint) && _ambient.HasMotion(mint), "the loaded Mint finishes construction and its press runs");
        Check(knight != null && !_drills.ContainsKey(knight) && knight.CombatReady, "the loaded Knight finishes training in the saved stance");

        // Placement and training still work after a load.
        _buildKind = System.Array.IndexOf(BuildKinds, "Farm");
        KeyPress(Key.A);
        await Seconds(0.2f);
        ClickTile(5, 4);
        Check(_built.Count == 3 && _sites.Count == 1, "build placement places a new Farm after the load");
        ClickTile(3, 3);
        Check(_built.Count == 3 && _hoverBlock?.Contains("Chapel") == true, "the loaded Chapel blocks its tile");
        KeyPress(Key.I);
        await Seconds(0.2f);
        ClickTile(5, 2);
        Check(_trained.Count == 3 && _drills.Count == 1, "training places a new unit after the load");
        await Seconds(3.8f);
        Check(_sites.Count == 0 && _drills.Count == 0, "the new Farm and unit finish after the load");
        KeyPress(Key.Escape);
        _mouseOverride = null;

        // Skirmish and other keys.
        KeyPress(Key.K);
        await Seconds(1.5f);
        Check(_encounter != null && IsInstanceValid(_encounter) && _encounter.Combatants.Count > 0, "K starts a skirmish after the load");
        KeyPress(Key.K);
        Check(_encounter == null, "K clears the skirmish");
        Select("Market");
        KeyPress(Key.Tab);
        Check(!_unitSelected, "Tab still selects buildings");
        KeyPress(Key.V);
        Check(_unitSelected, "V still selects units");
        KeyPress(Key.Escape);
        KeyPress(Key.Key2);
        Check(WeatherFx.Current == Weather.Rain, "2 still switches weather");
        Select("LumberCamp");
        int wood = _hud.Get("Wood");
        KeyPress(Key.Key5);
        Check(_hud.Get("Wood") >= wood + 40, "5 still runs a building action");

        // Undo removes loaded buildings and brings the scenery back.
        KeyPress(Key.Backspace);
        KeyPress(Key.Backspace);
        KeyPress(Key.Backspace);
        Check(_built.Count == 0, "Backspace removes the loaded and new buildings");
        foreach (var (row, col) in new[] { (3, 3), (5, 3), (5, 4) })
            Check(SceneryShown(row, col), $"Backspace brings back the scenery on {TileName(row, col)}");

        // A damaged file is refused and the board is left alone.
        System.IO.File.WriteAllText(SaveFileOnDisk, "{ \"version\": 1, \"stores\": ");
        int trainedBefore = _trained.Count;
        KeyPress(Key.F6);
        Check(_hud.ToastText.Contains("damaged") && _built.Count == 0 && _trained.Count == trainedBefore, "a damaged save is refused without touching the board");
        var saved = Json.ParseString(savedText).AsGodotDictionary();
        var legacyUnits = saved["units"].AsGodotArray();
        foreach (var u in legacyUnits) u.AsGodotDictionary().Remove("yaw");
        Check(ReadSave(saved).Units.All(u => u.Yaw == null), "older version 1 saves without facing still parse");
        legacyUnits.Add(legacyUnits[0]);
        System.IO.File.WriteAllText(SaveFileOnDisk, Json.Stringify(saved));
        KeyPress(Key.F6);
        Check(_hud.ToastText.Contains("damaged") && _built.Count == 0 && _trained.Count == trainedBefore,
            "duplicate saved tiles are refused without a partial load");
        await Shot("refused");
        saved["version"] = SaveVersion + 1;
        System.IO.File.WriteAllText(SaveFileOnDisk, Json.Stringify(saved));
        KeyPress(Key.F6);
        Check(_hud.ToastText == "Save needs a newer build" && _trained.Count == trainedBefore, "newer saves get a specific message");
        DirAccess.RemoveAbsolute(SaveFileOnDisk);

        if (passed) GD.Print("Save checks passed: save, load, resume construction/training, placement, skirmish, keys, refusals.");
        GetTree().Quit(passed ? 0 : 1);
    }
}
