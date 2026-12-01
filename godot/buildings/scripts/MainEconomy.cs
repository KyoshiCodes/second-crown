using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Prototype stores and building actions (partial <see cref="Main"/>). Nothing here is game data and nothing talks to
/// packages/sim: the numbers only make the board feel like a hold.
///   Stores tab     gain / spend 25 of a store, gather / spend all (= / -), the selected building's actions, a note.
///   Selected card  one or two action buttons for a finished building (Farm "Gather", Lumber Camp "Chop", Market
///                  trades ...). 5 / 6 press them. An action adds to the store strip, makes the building bustle for 3 s,
///                  gives the model a small lift, marks the tile and floats "+40 Food" above it,
///                  then cools down for 2.5 s. Damaged buildings and sites still under construction have no actions.
///                  Barracks and Gate "Expedition" is different: it pays nothing to the strip itself, it asks the hero
///                  core to send an expedition (MainKingdom); the reward arrives through the core when it comes back.
///   Bridge export  F7 / Tools ▸ Bridge export writes the selected finished building (or the Keep) to
///                  exports/bridge/&lt;Kind&gt;.glb plus a small &lt;Kind&gt;.json sidecar for the live Pixi board test.
///                  `-- --bridge` (or `-- --bridge=Farm`) does the same from the command line and quits.
/// `-- --stores` checks all of it and saves stores_*.png.
/// </summary>
public partial class Main
{
    private const int StoreStep = 25;
    private const int ActionCooldownMs = 2500;
    private const float ActionBustle = 3f;

    /// <summary>
    /// One building action: what it pays and what it costs (both may hold several stores). <see cref="Expedition"/>
    /// actions pay nothing here; they send the hero's expedition through the core instead.
    /// </summary>
    private sealed record BuildingAction(string Label, (string Store, int Amount)[] Gain, (string Store, int Amount)[] Cost, bool Expedition = false)
    {
        public string Transfer => Expedition
            ? "Hero expedition: xp + gold on return"
            : string.Join(" · ", Gain.Select(g => $"+{g.Amount} {g.Store}").Concat(Cost.Select(c => $"−{c.Amount} {c.Store}")));
    }

    private readonly record struct ActionUse(BuildingAction Action, WallTimer Cooldown);

    private static (string, int)[] G(string store, int amount) => new[] { (store, amount) };
    private static readonly (string, int)[] NoCost = System.Array.Empty<(string, int)>();
    // After NoCost: static fields initialise in the order they are written.
    private static readonly BuildingAction ExpeditionAction = new("Expedition", NoCost, NoCost, Expedition: true);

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
        ["Barracks"] = new[] { ExpeditionAction },
        ["Gate"] = new[] { ExpeditionAction },
    };

    private readonly Dictionary<Node3D, ActionUse> _lastAction = new();
    private readonly Button[] _panelActions = new Button[2];
    private readonly Button[] _dockActions = new Button[2];
    private Label _storesNote;
    private VBoxContainer _storesPage;
    private Button _bridgeButton;
    private int _actionsTaken;

    /// <summary>The shared real-time clock in seconds (MainTime): action cooldowns end at an absolute time.</summary>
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
        var cheatGap = new HSeparator();
        page.AddChild(cheatGap);
        _storeCheatRows.AddRange(new Control[] { gainRow, spendRow, allRow, cheatGap }); // staff only (MainLogin)
        var actRow = GameHud.Row(page);
        _dockActions[0] = Btn(actRow, () => RunBuildingAction(0), "5");
        _dockActions[1] = Btn(actRow, () => RunBuildingAction(1), "6");
        _storesNote = UiTheme.Caption();
        _storesNote.MouseFilter = Control.MouseFilterEnum.Pass;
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
        if (_guildMainView?.IsVisibleInTree() == true) RefreshGuildDonations();
        if (_kingdomView?.IsVisibleInTree() == true && _hero?.ExpeditionOut == true) RefreshExpeditionTimer();
        var b = _unitSelected ? null : SelectedBuilding;
        var actions = b == null ? null : BuildingActions.GetValueOrDefault(b.Name);
        string why = ActionBlock(b);
        var recent = b == null ? default : _lastAction.GetValueOrDefault(b);
        long wait = recent.Cooldown.LeftMs(ClockNow);
        string ready = wait > 0 ? $"Ready in {ActionSeconds(wait)} · {ClockTime(recent.Cooldown.EndUnixMs)}" : "";
        bool hasActions = actions != null && !_sites.ContainsKey(b) && !Visiting;
        for (int i = 0; i < 2; i++)
        {
            var a = actions != null && i < actions.Length ? actions[i] : null;
            bool show = a != null && hasActions;
            string text = a == null ? "" : $"{a.Label} · {i + 5}";
            string tip = a == null ? "" : $"{a.Transfer}\nShortcut: {i + 5}{(why != null ? $"\n{why}" : "")}";
            if (a?.Expedition == true && _hero?.ExpeditionOut == true) tip += $"\n{LocalDeadline(_hero.ExpeditionTrip.EndUnixMs)}";
            else if (a != null && wait > 0) tip += $"\n{ready}\n{LocalDeadline(recent.Cooldown.EndUnixMs)}";
            var p = _panelActions[i];
            p.Visible = show;
            if (p.Text != text) p.Text = text;
            p.Disabled = why != null || wait > 0;
            p.TooltipText = tip;

            var d = _dockActions[i];
            d.Visible = show || i == 0;
            d.Text = show ? text : "No building action";
            d.Disabled = !show || why != null || wait > 0;
            d.TooltipText = a == null ? "Select a Farm, Lumber Camp, Quarry, Gold Mine, Market, Keep … (shortcut 5 / 6)" : tip;
        }
        string hint = !hasActions ? "" : why ?? (wait > 0
            ? $"{ready}\n{recent.Action.Transfer}"
            : string.Join("\n", actions.Select((a, i) =>
            {
                var shortOf = a.Cost.Where(c => _hud.Available(c.Store) < c.Amount).Select(c => $"{c.Amount} {c.Store}");
                string need = string.Join(", ", shortOf);
                return $"{i + 5} · {(need.Length > 0 ? $"Need {need}" : a.Transfer)}";
            })));
        _selectionPanel.RefreshActions(hint);
        if (_bridgeButton != null) _bridgeButton.TooltipText = $"F7 · Export {BuildingFactory.Display((string)BridgeTarget().Name)} to exports/bridge/";
    }

    private static string ActionSeconds(long leftMs) => $"{System.Math.Ceiling(leftMs / 100.0) / 10:0.0}s";

    /// <summary>Why the selected building cannot act right now (null when it can).</summary>
    private string ActionBlock(Node3D b)
    {
        if (b == null) return "No building selected.";
        if (_sites.ContainsKey(b)) return "Still under construction.";
        if (Wear.Get(b) == WearStage.Damaged) return "Damaged · G cycles condition";
        if (BuildingActions.GetValueOrDefault(b.Name) is { } list && list.Any(a => a.Expedition)) return ExpeditionBlock();
        return null;
    }

    // ---------------------------------------------------------------- stores

    private void ChangeStores(string store, int amount)
    {
        if (VisitRefuses()) return;
        bool ok = _hud.Change(store, amount);
        SetStoresNote(ok
            ? $"{(amount >= 0 ? "+" : "−")}{System.Math.Abs(amount)} {store}  →  {_hud.Get(store)}"
            : $"Not enough {store} to spend {-amount} (have {_hud.Get(store)}).");
    }

    private void SetStoresNote(string text, string detail = "")
    {
        _storesNote.Text = text;
        _storesNote.TooltipText = detail;
    }

    /// <summary>= gathers 25 of every store; - spends 25 of every store (all or nothing: short stores flash red).</summary>
    private void ChangeAllStores(int amount)
    {
        if (VisitRefuses()) return;
        if (amount < 0)
        {
            var shortOf = GameHud.StoreNames.Where(s => _hud.Available(s) < -amount).ToList();
            if (shortOf.Count > 0)
            {
                foreach (var s in shortOf) _hud.Refuse(s);
                SetStoresNote($"Short of {string.Join(", ", shortOf)}: nothing spent.");
                return;
            }
        }
        foreach (var s in GameHud.StoreNames) _hud.Change(s, amount);
        SetStoresNote(amount >= 0 ? $"Gathered +{amount} of every store." : $"Spent {-amount} of every store.");
    }

    // ---------------------------------------------------------------- building actions

    /// <summary>Runs action <paramref name="index"/> of the selected building (5 / 6, the Selected card or the Stores tab).</summary>
    private void RunBuildingAction(int index)
    {
        if (VisitRefuses()) return;
        var b = _unitSelected ? null : SelectedBuilding;
        var actions = b == null ? null : BuildingActions.GetValueOrDefault(b.Name);
        if (actions == null || index >= actions.Length)
        {
            SetStoresNote(b == null ? "Select a building first (Tab or click)." : $"{SelectedName} has no action {index + 1}.");
            RefreshUi();
            return;
        }
        var a = actions[index];
        string why = ActionBlock(b);
        long wait = _lastAction.GetValueOrDefault(b).Cooldown.LeftMs(ClockNow);
        if (why != null || wait > 0)
        {
            SetStoresNote(why ?? $"{SelectedName} · Ready in {ActionSeconds(wait)}");
            RefreshUi();
            return;
        }
        var shortOf = a.Cost.Where(c => _hud.Available(c.Store) < c.Amount).ToList();
        if (shortOf.Count > 0)
        {
            foreach (var c in shortOf) _hud.Refuse(c.Store);
            SetStoresNote($"{a.Label}: need {string.Join(", ", shortOf.Select(c => $"{c.Amount} {c.Store}"))}.");
            RefreshUi();
            return;
        }
        if (a.Expedition && !SendExpedition())
        {
            SetStoresNote(ExpeditionBlock() ?? "The expedition could not set out.");
            RefreshUi();
            return;
        }
        foreach (var c in a.Cost) _hud.Change(c.Store, -c.Amount);
        foreach (var g in a.Gain) _hud.Change(g.Store, g.Amount);
        _lastAction[b] = new ActionUse(a, WallTimer.Start(ClockNow, ActionCooldownNowMs));
        _actionsTaken++;
        PlayActionFx(b, a);
        SetStoresNote($"{SelectedName} · {a.Transfer}");
        RefreshUi();
    }

    /// <summary>Bustle, a small lift, one tile-level pulse and the floating transfer.</summary>
    private void PlayActionFx(Node3D b, BuildingAction a)
    {
        _ambient.Boost(b, ActionBustle);
        var color = a.Gain.Length > 0 ? GameHud.StoreColor(a.Gain[0].Store)
            : a.Cost.Length > 0 ? GameHud.StoreColor(a.Cost[0].Store) : UiTheme.Gold;

        var rest = b.Scale;
        var spring = b.CreateTween();
        spring.TweenProperty(b, "scale", rest * new Vector3(1f, 1.045f, 1f), 0.11).SetEase(Tween.EaseType.Out);
        spring.TweenProperty(b, "scale", rest, 0.25).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);

        var top = LocalBounds(b);
        float height = Mathf.Clamp(top.End.Y, 0.4f, 1.3f);
        if (Effects.Root != null)
        {
            var ground = b.GlobalPosition + new Vector3(0f, 0.04f, 0f);
            var holder = new Node3D { Name = "ActionFx", Position = ground };
            holder.SetMeta("fx", true);
            Effects.Root.AddChild(holder);
            FxStyle.Pop(holder, Vector3.Zero, color, 1.35f);
            var free = holder.CreateTween();
            free.TweenInterval(1.2);
            free.TweenCallback(Callable.From(holder.QueueFree));

            Chunks(holder, new Vector3(0f, height * 0.6f, 0f), color, 5);

            // Text stays readable at any zoom: about 20 px tall on screen, one line per store.
            float px = _camera.UnitsPerPixel() * 0.55f;
            float lineH = px * 52f;
            int line = 0;
            foreach (var c in a.Cost)
                StoreText(b.GlobalPosition + new Vector3(0f, height + 0.1f + lineH * line++, 0f), $"−{c.Amount} {c.Store}", GameHud.SpendColor, px, lineH);
            foreach (var g in a.Gain)
                StoreText(b.GlobalPosition + new Vector3(0f, height + 0.1f + lineH * line++, 0f), $"+{g.Amount} {g.Store}", GameHud.StoreColor(g.Store).Lightened(0.25f), px, lineH);
            if (a.Expedition)
                StoreText(b.GlobalPosition + new Vector3(0f, height + 0.1f, 0f), "Expedition out", UiTheme.Gold.Lightened(0.25f), px, lineH);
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
        var mesh = new BoxMesh { Size = Vector3.One * 0.055f, Material = mat };
        for (int i = 0; i < count; i++)
        {
            float ang = Mathf.Tau * i / count + 0.4f;
            float reach = 0.35f + 0.12f * (i % 3);
            var end = from + new Vector3(Mathf.Cos(ang) * reach, -from.Y + 0.05f, Mathf.Sin(ang) * reach);
            var peak = from.Y + 0.32f + 0.08f * (i % 2);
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
            OutlineSize = 9,
            OutlineModulate = new Color(0.04f, 0.03f, 0.03f, 0.96f),
            PixelSize = pixelSize,
            Modulate = color,
            Position = at,
            Scale = Vector3.One * 0.8f,
        };
        l.SetMeta("fx", true);
        Effects.Root.AddChild(l);
        var pop = l.CreateTween();
        pop.TweenProperty(l, "scale", Vector3.One, 0.15).SetEase(Tween.EaseType.Out);
        var t = l.CreateTween().SetParallel();
        t.TweenProperty(l, "position:y", at.Y + rise * 0.9f, 1.4);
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
        string sidecar = $"{dir}/{kind}.json";
        var stage = Wear.Get(building);
        Aabb bounds = default;

        Palette.ApplyWeather(Weather.Clear);
        bool ok;
        try
        {
            var copy = (Node3D)building.Duplicate();
            ok = WriteGlb(copy, glb, prepared => bounds = LocalBounds(prepared));
        }
        finally
        {
            _sky.ReapplyMaterials();
        }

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
            using var f = FileAccess.Open(sidecar, FileAccess.ModeFlags.Write);
            if (f == null)
            {
                _hud.Status.Text = $"Saved {kind}.glb · metadata write failed";
                GD.PushError($"Could not open {sidecar}: {FileAccess.GetOpenError()}");
                return null;
            }
            f.StoreString(Json.Stringify(info, "  "));
            f.Flush();
            if (f.GetError() != Error.Ok)
            {
                _hud.Status.Text = $"Saved {kind}.glb · metadata write failed";
                GD.PushError($"Could not write {sidecar}: {f.GetError()}");
                return null;
            }
        }
        _hud.Status.Text = ok
            ? $"Exported {kind}.glb + .json"
            : $"Bridge export failed for {kind}.";
        if (ok) GD.Print($"Bridge export ({stage.ToString().ToLower()}):\n{glb}\n{sidecar}");
        else GD.PushError($"Bridge export failed: {glb}");
        return ok ? glb : null;
    }

    /// <summary>`-- --bridge` exports the Keep, `-- --bridge=Farm` another kind, then quits (works with --headless).</summary>
    private void BatchBridge()
    {
        string arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--bridge"));
        string kind = arg != null && arg.Contains('=') ? arg[(arg.IndexOf('=') + 1)..] : "Keep";
        var b = _placed.FirstOrDefault(p => p.Node.Name == kind && !p.Node.HasMeta("variant")).Node;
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
        Check(_panelActions[0].Visible && _panelActions[0].Text == "Gather · 5" && !_panelActions[1].Visible,
            "the Farm shows one Gather action and its shortcut");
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
        SkipClock(ActionCooldownMs - 1);
        RefreshStoresUi();
        Check(_panelActions[0].Disabled && _panelActions[0].TooltipText.Contains("Ready in 0.1s"), "the last real millisecond still shows a cooldown");
        SkipClock(1);
        RefreshStoresUi();
        Check(!_panelActions[0].Disabled, "the action is ready again after the cooldown");

        await Seconds(0.8f);
        Select("LumberCamp");
        int wood = _hud.Get("Wood");
        KeyPress(Key.Key5);
        Check(_hud.Get("Wood") >= wood + 40, "Chop adds 40 Wood");
        await Seconds(0.3f);
        await Shot("chop_board");

        KeyPress(Key.N);
        KeyPress(Key.Key3);
        await Seconds(2.8f);
        Check(DayCycle.Phase == DayPhase.Night && WeatherFx.Current == Weather.Snow, "N and 3 switch to snowy night");
        Select("Market");
        _hud.ShowTab(_storesPage);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(_hud.TopInset <= GameHud.StripHeight && _hud.Dock.Size.X <= GameHud.DockWidth + 1,
            "the strip stays 36 px high and seven tabs fit the compact dock");
        Check(_panelActions[0].Visible && _panelActions[1].Visible, "the Market shows two trades");
        foreach (var (row, col) in new[] { (3, 3), (3, 4), (5, 0), (5, 2), (5, 3), (5, 4) })
        {
            var screen = _camera.UnprojectPosition(TileCenter(row, col));
            Check(PlacementTileAt(screen, out int r, out int c) && (r, c) == (row, col),
                $"the Stores dock and action card leave {TileName(row, col)} reachable");
        }
        _hud.Change("Wood", -_hud.Get("Wood"));
        gold = _hud.Get("Gold");
        KeyPress(Key.Key5);
        Check(_hud.Get("Gold") < gold + 20, "Sell wood is refused without 30 Wood");
        await Shot("market_short");
        _hud.Change("Wood", 60);
        KeyPress(Key.Key5);
        Check(_hud.Get("Gold") >= gold + 20, "Sell wood pays 20 Gold once Wood is there");
        await Seconds(0.2f);
        await Shot("market_trade");
        SkipClock(ActionCooldownMs);
        gold = _hud.Get("Gold");
        food = _hud.Get("Food");
        KeyPress(Key.Key6);
        Check(_hud.Get("Food") >= food + 30 && _hud.Get("Gold") <= gold - 15, "6 buys food with gold");

        Select("Watchtower");
        Check(!_panelActions[0].Visible && !_selectionPanel.Actions.Visible, "the Watchtower has no actions");
        Select("Barracks");
        Check(_panelActions[0].Visible && _panelActions[0].Text.StartsWith("Expedition"), "the Barracks offers an Expedition");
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
        string farm = $"{BridgeDir()}/Farm.glb";
        Check(_hud.Status.Text == "Exported Farm.glb + .json" && FileAccess.FileExists(farm),
            "F7 writes the selected Farm and reports success");
        var doc = new GltfDocument();
        var exportState = new GltfState();
        Check(doc.AppendFromFile(farm, exportState) == Error.Ok && exportState.GetMeshes().Count > 0,
            "Godot reads the exported Farm meshes back from the GLB");
        Check(DayCycle.Phase == DayPhase.Night && WeatherFx.Current == Weather.Snow, "export preserves the board's weather and time");
        Check(_encounter == null || IsInstanceValid(_encounter), "the encounter is untouched");

        if (passed) GD.Print($"Stores checks passed: strip, {_actionsTaken} actions, cooldown, refusals, construction gate, bridge export.");
        GetTree().Quit(passed ? 0 : 1);
    }
}
