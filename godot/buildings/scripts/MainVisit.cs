using System.Collections.Generic;
using System.Linq;
using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Kingdom visiting and the guild hold view (partial <see cref="Main"/>).
///
///   Sources    Guild ▸ Visit lists: a built-in sample hold, every .json in user://visits/ (visit cards, board saves or
///              hero saves someone sent you), and your own last board / hero save. "Share mine" writes a visit card
///              (your board + hero + name + account id) to user://visits/ so you can send the file to a friend.
///   Account    a card carries "ownerId": your server account id when signed in, else your profile id (the stable
///              local fallback in player.json). A raid on that hold notifies that account, not whoever shares the
///              display name. Cards without it (older cards) still open; the server then matches by name.
///   Snapshot   a file is read once into a <see cref="KingdomVisit"/> (pure core): frozen tiles, units, modifiers, a hero
///              glance and the save time. Board saves go through the same checks as F6 (<see cref="ReadSave"/>), hero
///              saves through <see cref="HeroSave.FromJson"/>. The file is only ever read.
///   Render     your own board is hidden (every Node3D under Main except the sky and camera) and the visited hold is
///              drawn in its place from the snapshot: same 6x6 tiles, buildings with their wear, construction sites
///              squashed onto a dirt pad, trained units, gold tier pips (guild halls). It follows the live time of day
///              and weather, so it reads by day and by night. Your hero, guild and board keep running underneath.
///   Read-only  the visited nodes are not in _placed / _units, so no board system can reach them; while visiting, keys
///              that change a board (build, train, actions, wear, events, save / load) are refused with a toast, and a
///              left click only inspects a tile. Esc or Leave visit goes home.
///   Card       the Selected card (bottom right) becomes the visit card: owner, presence line ("Last active … ·
///              expedition out … · fighting …"), their kingdom's bonus, hero, stores and the inspected tile.
/// </summary>
public partial class Main
{
    private const string DefaultVisitDir = "user://visits";
    private const string VisitCardKind = "second-crown-visit";
    private const int VisitCardVersion = 1;

    private sealed record VisitSource(string Label, string Path, bool Sample = false, bool Own = false);

    private string _visitDir = DefaultVisitDir;
    private readonly List<VisitSource> _visitSources = new();
    private int _visitSourceIndex;
    private KingdomVisit _visit;           // what is on screen (null = home)
    private bool _visitIsGuild;            // the guild hold rather than someone's kingdom
    private string _visitKey = "";         // guild hold: redraw when its tiles change
    private Node3D _visitRoot;
    private Node3D _visitPickMark;
    private StandardMaterial3D _visitPickMaterial;
    private (int Row, int Col)? _visitPick;
    private readonly List<Node3D> _visitBuildings = new();
    private readonly List<Node3D> _homeHidden = new();
    private int _visitKeysBlocked;         // refused board shortcuts while visiting (checked by -- --guild)
    private double _visitToastAt = -10.0;

    private Button _visitPrevButton, _visitSourceButton, _visitGoButton, _visitShareButton;
    private RichTextLabel _visitText;

    private bool Visiting => _visit != null;
    private string VisitDirOnDisk => ProjectSettings.GlobalizePath(_visitDir);

    // ---------------------------------------------------------------- UI (inside the Guild tab)

    private VBoxContainer BuildVisitView()
    {
        var view = new VBoxContainer { Name = "GuildVisit", Visible = false };
        var pick = GameHud.Row(view);
        _visitPrevButton = UiTheme.Button(pick, "◂", () => CycleVisitSource(-1), "button only");
        _visitPrevButton.Alignment = HorizontalAlignment.Center;
        _visitPrevButton.CustomMinimumSize = new Vector2(26f, 0f);
        _visitPrevButton.TooltipText = "Previous kingdom snapshot";
        _visitSourceButton = Btn(pick, () => CycleVisitSource(1), "button only");
        _visitSourceButton.Name = "VisitSource";
        _visitSourceButton.Alignment = HorizontalAlignment.Center;

        var row = GameHud.Row(view);
        row.AddThemeConstantOverride("separation", 4);
        _visitGoButton = Btn(row, ToggleVisit, "button only", "Visit");
        _visitGoButton.Name = "VisitGo";
        _visitGoButton.Alignment = HorizontalAlignment.Center;
        UiTheme.AccentButton(_visitGoButton);
        _visitShareButton = Btn(row, ShareVisitCard, "button only", "Share mine");
        _visitShareButton.Name = "VisitShare";
        _visitShareButton.Alignment = HorizontalAlignment.Center;
        _visitRaidButton = UiTheme.Button(row, "Plan raid", RaidVisitedHold, "button only", fill: true);
        _visitRaidButton.Name = "VisitRaid";
        _visitRaidButton.Alignment = HorizontalAlignment.Center;
        _visitRaidButton.SizeFlagsStretchRatio = 0.6f;
        CompactButton(_visitRaidButton);
        _visitRaidButton.Disabled = true;
        _visitShareButton.TooltipText = "Write a visit card (your board, hero and name) to the visits folder.\nSend that file to a friend; they put it in their own visits folder.";

        _visitText = HeroText("VisitText", 52f);
        _visitText.ScrollActive = true;
        _visitText.MouseFilter = Control.MouseFilterEnum.Stop;
        _visitText.MouseForcePassScrollEvents = false;
        _visitText.GetVScrollBar().FocusMode = Control.FocusModeEnum.None;
        view.AddChild(_visitText);
        ScanVisitSources();
        RefreshVisitView();
        return view;
    }

    /// <summary>Lists the sample, the visits folder (sorted by name) and your own saves.</summary>
    private void ScanVisitSources()
    {
        string keep = _visitSources.ElementAtOrDefault(_visitSourceIndex)?.Path;
        _visitSources.Clear();
        _visitSources.Add(new VisitSource("Sample · Ashford Hold", "", Sample: true));
        string dir = VisitDirOnDisk;
        if (System.IO.Directory.Exists(dir))
            foreach (var f in System.IO.Directory.GetFiles(dir, "*.json").OrderBy(f => f, System.StringComparer.OrdinalIgnoreCase))
                _visitSources.Add(new VisitSource(System.IO.Path.GetFileNameWithoutExtension(f), f));
        if (System.IO.File.Exists(SaveFileOnDisk)) _visitSources.Add(new VisitSource("Your last board save", SaveFileOnDisk, Own: true));
        if (System.IO.File.Exists(HeroFileOnDisk)) _visitSources.Add(new VisitSource("Your last hero save", HeroFileOnDisk, Own: true));
        _visitSourceIndex = System.Math.Max(0, _visitSources.FindIndex(s => s.Path == keep));
    }

    private void CycleVisitSource(int dir)
    {
        ScanVisitSources();
        _visitSourceIndex = (_visitSourceIndex + dir + _visitSources.Count) % _visitSources.Count;
        RefreshVisitView();
    }

    /// <summary>Updates the preview when the source or visit changes.</summary>
    private void RefreshVisitView()
    {
        if (_visitText == null) return;
        string dim = UiTheme.Hex(UiTheme.Dim), gold = UiTheme.Hex(UiTheme.Gold);
        var src = _visitSources.ElementAtOrDefault(_visitSourceIndex);
        _visitSourceButton.Text = $"{src?.Label ?? "Nothing to visit"} ({_visitSourceIndex + 1}/{_visitSources.Count}) ▸";
        _visitSourceButton.TooltipText = src == null ? "" : src.Sample ? "A built-in sample hold" : src.Path;
        bool away = Visiting && !_visitIsGuild;
        _visitPrevButton.Disabled = _visitSourceButton.Disabled = away || _visitSources.Count <= 1;
        _visitShareButton.Disabled = Visiting;
        _visitShareButton.TooltipText = Visiting ? "Return home to share your own hold."
            : "Save a copy of your board and hero in the visits folder. Send the file to a friend to open in their Visit tab.";
        _visitGoButton.Text = away ? "Leave visit" : "Open snapshot";
        string text;
        if (away)
        {
            bool usesName = _visit.Source == "visit card" && _visit.OwnerId.Length == 0;
            string raidHint = usesName ? "Raid notices use the holder's name." : "Plan raid opens the Raid view.";
            text = $"[color=#{gold}][b]Read-only snapshot[/b][/color]\nClick a tile to inspect it. Esc goes home." +
                   (_visitRaidId == null ? $"\n[color=#{dim}]{raidHint}[/color]" : "");
        }
        else if (src == null) text = $"[color=#{dim}]No saves to visit.[/color]";
        else
        {
            try
            {
                var v = LoadVisit(src);
                string oldCard = v.Source == "visit card" && v.OwnerId.Length == 0 ? " · raid notices use name" : "";
                text = $"[b]{EscapeBbcode(v.Owner)}[/b] [color=#{dim}]· {v.Source}{oldCard}[/color]\n" +
                       $"[color=#{GuildHex}]{VisitBonusLabel(v)} · {v.Modifiers.EffectText()}[/color]\n{v.Presence(UnixMsNow())}";
            }
            catch (System.Exception e) when (e is SaveFormatException or System.FormatException or System.IO.IOException or System.UnauthorizedAccessException)
            {
                text = $"[color=#{UiTheme.Hex(GameHud.RefuseColor)}]Cannot visit · {EscapeBbcode(e.Message)}[/color]";
            }
        }
        if (_visitText.Text != text) _visitText.Text = text;
    }

    private static string EscapeBbcode(string value) => value.Replace("[", "[lb]");

    private static string VisitBonusLabel(KingdomVisit visit) => visit.Source.StartsWith("hero save") ? "Saved hero bonuses" : "Hold bonuses";

    // ---------------------------------------------------------------- reading a snapshot (never writes)

    /// <summary>Your own saves are your hold: they carry your account id. Other bare saves have none.</summary>
    private KingdomVisit LoadVisit(VisitSource src) => src.Sample ? SampleVisit() : ReadVisitFile(src.Path, src.Label, src.Own ? MyGuildId : "");

    private KingdomVisit ReadVisitFile(string path, string label, string ownerId = "")
    {
        if (!System.IO.File.Exists(path)) throw new SaveFormatException("the file is gone", "Visit not found");
        string text = System.IO.File.ReadAllText(path);
        var json = new Json();
        if (json.Parse(text) != Error.Ok) throw new SaveFormatException($"not valid JSON (line {json.GetErrorLine()})");
        var d = Obj(json.Data, "file");
        long modified = (long)FileAccess.GetModifiedTime(path) * 1000L;
        if (d.TryGetValue("kind", out var kind) && kind.VariantType == Variant.Type.String && (string)kind == VisitCardKind)
        {
            int version = Int(Field(d, "version"), "version");
            if (version < 1 || version > VisitCardVersion) throw new SaveFormatException($"visit card version {version} is not supported");
            string owner = Str(Field(d, "owner"), "owner");
            // Optional: cards written before account ids have none (the server then falls back to the name).
            string cardOwnerId = d.TryGetValue("ownerId", out var idv) ? Str(idv, "ownerId") : "";
            long savedAt = (long)Num(Field(d, "savedAtUnixMs"), "savedAtUnixMs");
            var board = d.TryGetValue("board", out var bv) ? ReadSave(bv) : null;
            GameCore.Hero hero = d.TryGetValue("hero", out var hv) ? HeroSave.FromJson(Str(hv, "hero"), out _) : null;
            return MakeVisit(owner, "visit card", savedAt, board, hero, cardOwnerId);
        }
        if (d.ContainsKey("buildings") && d.ContainsKey("stores"))
            return MakeVisit(label, "board save", modified, ReadSave(json.Data), null, ownerId);
        if (d.ContainsKey("rng") && d.ContainsKey("style"))
        {
            var hero = HeroSave.FromJson(text, out long at);
            return MakeVisit(label, "hero save · default hold shown", at > 0 ? at : modified, null, hero, ownerId);
        }
        throw new SaveFormatException("not a board save, hero save or visit card");
    }

    private static BuildingState StateOf(WearStage w) => w switch
    {
        WearStage.Worn => BuildingState.Worn,
        WearStage.Damaged => BuildingState.Damaged,
        _ => BuildingState.Ready,
    };

    private static WearStage StageOf(BuildingState s) => s switch
    {
        BuildingState.Worn => WearStage.Worn,
        BuildingState.Damaged => WearStage.Damaged,
        _ => WearStage.Clean,
    };

    /// <summary>The model kind's board name ("WallsCorner" is drawn as a corner but counts as Walls).</summary>
    private static string KindName(string kind) => kind == "WallsCorner" ? "Walls" : kind;

    /// <summary>A board save (or the default layout when only a hero is known) plus a hero, frozen into a snapshot.</summary>
    private static KingdomVisit MakeVisit(string owner, string source, long lastActive, BoardSave board, GameCore.Hero hero, string ownerId = "")
    {
        var tiles = new Dictionary<(int, int), VisitTile>();
        for (int r = 0; r < Rows; r++)
        for (int c = 0; c < Cols; c++)
            tiles[(r, c)] = new VisitTile(Layout[r, c], r, c, BuildingState.Ready);
        if (board != null)
        {
            foreach (var w in board.Wear)
                if (tiles.TryGetValue((w.Row, w.Col), out var t)) tiles[(w.Row, w.Col)] = t with { State = StateOf(w.Wear) };
            foreach (var b in board.Buildings)
                tiles[(b.Row, b.Col)] = new VisitTile(b.Kind, b.Row, b.Col, b.Progress < 1f ? BuildingState.Building : StateOf(b.Wear));
        }
        var ordered = tiles.Values.OrderBy(t => t.Row).ThenBy(t => t.Col).ToList();
        var modifiers = board != null
            ? KingdomModifierSnapshot.FromBuildings(ordered.Where(t => BuildingFactory.Kinds.Contains(KindName(t.Kind)))
                .Select(t => new KingdomBuilding(KindName(t.Kind), t.State)))
            : hero?.Kingdom ?? KingdomModifierSnapshot.None;
        return KingdomVisit.Create(owner, source, lastActive, ordered,
            board?.Units.Select(u => new VisitUnit(u.Kind, u.Row, u.Col)), modifiers,
            hero == null ? null : HeroGlance.From(hero), board?.Stores, board == null ? "" : board.Weather.ToString().ToLower(), ownerId);
    }

    /// <summary>A built-in neighbour so visiting works with no files: a worn Barracks, a damaged Chapel, an Academy, a
    /// Watchtower going up, two units and a hero with a party out.</summary>
    private KingdomVisit SampleVisit()
    {
        var board = new BoardSave(
            new Dictionary<string, int> { ["Food"] = 340, ["Wood"] = 215, ["Stone"] = 160, ["Gold"] = 95 },
            1.2f, Weather.Clear, false, WearStage.Clean, false,
            new List<SavedWear> { new(2, 3, WearStage.Worn), new(1, 1, WearStage.Damaged), new(0, 2, WearStage.Worn) },
            new List<SavedBuilding>
            {
                new("Academy", 3, 3, 1f, WearStage.Clean), new("Watchtower", 3, 4, 0.45f, WearStage.Clean),
                new("Infirmary", 5, 3, 1f, WearStage.Worn),
            },
            new List<SavedUnit> { new("Knight", 5, 0, 1f, null), new("Archer", 5, 4, 1f, null) });
        var pre = MakeVisit("Rowan of Ashford", "sample", 0, board, null, SampleOwnerId);
        var hero = new GameCore.Hero(77, UnixMsNow() - 25_000 - 2500L * GameCore.Hero.TickMs);
        hero.SetKingdom(pre.Modifiers);
        hero.SetFoe("grey_wolf");
        hero.Run(2500, null);
        hero.StartExpedition();
        return MakeVisit("Rowan of Ashford", "sample", UnixMsNow() - 25_000, board, hero, SampleOwnerId);
    }

    /// <summary>The sample neighbour's account id (a fixed stand-in, so the stub exercises account-based matching).</summary>
    private const string SampleOwnerId = "sample-rowan";

    // ---------------------------------------------------------------- share (writes only your own card)

    private void ShareVisitCard()
    {
        if (VisitRefuses()) return;
        string name = _player?.Name ?? "You";
        string safe = new string(name.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray()).Trim('_');
        if (safe.Length == 0) safe = "my_kingdom";
        string path = $"{VisitDirOnDisk}/{safe}.json";
        string tmp = $"{VisitDirOnDisk}/{System.Guid.NewGuid():N}.tmp";
        long now = UnixMsNow();
        PublishKingdom();
        var data = new Godot.Collections.Dictionary
        {
            ["kind"] = VisitCardKind,
            ["version"] = VisitCardVersion,
            ["owner"] = name,
            ["ownerId"] = MyGuildId, // server account when signed in, else the profile id (stable local fallback)
            ["color"] = $"#{(_player?.Color ?? UiTheme.Gold).ToHtml(false)}",
            ["savedAtUnixMs"] = now,
            ["board"] = BoardSaveData(),
            ["hero"] = HeroSave.ToJson(_hero, now),
        };
        try
        {
            System.IO.Directory.CreateDirectory(VisitDirOnDisk);
            for (int copy = 2; System.IO.File.Exists(path); copy++) path = $"{VisitDirOnDisk}/{safe}_{copy}.json";
            System.IO.File.WriteAllText(tmp, Json.Stringify(data, "  "));
            System.IO.File.Move(tmp, path);
        }
        catch (System.Exception e) when (e is System.IO.IOException or System.UnauthorizedAccessException)
        {
            _hud.Toast("Could not share", e.Message, false);
            return;
        }
        finally
        {
            if (FileAccess.FileExists(tmp)) DirAccess.RemoveAbsolute(tmp);
        }
        ScanVisitSources();
        _visitSourceIndex = System.Math.Max(0, _visitSources.FindIndex(s => s.Path.Replace('\\', '/') == path.Replace('\\', '/')));
        _hud.Toast("Visit card written", $"{path.GetFile()} in your visits folder", true);
        GD.Print($"Visit card: {path}");
        RefreshVisitView();
    }

    // ---------------------------------------------------------------- entering and leaving

    private void ToggleVisit()
    {
        if (Visiting && !_visitIsGuild) { LeaveVisit(); return; }
        ScanVisitSources();
        var src = _visitSources.ElementAtOrDefault(_visitSourceIndex);
        if (src == null) return;
        try { EnterVisit(LoadVisit(src), guild: false); }
        catch (System.Exception e) when (e is SaveFormatException or System.FormatException or System.IO.IOException or System.UnauthorizedAccessException)
        {
            _hud.Toast("Cannot visit", e.Message, false);
        }
    }

    private void ToggleGuildHold()
    {
        if (_visitIsGuild) { LeaveVisit(); return; }
        if (_guild == null) return;
        EnterVisit(GuildHoldVisit(), guild: true);
    }

    private KingdomVisit GuildHoldVisit() =>
        KingdomVisit.Create(_guild.Name, "guild hold", UnixMsNow(), _guild.Tiles(), null, _guild.Snapshot(), null);

    /// <summary>Redraws the guild hold after a guild change (called from OnGuildChanged).</summary>
    private void RefreshGuildHold()
    {
        if (!_visitIsGuild) return;
        if (_guild == null) { LeaveVisit(); return; }
        var v = GuildHoldVisit();
        string key = string.Join("|", v.Tiles.Select(t => $"{t.Kind}{t.Row}{t.Col}{t.State}{t.Tier}"));
        _visit = v;
        if (key != _visitKey) BuildVisitScene(v);
    }

    private void EnterVisit(KingdomVisit v, bool guild)
    {
        if (_placing) StopPlacing();
        if (_training) StopTraining();
        _follow = null;
        _visitRaidId = null; // ToggleRaidScout sets it again for a province
        _visit = v;
        _visitIsGuild = guild;
        _visitPick = null;
        HideHome();
        BuildVisitScene(v);
        _camera.ResetView();
        _hud.Toast(guild ? "Guild hold" : $"Visiting {v.Owner}", guild ? "Esc or Leave hold to go home" : "Read-only · Esc or Leave visit to go home", null);
        RefreshPanels();
        RefreshStoresUi();
        RefreshGuildUi();
        RefreshVisitView();
        RefreshRaidUi();
        ReportGuildPresence(guild ? "in the guild hold" : $"visiting {v.Owner}"); // presence only; never a guild change
    }

    private void LeaveVisit()
    {
        if (!Visiting) return;
        ClearVisitScene();
        foreach (var n in _homeHidden) if (IsInstanceValid(n)) n.Visible = true;
        _homeHidden.Clear();
        _visit = null;
        _visitIsGuild = false;
        _visitRaidId = null;
        _visitPick = null;
        _camera.ResetView();
        MoveSelectRing();
        RefreshPanels();
        RefreshStoresUi();
        RefreshGuildUi();
        RefreshVisitView();
        RefreshRaidUi();
        RefreshUi();
        ReportGuildPresence("on their board");
    }

    /// <summary>Hides every visible Node3D directly under Main except the sky, the camera and the visit root.</summary>
    private void HideHome()
    {
        foreach (var child in GetChildren())
        {
            if (child is not Node3D n || n == _sky || n == _camera || n == _visitRoot || !n.Visible) continue;
            n.Visible = false;
            _homeHidden.Add(n);
        }
    }

    /// <summary>Every frame while visiting (end of _Process): keep home hidden even if a system re-showed a marker.</summary>
    private void UpdateVisit()
    {
        if (!Visiting) return;
        HideHome();
        if (_visitPickMaterial != null)
            _visitPickMaterial.AlbedoColor = new Color(1f, 0.85f, 0.42f, 0.7f + 0.2f * DayCycle.Darkness);
    }

    // ---------------------------------------------------------------- drawing the visited hold

    private void ClearVisitScene()
    {
        foreach (var b in _visitBuildings) if (IsInstanceValid(b)) _ambient.Unregister(b);
        _visitBuildings.Clear();
        if (_visitRoot != null && IsInstanceValid(_visitRoot)) _visitRoot.QueueFree();
        _visitRoot = null;
        _visitPickMark = null;
        _visitPickMaterial = null;
        _visitKey = "";
    }

    private void BuildVisitScene(KingdomVisit v)
    {
        ClearVisitScene();
        _visitKey = string.Join("|", v.Tiles.Select(t => $"{t.Kind}{t.Row}{t.Col}{t.State}{t.Tier}"));
        var root = _visitRoot = new Node3D { Name = "VisitRoot" };
        AddChild(root);
        root.AddChild(new MeshInstance3D
        {
            Name = "Base",
            Mesh = new BoxMesh { Size = new Vector3(Cols * TileSize + 0.2f, 0.3f, Rows * TileSize + 0.2f), Material = Palette.Get("board") },
            Position = BoardCenter + new Vector3(0f, -0.25f, 0f),
        });
        for (int row = 0; row < Rows; row++)
        for (int col = 0; col < Cols; col++)
            root.AddChild(new MeshInstance3D
            {
                Name = $"Ground_{row}_{col}",
                Mesh = new BoxMesh
                {
                    Size = new Vector3(TileSize - 0.1f, 0.2f, TileSize - 0.1f),
                    Material = Palette.Get((row + col) % 2 == 0 ? "grass" : "grass_alt"),
                },
                Position = TileCenter(row, col) + new Vector3(0f, -0.1f, 0f),
            });

        var pipMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1f, 0.82f, 0.32f), EmissionEnabled = true, Emission = new Color(1f, 0.7f, 0.2f), EmissionEnergyMultiplier = 0.6f,
        };
        foreach (var t in v.Tiles)
        {
            if (t.Row < 0 || t.Row >= Rows || t.Col < 0 || t.Col >= Cols) continue;
            var node = BuildingFactory.Create(t.Kind);
            if (node == null) continue;
            var tile = new Node3D { Name = $"Visit_{t.Row}_{t.Col}", Position = TileCenter(t.Row, t.Col) };
            root.AddChild(tile);
            if (!_visitIsGuild && TileYaw.TryGetValue((t.Row, t.Col), out float yaw)) node.RotationDegrees = new Vector3(0f, yaw, 0f);
            tile.AddChild(node);
            bool building = BuildingFactory.Kinds.Contains(KindName(t.Kind)) || t.Kind == "WallsCorner";
            if (!building) continue;
            Wear.Apply(node, StageOf(t.State));
            if (t.State == BuildingState.Building)
            {
                node.Scale = new Vector3(1f, 0.35f, 1f); // a site: the walls are going up on a dirt pad
                tile.AddChild(new MeshInstance3D
                {
                    Name = "Pad", Mesh = new BoxMesh { Size = new Vector3(1.7f, 0.04f, 1.7f), Material = Palette.Get("dirt") },
                    Position = new Vector3(0f, 0.01f, 0f),
                });
            }
            else _ambient.Register(node);
            _visitBuildings.Add(node);
            for (int i = 0; i < t.Tier; i++)
                tile.AddChild(new MeshInstance3D
                {
                    Name = $"TierPip{i + 1}",
                    Mesh = new BoxMesh { Size = new Vector3(0.14f, 0.14f, 0.14f) },
                    MaterialOverride = pipMat,
                    Position = new Vector3(0.78f - i * 0.2f, 0.08f, 0.82f),
                    RotationDegrees = new Vector3(0f, 45f, 0f),
                });
        }
        if (_visitIsGuild)
        {
            // The guild hold is mostly open ground: groves on alternate rim tiles and a meadow before the Guildhall,
            // so the halls read against something (scenery only; never part of the snapshot).
            var used = v.Tiles.Select(t => (t.Row, t.Col)).ToHashSet();
            for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Cols; col++)
            {
                bool rim = row == 0 || col == 0 || row == Rows - 1 || col == Cols - 1;
                string kind = (row, col) == (3, 2) ? "Meadow" : rim && (row + col) % 2 == 0 ? "Grove" : null;
                if (kind == null || used.Contains((row, col))) continue;
                var scenery = BuildingFactory.Create(kind);
                scenery.Position = TileCenter(row, col);
                root.AddChild(scenery);
            }
        }
        foreach (var u in v.Units)
        {
            if (!UnitFactory.Kinds.Contains(u.Kind)) continue;
            var unit = UnitFactory.Create(u.Kind);
            unit.Position = TileCenter(u.Row, u.Col);
            root.AddChild(unit);
        }
        _visitPickMark = new Node3D { Name = "VisitPick", Visible = false };
        _visitPickMaterial = new StandardMaterial3D
        {
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = new Color(1f, 0.85f, 0.42f, 0.7f),
        };
        float half = TileSize * 0.5f - 0.12f;
        foreach (float side in new[] { -half, half })
        {
            _visitPickMark.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(half * 2, 0.02f, 0.035f) },
                MaterialOverride = _visitPickMaterial, Position = new Vector3(0f, 0f, side),
            });
            _visitPickMark.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.035f, 0.02f, half * 2) },
                MaterialOverride = _visitPickMaterial, Position = new Vector3(side, 0f, 0f),
            });
        }
        root.AddChild(_visitPickMark);
        if (_visitPick is { } p) MoveVisitPick(p.Row, p.Col);
        WeatherFx.ApplyTo(root);
    }

    private void MoveVisitPick(int row, int col)
    {
        if (_visitPickMark == null) return;
        _visitPickMark.Visible = true;
        _visitPickMark.Position = TileCenter(row, col) + new Vector3(0f, 0.02f, 0f);
    }

    /// <summary>Left click while visiting: inspect the tile under the cursor (nothing else happens).</summary>
    private void VisitPickAt(Vector2 screen)
    {
        if (!TileAt(screen, out int row, out int col)) return;
        _visitPick = (row, col);
        MoveVisitPick(row, col);
        RefreshPanels();
    }

    // ---------------------------------------------------------------- read-only guard

    /// <summary>Keys that only move the camera, open help, or act on your own hero / sky still work while visiting.</summary>
    private static bool VisitAllowsKey(Key k) => k is Key.Q or Key.E or Key.P or Key.Home or Key.H or Key.F1 or Key.F2
        or Key.Escape or Key.Up or Key.Down or Key.Left or Key.Right or Key.Key7 or Key.Key8 or Key.Key9 or Key.Key0
        or Key.N or Key.T or Key.Y or Key.W or Key.Key1 or Key.Key2 or Key.Key3 or Key.L or Key.F10;

    /// <summary>True (and a toast) when a board-changing action is asked for during a visit.</summary>
    private bool VisitRefuses()
    {
        if (!Visiting) return false;
        _visitKeysBlocked++;
        if (Time.GetTicksMsec() / 1000.0 - _visitToastAt > 1.5)
        {
            _visitToastAt = Time.GetTicksMsec() / 1000.0;
            _hud.Toast(_visitIsGuild ? "Guild hold" : "Read-only visit",
                _visitIsGuild ? "Manage halls from Guild ▸ Halls. Esc goes home." : "Inspect tiles here. Esc returns to your hold.", null);
        }
        return true;
    }

    // ---------------------------------------------------------------- the visit card (Selected card while away)

    private void RefreshVisitPanel()
    {
        string dim = HudPanel.Hex(HudPanel.Dim), gold = HudPanel.Hex(HudPanel.Gold), teal = GuildHex;
        var v = _visit;
        _encounterPanel.Visible = false;
        var lines = new List<string>();
        string pickLine = "";
        if (_visitPick is { } p)
        {
            var t = v.Tiles.FirstOrDefault(x => x.Row == p.Row && x.Col == p.Col);
            string name = t.Kind == null ? "empty ground" : !string.IsNullOrEmpty(t.Label) ? t.Label : BuildingFactory.Display(KindName(t.Kind));
            string state = t.Kind == null || !BuildingFactory.Kinds.Contains(KindName(t.Kind)) ? "" : t.State switch
            {
                BuildingState.Building => " · under construction",
                BuildingState.Worn => " · worn",
                BuildingState.Damaged => " · damaged",
                _ => " · clean",
            };
            string tier = t.Tier > 0 ? $" · tier {GameCore.Guild.Roman(t.Tier)}" : "";
            pickLine = $"[color=#{gold}]{TileName(p.Row, p.Col)}[/color] {name}{state}{tier}";
        }
        if (_visitIsGuild)
        {
            _selectionPanel.SetHeader("Guild hold", $"[color=#{dim}]Tier {_guild?.Tier} · Esc home[/color]");
            lines.Add($"[b][color=#{teal}]{EscapeBbcode(v.Owner)}[/color][/b]");
            lines.Add(v.Modifiers.IsEmpty ? $"[color=#{dim}]Guild bonus · Finish a hall[/color]" : $"[color=#{teal}]Guild bonus · {v.Modifiers.EffectText()}[/color]");
            if (_guild?.Building is { } busy) lines.Add($"{GameCore.Guild.Hall(busy)!.Name} · {GuildTimerCaption(_guild.HallState(busy).Build)}");
            if (LatestGuildPresence() is { } seen) lines.Add($"[b]Last seen[/b] · {EscapeBbcode(seen)}");
            lines.Add(pickLine.Length > 0 ? pickLine : $"[color=#{dim}]Click a tile · Build from Guild ▸ Halls[/color]");
        }
        else
        {
            _selectionPanel.SetHeader(_visitRaidId != null ? "Scouting" : "Visiting", $"[color=#{gold}]Read-only[/color] [color=#{dim}]· Esc home[/color]");
            lines.Add($"[b][color=#{gold}]{EscapeBbcode(v.Owner)}[/color][/b]  [color=#{dim}]· {v.Source}[/color]");
            lines.Add(_visitRaidId != null ? "Held province · drawn from the raid service" : v.Presence(UnixMsNow()));
            if (RaidLedgerLine() is { } raided) lines.Add(raided); // MainRaid: the service's ledger, never the snapshot
            lines.Add($"[color=#{teal}]{VisitBonusLabel(v)} · {v.Modifiers.EffectText()}[/color]");
            if (v.Hero is { } h)
                lines.Add($"Hero: total level {h.TotalLevel} · {h.Kills:N0} slain · {h.Style}" + (h.Gear.Count > 0 ? $" · {string.Join(", ", h.Gear.Take(2))}" : ""));
            if (v.Stores.Count > 0)
                lines.Add(($"{(_visitRaidId == null ? "Saved stores" : "Service stores")} · ") + string.Join(" · ", GameHud.StoreNames.Where(v.Stores.ContainsKey)
                    .Select(s => $"[color=#{UiTheme.Hex(GameHud.StoreColor(s))}]{v.Stores[s]}[/color] {s}")) + (v.Sky.Length > 0 ? $"  [color=#{dim}]· {v.Sky}[/color]" : ""));
            lines.Add(pickLine.Length > 0 ? pickLine : $"[color=#{dim}]Click a tile to inspect it[/color]");
        }
        _selectionPanel.SetText(string.Join("\n", lines));
        _selectionPanel.RefreshActions("");
    }
}
