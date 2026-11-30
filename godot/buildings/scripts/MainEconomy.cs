using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Prototype stores and building actions (partial <see cref="Main"/>). Nothing here is game data and nothing talks to
/// packages/sim: the numbers only make the board feel like a hold.
///   Stores tab     gain / spend 25 of a store, gather / spend all (= / -), the selected building's actions, a note.
///   Selected card  one or two action buttons for a finished building (Farm "Gather", Lumber Camp "Chop", Market
///                  trades ...). 5 / 6 press them. An action adds to the store strip, makes the building bustle for 3 s,
///                  squashes and springs the model, pops a ring in the store colour and floats "+40 Food" above it,
///                  then cools down for 2.5 s. Damaged buildings and sites still under construction have no actions.
///   Bridge export  F7 / Tools ▸ Bridge export writes the selected finished building (or the Keep) to
///                  exports/bridge/&lt;Kind&gt;.glb plus a small &lt;Kind&gt;.json sidecar for the live Pixi board test.
///                  `-- --bridge` (or `-- --bridge=Farm`) does the same from the command line and quits.
/// `-- --stores` checks all of it and saves stores_*.png.
/// </summary>
public partial class Main
{
    private const int StoreStep = 25;
    private const float ActionCooldown = 2.5f;
    private const float ActionBustle = 3f;

    /// <summary>One building action: what it pays and what it costs (both may hold several stores).</summary>
    private sealed record BuildingAction(string Label, (string Store, int Amount)[] Gain, (string Store, int Amount)[] Cost)
    {
        public string Tooltip => string.Join("  ·  ", Gain.Select(g => $"+{g.Amount} {g.Store}").Concat(Cost.Select(c => $"-{c.Amount} {c.Store}")));
    }

    private static (string, int)[] G(string store, int amount) => new[] { (store, amount) };
    private static readonly (string, int)[] NoCost = System.Array.Empty<(string, int)>();

    /// <summary>Prototype actions per building kind (kinds that are not listed have none).</summary>
    private static readonly Dictionary<string, BuildingAction[]> BuildingActions = new()
    {
        ["Farm"] = new[] { new BuildingAction("Gather", G("Food", 40), NoCost) },
        ["Granary"] = new[] { new BuildingAction("Store grain", G("Food", 25), NoCost) },
        ["Cottage"] = new[] { new BuildingAction("Bake bread", G("Food", 15), NoCost) },
        ["LumberCamp"] = new[] { new BuildingAction("Chop", G("Wood", 40), NoCost) },
        ["Sawmill"] = new[] { new BuildingAction("Saw planks", G("Wood", 30), NoCost) },
        ["Quarry"] = new[] { new BuildingAction("Cut stone", G("Stone", 40), NoCost) },
        ["MasonYard"] = new[] { new BuildingAction("Dress stone", G("Stone", 30), NoCost) },
        ["GoldMine"] = new[] { new BuildingAction("Mine", G("Gold", 30), NoCost) },
        ["Mint"] = new[] { new BuildingAction("Strike coin", G("Gold", 25), G("Stone", 10)) },
        ["Market"] = new[]
        {
            new BuildingAction("Sell wood", G("Gold", 20), G("Wood", 30)),
            new BuildingAction("Buy food", G("Food", 30), G("Gold", 15)),
        },
        ["Keep"] = new[] { new BuildingAction("Collect taxes", G("Gold", 20), NoCost) },
        ["Chapel"] = new[] { new BuildingAction("Tithe", G("Gold", 10), NoCost) },
    };

    private readonly Dictionary<Node3D, double> _actionReadyAt = new();  // building → time (s) its actions are ready again
    private readonly Dictionary<Node3D, Vector3> _actionScale = new();   // building → rest scale while it springs
    private readonly Button[] _panelActions = new Button[2];
    private readonly Button[] _dockActions = new Button[2];
    private Label _storesNote;
    private VBoxContainer _storesPage;
    private Button _bridgeButton;
    private int _actionsTaken;

    private static double Now => Time.GetTicksMsec() / 1000.0;

    // ---------------------------------------------------------------- UI

    /// <summary>Stores tab in the dock and the two action buttons on the Selected card.</summary>
    private void BuildStoresUi()
    {
        var page = _storesPage = _hud.AddTab("Stores");
        var gainRow = GameHud.Row(page);
        var spendRow = GameHud.Row(page);
        foreach (var store in GameHud.StoreNames)
        {
            string s = store;
            var gain = Btn(gainRow, () => ChangeStores(s, StoreStep), "button only", $"+{s}");
            gain.TooltipText = $"Gain {StoreStep} {s}";
            gain.Alignment = HorizontalAlignment.Center;
            var spend = Btn(spendRow, () => ChangeStores(s, -StoreStep), "button only", $"−{s}");
            spend.TooltipText = $"Spend {StoreStep} {s} (refused if short)";
            spend.Alignment = HorizontalAlignment.Center;
        }
        var allRow = GameHud.Row(page);
        Btn(allRow, () => ChangeAllStores(StoreStep), "=", $"Gather all +{StoreStep}");
        Btn(allRow, () => ChangeAllStores(-StoreStep), "-", $"Spend all −{StoreStep}");
        var actRow = GameHud.Row(page);
        _dockActions[0] = Btn(actRow, () => RunBuildingAction(0), "5");
        _dockActions[1] = Btn(actRow, () => RunBuildingAction(1), "6");
        _storesNote = UiTheme.Caption();
        _storesNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _storesNote.CustomMinimumSize = new Vector2(GameHud.DockWidth - 2 * UiTheme.Pad, 0f);
        page.AddChild(_storesNote);

        for (int i = 0; i < 2; i++)
        {
            int index = i;
            var b = UiTheme.Button(_selectionPanel.Actions, "", () => RunBuildingAction(index), i == 0 ? "5" : "6", fill: true);
            b.Alignment = HorizontalAlignment.Center;
            b.ClipText = true;
            b.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            b.MouseFilter = Control.MouseFilterEnum.Stop;
            b.Visible = false;
            _panelActions[i] = b;
        }
    }

    /// <summary>Called from RefreshUi / RefreshPanels: action labels, cooldowns, disabled states, bridge label.</summary>
    private void RefreshStoresUi()
    {
        if (_storesNote == null) return;
        var b = _unitSelected ? null : SelectedBuilding;
        var actions = b == null ? null : BuildingActions.GetValueOrDefault(b.Name);
        string why = ActionBlock(b);
        float wait = b == null ? 0f : (float)System.Math.Max(0.0, _actionReadyAt.GetValueOrDefault(b) - Now);
        for (int i = 0; i < 2; i++)
        {
            var a = actions != null && i < actions.Length ? actions[i] : null;
            bool show = a != null && (b == null || !_sites.ContainsKey(b));
            string text = a == null ? "" : wait > 0f ? $"{a.Label} {wait:0.0}s" : a.Label;
            string tip = a == null ? "" : $"{a.Tooltip}  —  shortcut {(i == 0 ? "5" : "6")}{(why != null ? $"\n{why}" : "")}";
            var p = _panelActions[i];
            p.Visible = show;
            if (p.Text != text) p.Text = text;
            p.Disabled = why != null || wait > 0f;
            p.TooltipText = tip;

            var d = _dockActions[i];
            d.Text = a == null ? (i == 0 ? "No action here" : "—") : $"{a.Label}: {SelectedName}";
            d.Disabled = !show || why != null || wait > 0f;
            d.TooltipText = a == null ? "Select a Farm, Lumber Camp, Quarry, Gold Mine, Market, Keep … (shortcut 5 / 6)" : tip;
        }
        _selectionPanel.RefreshActions();
        if (_bridgeButton != null) _bridgeButton.Text = $"Bridge export: {BuildingFactory.Display((string)BridgeTarget().Name)} .glb";
    }

    /// <summary>Why the selected building cannot act right now (null when it can).</summary>
    private string ActionBlock(Node3D b)
    {
        if (b == null) return "No building selected.";
        if (_sites.ContainsKey(b)) return "Still under construction.";
        if (Wear.Get(b) == WearStage.Damaged) return "Damaged: no output until repaired (G).";
        return null;
    }

    // ---------------------------------------------------------------- stores

    private void ChangeStores(string store, int amount)
    {
        bool ok = _hud.Change(store, amount);
        _storesNote.Text = ok
            ? $"{(amount >= 0 ? "+" : "−")}{System.Math.Abs(amount)} {store}  →  {_hud.Get(store)}"
            : $"Not enough {store} to spend {-amount} (have {_hud.Get(store)}).";
    }

    /// <summary>= gathers 25 of every store; - spends 25 of every store (all or nothing: short stores flash red).</summary>
    private void ChangeAllStores(int amount)
    {
        if (amount < 0)
        {
            var shortOf = GameHud.StoreNames.Where(s => _hud.Get(s) < -amount).ToList();
            if (shortOf.Count > 0)
            {
                foreach (var s in shortOf) _hud.Refuse(s);
                _storesNote.Text = $"Short of {string.Join(", ", shortOf)}: nothing spent.";
                return;
            }
        }
        foreach (var s in GameHud.StoreNames) _hud.Change(s, amount);
        _storesNote.Text = amount >= 0 ? $"Gathered +{amount} of every store." : $"Spent {-amount} of every store.";
    }

    // ---------------------------------------------------------------- building actions

    /// <summary>Runs action <paramref name="index"/> of the selected building (5 / 6, the Selected card or the Stores tab).</summary>
    private void RunBuildingAction(int index)
    {
        var b = _unitSelected ? null : SelectedBuilding;
        var actions = b == null ? null : BuildingActions.GetValueOrDefault(b.Name);
        if (actions == null || index >= actions.Length)
        {
            _storesNote.Text = b == null ? "Select a building first (Tab or click)." : $"{SelectedName} has no action {index + 1}.";
            RefreshUi();
            return;
        }
        var a = actions[index];
        string why = ActionBlock(b);
        double wait = _actionReadyAt.GetValueOrDefault(b) - Now;
        if (why != null || wait > 0.0)
        {
            _storesNote.Text = why ?? $"{SelectedName} is busy ({wait:0.0}s).";
            RefreshUi();
            return;
        }
        var shortOf = a.Cost.Where(c => _hud.Get(c.Store) < c.Amount).ToList();
        if (shortOf.Count > 0)
        {
            foreach (var c in shortOf) _hud.Refuse(c.Store);
            _storesNote.Text = $"{a.Label}: need {string.Join(", ", shortOf.Select(c => $"{c.Amount} {c.Store}"))}.";
            RefreshUi();
            return;
        }
        foreach (var c in a.Cost) _hud.Change(c.Store, -c.Amount);
        foreach (var g in a.Gain) _hud.Change(g.Store, g.Amount);
        _actionReadyAt[b] = Now + ActionCooldown;
        _actionsTaken++;
        PlayActionFx(b, a);
        _storesNote.Text = $"{SelectedName} — {a.Label}: {a.Tooltip}";
        RefreshUi();
    }

    /// <summary>Bustle, squash-and-spring, a pop ring in the store colour and floating "+40 Food" text.</summary>
    private void PlayActionFx(Node3D b, BuildingAction a)
    {
        _ambient.Boost(b, ActionBustle);
        var main = a.Gain.Length > 0 ? a.Gain[0] : a.Cost[0];
        var color = GameHud.StoreColor(main.Store);

        if (!_actionScale.TryGetValue(b, out var rest)) _actionScale[b] = rest = b.Scale;
        var spring = b.CreateTween();
        spring.TweenProperty(b, "scale", rest * new Vector3(1.05f, 0.9f, 1.05f), 0.08).SetEase(Tween.EaseType.Out);
        spring.TweenProperty(b, "scale", rest * new Vector3(0.97f, 1.08f, 0.97f), 0.12).SetEase(Tween.EaseType.Out);
        spring.TweenProperty(b, "scale", rest, 0.32).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
        spring.TweenCallback(Callable.From(() => _actionScale.Remove(b)));

        var top = LocalBounds(b);
        float height = Mathf.Clamp(top.End.Y, 0.4f, 1.3f);
        if (Effects.Root != null)
        {
            var ground = b.GlobalPosition + new Vector3(0f, 0.04f, 0f);
            var holder = new Node3D { Name = "ActionFx", Position = ground };
            holder.SetMeta("fx", true);
            Effects.Root.AddChild(holder);
            FxStyle.Pop(holder, Vector3.Zero, color, 2.2f);
            FxStyle.Pop(holder, new Vector3(0f, height * 0.6f, 0f), color, 1.1f);
            var free = holder.CreateTween();
            free.TweenInterval(1.2);
            free.TweenCallback(Callable.From(holder.QueueFree));

            Chunks(holder, new Vector3(0f, height * 0.55f, 0f), color, 8);

            // Text stays readable at any zoom: about 20 px tall on screen, one line per store.
            float px = _camera.UnitsPerPixel() * 0.6f;
            float lineH = px * 40f;
            int line = 0;
            foreach (var g in a.Gain)
                StoreText(b.GlobalPosition + new Vector3(0f, height + 0.1f + lineH * line++, 0f), $"+{g.Amount} {g.Store}", GameHud.StoreColor(g.Store), px, lineH);
            foreach (var c in a.Cost)
                StoreText(b.GlobalPosition + new Vector3(0f, height + 0.1f + lineH * line++, 0f), $"−{c.Amount} {c.Store}", GameHud.SpendColor, px, lineH);
        }
    }

    /// <summary>Small blocks in the store colour tossed up from the building and falling back (freed after ~0.9 s).</summary>
    private static void Chunks(Node3D parent, Vector3 from, Color color, int count)
    {
        var mat = new StandardMaterial3D
        {
            AlbedoColor = color,
            EmissionEnabled = true,
            Emission = color,
            EmissionEnergyMultiplier = 0.35f * FxStyle.NightBoost(2.5f),
        };
        var mesh = new BoxMesh { Size = Vector3.One * 0.085f, Material = mat };
        for (int i = 0; i < count; i++)
        {
            float ang = Mathf.Tau * i / count + 0.4f;
            float reach = 0.35f + 0.12f * (i % 3);
            var end = from + new Vector3(Mathf.Cos(ang) * reach, -from.Y + 0.05f, Mathf.Sin(ang) * reach);
            var peak = from.Y + 0.45f + 0.1f * (i % 2);
            var chunk = new MeshInstance3D
            {
                Name = "Chunk",
                Mesh = mesh,
                Position = from,
                RotationDegrees = new Vector3(20f * i, 37f * i, 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            parent.AddChild(chunk);
            var t = chunk.CreateTween().SetParallel();
            t.TweenProperty(chunk, "position:x", end.X, 0.8);
            t.TweenProperty(chunk, "position:z", end.Z, 0.8);
            t.TweenProperty(chunk, "rotation:y", chunk.Rotation.Y + 4f, 0.8);
            var up = chunk.CreateTween();
            up.TweenProperty(chunk, "position:y", peak, 0.3).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
            up.TweenProperty(chunk, "position:y", end.Y, 0.45).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
            up.TweenProperty(chunk, "scale", Vector3.One * 0.01f, 0.15);
        }
    }

    private static void StoreText(Vector3 at, string text, Color color, float pixelSize, float rise)
    {
        var l = new Label3D
        {
            Name = "StoreText",
            Text = text,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            FontSize = 34,
            OutlineSize = 11,
            OutlineModulate = new Color(0.04f, 0.03f, 0.03f, 0.96f),
            PixelSize = pixelSize,
            Modulate = color,
            Position = at,
            Scale = Vector3.One * 0.6f,
        };
        l.SetMeta("fx", true);
        Effects.Root.AddChild(l);
        var pop = l.CreateTween();
        pop.TweenProperty(l, "scale", Vector3.One * 1.15f, 0.12);
        pop.TweenProperty(l, "scale", Vector3.One, 0.14);
        var t = l.CreateTween().SetParallel();
        t.TweenProperty(l, "position:y", at.Y + rise * 1.6f, 1.4);
        t.TweenProperty(l, "modulate:a", 0f, 0.6).SetDelay(0.8);
        t.Chain().TweenCallback(Callable.From(l.QueueFree));
    }

    // ---------------------------------------------------------------- bridge export

    /// <summary>The building F7 writes: the selected finished building, else the Keep.</summary>
    private Node3D BridgeTarget()
    {
        var b = _unitSelected ? null : SelectedBuilding;
        if (b != null && !_sites.ContainsKey(b) && !b.HasMeta("variant")) return b;
        return Building("Keep");
    }

    private static string BridgeDir()
    {
        string dir = $"{ExportDir()}/bridge";
        DirAccess.MakeDirRecursiveAbsolute(dir);
        return dir;
    }

    /// <summary>
    /// F7: writes one finished building as exports/bridge/&lt;Kind&gt;.glb (always the same name, so the Pixi test can
    /// point at a fixed file) plus &lt;Kind&gt;.json with its wear stage, size and conventions. The model keeps its palette
    /// materials and current wear stage in clear-weather colours; snow, puddles, smoke, fire, omens and the grime overlay
    /// are stripped and moving parts go back to their rest pose (same rules as F9).
    /// </summary>
    private string ExportBridge(Node3D building = null)
    {
        building ??= BridgeTarget();
        if (building == null || _sites.ContainsKey(building))
        {
            _hud.Status.Text = "Bridge export: pick a finished building first.";
            return null;
        }
        string kind = building.Name;
        string dir = BridgeDir();
        string glb = $"{dir}/{kind}.glb";
        var stage = Wear.Get(building);
        var bounds = LocalBounds(building);

        Palette.ApplyWeather(Weather.Clear);
        var copy = (Node3D)building.Duplicate();
        bool ok = WriteGlb(copy, glb);
        _sky.ReapplyMaterials();

        if (ok)
        {
            var info = new Godot.Collections.Dictionary
            {
                ["kind"] = kind,
                ["name"] = BuildingFactory.Display(kind),
                ["wear"] = stage.ToString().ToLower(),
                ["file"] = $"{kind}.glb",
                ["tileSize"] = TileSize,
                ["size"] = new Godot.Collections.Array { bounds.Size.X, bounds.Size.Y, bounds.Size.Z },
                ["boundsMin"] = new Godot.Collections.Array { bounds.Position.X, bounds.Position.Y, bounds.Position.Z },
                ["axes"] = "y up, -z north; origin at the tile centre on the ground; 1 tile = 2 units",
                ["materials"] = "flat palette colours (clear weather), no textures",
                ["exportedAt"] = Time.GetDatetimeStringFromSystem(),
            };
            using var f = FileAccess.Open($"{dir}/{kind}.json", FileAccess.ModeFlags.Write);
            f?.StoreString(Json.Stringify(info, "  "));
        }
        _hud.Status.Text = ok
            ? $"Bridge export: {BuildingFactory.Display(kind)} ({stage.ToString().ToLower()}) →\n{glb}"
            : $"Bridge export failed for {kind}.";
        GD.Print(_hud.Status.Text);
        return ok ? glb : null;
    }

    /// <summary>`-- --bridge` exports the Keep, `-- --bridge=Farm` another kind, then quits (works with --headless).</summary>
    private void BatchBridge()
    {
        string arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--bridge"));
        string kind = arg != null && arg.Contains('=') ? arg[(arg.IndexOf('=') + 1)..] : "Keep";
        var b = Building(kind);
        if (b == null) GD.PushError($"Bridge export: no '{kind}' on the board (use a kind such as Keep, Farm, LumberCamp).");
        string path = b == null ? null : ExportBridge(b);
        GetTree().Quit(path != null ? 0 : 1);
    }

    // ---------------------------------------------------------------- batch check

    /// <summary>`-- --stores`: checks the store strip, building actions, cooldown, refusals and the bridge export.</summary>
    private async void BatchStores()
    {
        string dir = ExportDir();
        bool passed = true;
        void Check(bool condition, string description)
        {
            if (condition) return;
            GD.PushError($"Stores check failed: {description}");
            passed = false;
        }
        async Task Seconds(float s)
        {
            for (float t = 0f; t < s; t += (float)GetProcessDeltaTime()) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/stores_{name}.png";
            var error = GetViewport().GetTexture().GetImage().SavePng(path);
            Check(error == Error.Ok, $"save {path}: {error}");
            if (error == Error.Ok) GD.Print($"Saved {path}");
        }
        void KeyPress(Key key)
        {
            GetViewport().PushInput(new InputEventKey { Keycode = key, Pressed = true });
            GetViewport().PushInput(new InputEventKey { Keycode = key, Pressed = false });
        }
        void Select(string kind)
        {
            _selected = _placed.FindIndex(p => p.Node.Name == kind);
            _unitSelected = false;
            MoveSelectRing();
            RefreshUi();
        }

        _sky.JumpTo(DayPhase.Day);
        await Seconds(0.3f);
        Check(GameHud.StoreNames.All(s => _hud.Get(s) > 0), "the strip shows Food, Wood, Stone and Gold");

        int food = _hud.Get("Food");
        KeyPress(Key.Equal);
        Check(_hud.Get("Food") >= food + StoreStep, "= gathers 25 of every store");
        int gold = _hud.Get("Gold");
        KeyPress(Key.Minus);
        Check(_hud.Get("Gold") <= gold - StoreStep + 1, "- spends 25 of every store");
        int stone = _hud.Get("Stone");
        Check(!_hud.Change("Stone", -(stone + 1000)) && _hud.Get("Stone") >= stone, "an overspend is refused");

        Select("Farm");
        FocusSelection();
        await Seconds(1.2f);
        Check(_panelActions[0].Visible && _panelActions[0].Text == "Gather" && !_panelActions[1].Visible, "the Farm shows one Gather action");
        food = _hud.Get("Food");
        _panelActions[0].EmitSignal(BaseButton.SignalName.Pressed);
        Check(_hud.Get("Food") >= food + 40 && _ambient.BoostLeft(SelectedBuilding) > 0f, "Gather adds 40 Food and the Farm bustles");
        await Seconds(0.3f);
        await Shot("farm_gather_close");
        _follow = null;
        _camera.ResetView();
        food = _hud.Get("Food");
        KeyPress(Key.Key5);
        Check(_hud.Get("Food") < food + 40 && _panelActions[0].Disabled, "the action cools down");
        await Seconds(ActionCooldown + 0.3f);
        Check(!_panelActions[0].Disabled, "the action is ready again after the cooldown");

        await Seconds(0.8f);
        Select("LumberCamp");
        int wood = _hud.Get("Wood");
        KeyPress(Key.Key5);
        Check(_hud.Get("Wood") >= wood + 40, "Chop adds 40 Wood");
        await Seconds(0.3f);
        await Shot("chop_board");

        Select("Market");
        Check(_panelActions[0].Visible && _panelActions[1].Visible, "the Market shows two trades");
        _hud.Change("Wood", -_hud.Get("Wood"));
        gold = _hud.Get("Gold");
        KeyPress(Key.Key5);
        Check(_hud.Get("Gold") < gold + 20, "Sell wood is refused without 30 Wood");
        _hud.Change("Wood", 60);
        KeyPress(Key.Key5);
        Check(_hud.Get("Gold") >= gold + 20, "Sell wood pays 20 Gold once Wood is there");
        await Seconds(0.2f);
        _hud.ShowTab(_storesPage);
        await Shot("market_trade");

        Select("Barracks");
        Check(!_panelActions[0].Visible && !_selectionPanel.Actions.Visible, "the Barracks has no actions");
        Select("Quarry");
        KeyPress(Key.G);
        KeyPress(Key.G);
        stone = _hud.Get("Stone");
        KeyPress(Key.Key5);
        Check(Wear.Get(SelectedBuilding) == WearStage.Damaged && _hud.Get("Stone") < stone + 40 && _panelActions[0].Disabled,
            "a damaged Quarry has no output");
        KeyPress(Key.G);

        // A new Farm: no action while it goes up, Gather once it is finished.
        _buildKind = System.Array.IndexOf(BuildKinds, "Farm");
        KeyPress(Key.A);
        _mouseOverride = _camera.UnprojectPosition(TileCenter(3, 3));
        await Seconds(0.3f);
        GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = _mouseOverride.Value, Pressed = true });
        GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = _mouseOverride.Value, Pressed = false });
        KeyPress(Key.Escape);
        _mouseOverride = null;
        var farm2 = SelectedBuilding;
        RefreshUi();
        Check(_sites.ContainsKey(farm2) && !_panelActions[0].Visible, "a Farm under construction has no action");
        await Seconds(3.8f);
        RefreshUi();
        Check(!_sites.ContainsKey(farm2) && _panelActions[0].Visible && !_panelActions[0].Disabled, "the finished Farm can Gather");
        KeyPress(Key.Backspace);

        // Bridge export: the Keep by default (a unit is selected), then the selected Farm.
        SelectNextUnit(1);
        Check(BridgeTarget()?.Name == "Keep", "the bridge falls back to the Keep");
        string keep = ExportBridge();
        Check(keep != null && FileAccess.FileExists(keep) && FileAccess.FileExists(keep.Replace(".glb", ".json")), "Keep.glb and Keep.json are written");
        ClearUnitSelection();
        Select("Farm");
        KeyPress(Key.F7);
        Check(FileAccess.FileExists($"{BridgeDir()}/Farm.glb"), "F7 writes the selected Farm");
        Check(_encounter == null || IsInstanceValid(_encounter), "the encounter is untouched");

        if (passed) GD.Print($"Stores checks passed: strip, {_actionsTaken} actions, cooldown, refusals, construction gate, bridge export.");
        GetTree().Quit(passed ? 0 : 1);
    }
}
