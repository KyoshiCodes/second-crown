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
/// against a separate file, user://board_save_check.json, so it never touches your own save.
/// </summary>
public partial class Main
{
    private const int SaveVersion = 1;
    private const string DefaultSavePath = "user://board_save.json";
    private string _savePath = DefaultSavePath;

    private sealed record SavedBuilding(string Kind, int Row, int Col, float Progress, WearStage Wear);
    private sealed record SavedUnit(string Kind, int Row, int Col, float Progress);
    private sealed record SavedWear(int Row, int Col, WearStage Wear);
    private sealed record BoardSave(
        Dictionary<string, int> Stores, float Time, Weather Weather, bool Playing, WearStage UnitWear, bool CombatReady,
        List<SavedWear> Wear, List<SavedBuilding> Buildings, List<SavedUnit> Units);

    private sealed class SaveFormatException : System.Exception
    {
        public SaveFormatException(string message) : base(message) { }
    }

    /// <summary>Absolute path of the save file on this machine (shown in tooltips and messages).</summary>
    private string SaveFileOnDisk => ProjectSettings.GlobalizePath(_savePath);

    // ---------------------------------------------------------------- UI

    /// <summary>Tools tab: Save board (F5) and Load board (F6).</summary>
    private void BuildSaveUi(VBoxContainer tools)
    {
        var row = GameHud.Row(tools);
        var save = Btn(row, () => SaveBoard(), "F5", "Save board");
        var load = Btn(row, () => LoadBoard(), "F6", "Load board");
        save.Alignment = load.Alignment = HorizontalAlignment.Center;
        save.TooltipText = $"Shortcut: F5 — buildings, units, stores, time and weather to\n{SaveFileOnDisk}";
        load.TooltipText = $"Shortcut: F6 — restore the board from\n{SaveFileOnDisk}";
    }

    /// <summary>Toast under the top strip, the dock status line and the console.</summary>
    private void ReportSave(string text, bool ok, string detail = null)
    {
        _hud.Toast(text, ok);
        _hud.Status.Text = detail == null ? text : $"{text}\n{detail}";
        if (ok) GD.Print(_hud.Status.Text);
        else GD.PushWarning(_hud.Status.Text);
    }

    // ---------------------------------------------------------------- save

    /// <summary>F5: writes the board to the save file. Returns false (and says why) if the file could not be written.</summary>
    private bool SaveBoard()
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

        // Write next to the save first, then swap it in, so a failed write never leaves half a file behind.
        string path = SaveFileOnDisk;
        string tmp = path + ".tmp";
        DirAccess.MakeDirRecursiveAbsolute(path.GetBaseDir());
        using (var f = FileAccess.Open(tmp, FileAccess.ModeFlags.Write))
        {
            if (f == null)
            {
                ReportSave("Save failed", false, $"Could not open {tmp}: {FileAccess.GetOpenError()}");
                return false;
            }
            f.StoreString(Json.Stringify(data, "  "));
            f.Flush();
            if (f.GetError() != Error.Ok)
            {
                ReportSave("Save failed", false, $"Could not write {tmp}: {f.GetError()}");
                return false;
            }
        }
        if (FileAccess.FileExists(path)) DirAccess.RemoveAbsolute(path);
        var err = DirAccess.RenameAbsolute(tmp, path);
        if (err != Error.Ok)
        {
            ReportSave("Save failed", false, $"Could not move the save into place ({err}): {path}");
            return false;
        }
        ReportSave($"Board saved · {Counted()}", true, path);
        return true;
    }

    // ---------------------------------------------------------------- load

    /// <summary>
    /// F6: reads the save file and restores the board. Returns false (and says why) when there is no save or it cannot
    /// be read; the board is not touched in that case.
    /// </summary>
    private bool LoadBoard()
    {
        string path = SaveFileOnDisk;
        if (!FileAccess.FileExists(path))
        {
            ReportSave("No save yet · press F5 to save", false, path);
            return false;
        }
        string text;
        using (var f = FileAccess.Open(path, FileAccess.ModeFlags.Read))
        {
            if (f == null)
            {
                ReportSave("Load failed · could not open the save", false, $"{path}: {FileAccess.GetOpenError()}");
                return false;
            }
            text = f.GetAsText();
        }
        var json = new Json();
        if (json.Parse(text) != Error.Ok)
        {
            ReportSave("Load failed · save file is damaged", false, $"{path}: line {json.GetErrorLine()}: {json.GetErrorMessage()}");
            return false;
        }
        BoardSave save;
        try
        {
            save = ReadSave(json.Data);
        }
        catch (SaveFormatException e)
        {
            ReportSave("Load failed · save file is damaged", false, $"{path}: {e.Message}");
            return false;
        }
        int skipped = ApplySave(save);
        ReportSave($"Board loaded · {Counted()}", true,
            skipped > 0 ? $"{path}\n{skipped} saved building(s) skipped: their tile is taken." : path);
        return true;
    }

    /// <summary>Checks and converts the parsed JSON; throws <see cref="SaveFormatException"/> on anything unexpected.</summary>
    private static BoardSave ReadSave(Variant root)
    {
        var d = Obj(root, "save");
        int version = Int(Field(d, "version"), "version");
        if (version > SaveVersion) throw new SaveFormatException($"version {version} is newer than this build reads ({SaveVersion})");
        if (version < 1) throw new SaveFormatException($"unknown version {version}");

        var storesIn = Obj(Field(d, "stores"), "stores");
        var stores = new Dictionary<string, int>();
        foreach (var s in GameHud.StoreNames)
            if (storesIn.TryGetValue(s, out var v)) stores[s] = Mathf.Max(0, Int(v, $"stores.{s}"));

        var sky = Obj(Field(d, "sky"), "sky");
        float time = (float)Num(Field(sky, "time"), "sky.time");
        var weather = Enum<Weather>(Field(sky, "weather"), "sky.weather");
        bool playing = sky.TryGetValue("playing", out var pl) && Bool(pl, "sky.playing");

        var unitWear = d.TryGetValue("unitWear", out var uw) ? Enum<WearStage>(uw, "unitWear") : WearStage.Clean;
        bool ready = d.TryGetValue("combatReady", out var cr) && Bool(cr, "combatReady");

        var wear = new List<SavedWear>();
        if (d.TryGetValue("wear", out var wv))
            foreach (var item in Arr(wv, "wear"))
            {
                var w = Obj(item, "wear[]");
                wear.Add(new SavedWear(Int(Field(w, "row"), "wear.row"), Int(Field(w, "col"), "wear.col"), Enum<WearStage>(Field(w, "wear"), "wear.wear")));
            }

        var buildings = new List<SavedBuilding>();
        foreach (var item in Arr(Field(d, "buildings"), "buildings"))
        {
            var b = Obj(item, "buildings[]");
            string kind = Str(Field(b, "kind"), "buildings.kind");
            if (!BuildKinds.Contains(kind)) throw new SaveFormatException($"'{kind}' is not a building build mode can place");
            var (row, col) = Tile(b, "buildings");
            float progress = b.TryGetValue("progress", out var pv) ? (float)Num(pv, "buildings.progress") : 1f;
            var stage = b.TryGetValue("wear", out var bw) ? Enum<WearStage>(bw, "buildings.wear") : WearStage.Clean;
            buildings.Add(new SavedBuilding(kind, row, col, Mathf.Clamp(progress, 0f, 1f), stage));
        }

        var units = new List<SavedUnit>();
        foreach (var item in Arr(Field(d, "units"), "units"))
        {
            var u = Obj(item, "units[]");
            string kind = Str(Field(u, "kind"), "units.kind");
            if (!UnitFactory.Kinds.Contains(kind)) throw new SaveFormatException($"'{kind}' is not a unit kind");
            var (row, col) = Tile(u, "units");
            float progress = u.TryGetValue("progress", out var pv) ? (float)Num(pv, "units.progress") : 1f;
            units.Add(new SavedUnit(kind, row, col, Mathf.Clamp(progress, 0f, 1f)));
        }
        return new BoardSave(stores, time, weather, playing, unitWear, ready, wear, buildings, units);
    }

    /// <summary>Replaces the board's placed buildings, trained units, stores, sky and wear with the save. Returns how many buildings were skipped.</summary>
    private int ApplySave(BoardSave save)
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

        _sky.Restore(save.Time, save.Weather, save.Playing);

        // Stance and unit wear first, so the units trained below start in them.
        if (_combatReady != save.CombatReady) ToggleReady();
        _unitWear = save.UnitWear;
        foreach (var u in AllUnits()) Wear.Apply(u, _unitWear);

        foreach (var w in save.Wear)
        {
            var p = _placed.FirstOrDefault(x => x.Row == w.Row && x.Col == w.Col);
            if (p.Node != null) Wear.Apply(p.Node, w.Wear);
        }

        int skipped = 0;
        foreach (var b in save.Buildings)
        {
            if (_placed.Any(p => p.Row == b.Row && p.Col == b.Col)) { skipped++; continue; }
            var node = PlaceBuilding(b.Kind, b.Row, b.Col, b.Progress, select: false);
            Wear.Apply(node, b.Wear);
        }
        foreach (var u in save.Units) TrainUnit(u.Kind, u.Row, u.Col, u.Progress, select: false);

        foreach (var (store, amount) in save.Stores) _hud.Set(store, amount);

        _marketOpenShown = null;
        ApplyMarket();
        _buildNote = _trainNote = "";
        _selected = Mathf.Max(0, _placed.FindIndex(p => p.Node.Name == "Keep"));
        _unitSelected = false;
        MoveSelectRing();
        RefreshUi();
        return skipped;
    }

    private string Counted() =>
        $"{_built.Count} building{(_built.Count == 1 ? "" : "s")}, {_trained.Count} unit{(_trained.Count == 1 ? "" : "s")}";

    // ---------------------------------------------------------------- JSON helpers

    private static Variant Field(Godot.Collections.Dictionary d, string key) =>
        d.TryGetValue(key, out var v) ? v : throw new SaveFormatException($"missing '{key}'");

    private static Godot.Collections.Dictionary Obj(Variant v, string what) =>
        v.VariantType == Variant.Type.Dictionary ? v.AsGodotDictionary() : throw new SaveFormatException($"'{what}' should be an object");

    private static Godot.Collections.Array Arr(Variant v, string what) =>
        v.VariantType == Variant.Type.Array ? v.AsGodotArray() : throw new SaveFormatException($"'{what}' should be a list");

    private static double Num(Variant v, string what) =>
        v.VariantType is Variant.Type.Float or Variant.Type.Int ? v.AsDouble() : throw new SaveFormatException($"'{what}' should be a number");

    private static int Int(Variant v, string what) => Mathf.RoundToInt(Num(v, what));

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
        _savePath = "user://board_save_check.json";
        string dir = ExportDir();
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
        void ClickTile(int row, int col)
        {
            var at = _camera.UnprojectPosition(TileCenter(row, col));
            _mouseOverride = at;
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = true });
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = false });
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

        if (FileAccess.FileExists(SaveFileOnDisk)) DirAccess.RemoveAbsolute(SaveFileOnDisk);
        _sky.JumpTo(DayPhase.Day);
        await Seconds(0.3f);

        // No save yet: F6 says so and changes nothing.
        int food0 = _hud.Get("Food");
        KeyPress(Key.F6);
        Check(_hud.ToastText.StartsWith("No save yet") && _built.Count == 0 && _hud.Get("Food") >= food0,
            "F6 without a save reports it and keeps the default board");

        // Build a board: a finished Chapel, a trained Spearman, a Mint still going up.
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
        _buildKind = System.Array.IndexOf(BuildKinds, "Mint");
        KeyPress(Key.A);
        await Seconds(0.2f);
        ClickTile(5, 3);
        await Seconds(1.2f);
        KeyPress(Key.Escape);
        _mouseOverride = null;
        Check(_sites.Count == 1, "the Mint is under construction");

        // Stores, sky, wear and stance.
        KeyPress(Key.Equal);
        KeyPress(Key.Equal);
        KeyPress(Key.Key3);
        KeyPress(Key.N);
        await Seconds(1.9f);
        Select("Farm");
        KeyPress(Key.G);
        KeyPress(Key.U);
        KeyPress(Key.R);
        Check(DayCycle.Phase == DayPhase.Night && WeatherFx.Current == Weather.Snow, "snowy night before saving");
        var storesAtSave = GameHud.StoreNames.ToDictionary(s => s, s => _hud.Get(s));
        float timeAtSave = DayCycle.Time;
        float mintProgress = _sites.Values.First().Progress;

        KeyPress(Key.F5);
        Check(FileAccess.FileExists(SaveFileOnDisk) && _hud.ToastText.StartsWith("Board saved"), "F5 writes the save and confirms it");
        await Shot("saved");

        // Change everything.
        KeyPress(Key.Backspace);
        KeyPress(Key.Backspace);
        KeyPress(Key.I);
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
        await Seconds(0.3f);
        Check(_built.Count == 0 && _trained.Count == 0 && SceneryShown(3, 3) && _encounter != null, "board changed before loading");

        // Load twice in a row (the second load replaces the first's nodes on the same tiles in one frame).
        KeyPress(Key.F6);
        KeyPress(Key.F6);
        Check(_hud.ToastText.StartsWith("Board loaded"), "F6 confirms the load");
        Check(_encounter == null, "loading clears the skirmish");
        var chapel = BuiltAt(3, 3);
        var mint = BuiltAt(5, 3);
        Check(_built.Count == 2 && chapel?.Name == "Chapel" && !_sites.ContainsKey(chapel) && _ambient.HasMotion(chapel),
            "the Chapel comes back finished with its bell running");
        Check(mint?.Name == "Mint" && _sites.TryGetValue(mint, out var mintSite) && Mathf.Abs(mintSite.Progress - mintProgress) < 0.05f,
            "the Mint comes back under construction at the saved progress");
        Check(_hiddenScenery.TryGetValue((3, 3), out var hidden) && !_buildings.Contains(hidden) && !SceneryShown(3, 3),
            "the loaded Chapel hides its tile's scenery (and remembers the scenery, not a building)");
        var spear = _trained.Count == 1 ? _trained[0].Unit : null;
        Check(spear?.Kind == "Spearman" && _trained[0].Row == 3 && _trained[0].Col == 4 && !_drills.ContainsKey(spear) && _units.Contains(spear),
            "the Spearman comes back trained on its tile");
        Check(GameHud.StoreNames.All(s => _hud.Get(s) == storesAtSave[s]), "stores match the save");
        Check(WeatherFx.Current == Weather.Snow && _sky.Weather == Weather.Snow && Mathf.Abs(DayCycle.Time - timeAtSave) < 0.01f
              && DayCycle.Phase == DayPhase.Night, "weather and time of day match the save");
        Check(Wear.Get(Building("Farm")) == WearStage.Worn && _unitWear == WearStage.Worn && _combatReady && spear != null && spear.CombatReady,
            "building wear, unit wear and stance match the save");
        await Seconds(0.3f);
        await Shot("loaded");

        // Construction finishes after a load.
        await Seconds(3.2f);
        Check(!_sites.ContainsKey(mint) && _ambient.HasMotion(mint), "the loaded Mint finishes construction and its press runs");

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
        Check(_trained.Count == 2 && _drills.Count == 1, "training places a new unit after the load");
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
        using (var f = FileAccess.Open(SaveFileOnDisk, FileAccess.ModeFlags.Write)) f.StoreString("{ \"version\": 1, \"stores\": ");
        int trainedBefore = _trained.Count;
        KeyPress(Key.F6);
        Check(_hud.ToastText.Contains("damaged") && _built.Count == 0 && _trained.Count == trainedBefore, "a damaged save is refused without touching the board");
        using (var f = FileAccess.Open(SaveFileOnDisk, FileAccess.ModeFlags.Write))
            f.StoreString("{ \"version\": 1, \"stores\": {}, \"sky\": { \"time\": 1, \"weather\": \"clear\" }, \"buildings\": [ { \"kind\": \"Dragon\", \"row\": 3, \"col\": 3 } ], \"units\": [] }");
        KeyPress(Key.F6);
        Check(_hud.ToastText.Contains("damaged") && _built.Count == 0, "an unknown building kind is refused");
        await Shot("refused");
        DirAccess.RemoveAbsolute(SaveFileOnDisk);

        if (passed) GD.Print("Save checks passed: save, load, resume construction/training, placement, skirmish, keys, refusals.");
        GetTree().Quit(passed ? 0 : 1);
    }
}
