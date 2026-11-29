using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Build mode (A, or the Build tab): a see-through ghost of the chosen building follows the mouse over the board, green on
/// a free tile and red where something already stands; a left click places a copy there, which goes through a short
/// construction state (<see cref="ConstructionSite"/>) and then becomes the normal clean building. [ / ] choose the
/// building, Backspace removes the last one placed, Esc or a right click leaves build mode.
/// Prototype only: free, instant, not saved, and not part of the sim.
/// </summary>
public partial class Main
{
    /// <summary>What build mode can place: every building kind except the one-off Keep and the rim Walls / Gate.</summary>
    private static readonly string[] BuildKinds = BuildingFactory.Kinds.Where(k => k is not ("Keep" or "Walls" or "Gate")).ToArray();

    private static readonly Color GhostOk = new(0.45f, 0.95f, 0.55f);
    private static readonly Color GhostBlocked = new(1f, 0.38f, 0.32f);

    /// <summary>One building placed in build mode, newest last (Backspace removes the newest).</summary>
    private readonly record struct BuiltRecord(Node3D Node, int Row, int Col, double At, int Number);

    private bool _placing;
    private int _buildKind;                 // index into BuildKinds
    private Node3D _ghost, _ghostFrame;
    private string _ghostKind;
    private StandardMaterial3D _ghostMat, _ghostFrameMat;
    private (int Row, int Col)? _hover;
    private string _hoverBlock;
    private string _buildNote = "";
    private int _builtCount;
    private readonly List<BuiltRecord> _built = new();
    private readonly Dictionary<Node3D, ConstructionSite> _sites = new();
    private readonly Dictionary<(int, int), Node3D> _hiddenScenery = new();
    private Button _placeButton, _buildKindButton, _undoBuildButton;
    private Label _buildInfo;
    private Vector2? _mouseOverride;        // batch preview only: a fixed hover point instead of the real mouse

    private string BuildKind => BuildKinds[_buildKind];

    // ---------------------------------------------------------------- dock

    private void BuildBuildTab()
    {
        var build = _hud.AddTab("Build");
        _placeButton = Btn(build, TogglePlacing, "A (Esc / right-click exits)");
        _placeButton.ToggleMode = true;
        var kindRow = GameHud.Row(build);
        Btn(kindRow, () => CycleBuildKind(-1), "[", "◂").SizeFlagsStretchRatio = 0.2f;
        _buildKindButton = Btn(kindRow, () => CycleBuildKind(1), "] (next building)");
        _buildKindButton.Alignment = HorizontalAlignment.Center;
        Btn(kindRow, () => CycleBuildKind(1), "]", "▸").SizeFlagsStretchRatio = 0.2f;
        _undoBuildButton = Btn(build, RemoveLastPlaced, "Backspace");
        _buildInfo = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(0f, 34f) };
        _buildInfo.AddThemeColorOverride("font_color", HudPanel.Dim);
        build.AddChild(_buildInfo);
    }

    private void RefreshBuildUi()
    {
        if (_placeButton == null) return;
        _placeButton.Text = _placing ? $"Placing: {BuildingFactory.Display(BuildKind)} — stop" : "Start placing ▸";
        _placeButton.SetPressedNoSignal(_placing);
        _buildKindButton.Text = $"{BuildingFactory.Display(BuildKind)}  ({_buildKind + 1}/{BuildKinds.Length})";
        _undoBuildButton.Text = _built.Count == 0 ? "Remove last placed (none yet)"
            : $"Remove last placed: {BuildingFactory.Display(_built[^1].Node.Name)} {TileName(_built[^1].Row, _built[^1].Col)}";
        _buildInfo.Text = BuildInfoText();
    }

    private string BuildInfoText()
    {
        if (_buildNote != "") return _buildNote;
        if (!_placing) return $"A or Start placing, then click a free tile. Built so far: {_built.Count}.";
        if (_hover is not (int r, int c)) return "Move the mouse over the board. Click to build, Esc / right-click to stop.";
        return _hoverBlock == null
            ? $"{TileName(r, c)} is free — click to build {BuildingFactory.Display(BuildKind)}."
            : $"{TileName(r, c)}: {_hoverBlock}.";
    }

    // ---------------------------------------------------------------- mode

    private void TogglePlacing()
    {
        if (_placing) StopPlacing();
        else StartPlacing();
    }

    private void StartPlacing()
    {
        _placing = true;
        _buildNote = "";
        EnsureGhost();
        RefreshUi();
    }

    private void StopPlacing()
    {
        _placing = false;
        _hover = null;
        _buildNote = "";
        HideGhost();
        RefreshUi();
    }

    /// <summary>[ / ]: previous / next building to place (also while not placing, so you can pick first).</summary>
    private void CycleBuildKind(int dir)
    {
        _buildKind = Mathf.PosMod(_buildKind + dir, BuildKinds.Length);
        _buildNote = "";
        if (_placing) EnsureGhost();
        RefreshUi();
    }

    private void HideGhost()
    {
        if (_ghost != null) _ghost.Visible = false;
        if (_ghostFrame != null) _ghostFrame.Visible = false;
    }

    // ---------------------------------------------------------------- ghost

    /// <summary>(Re)builds the ghost for the chosen kind: the real model, clean, with every mesh in one see-through colour.</summary>
    private void EnsureGhost()
    {
        // Lit (so roofs and walls still read as shapes) with a strong glow of the ghost colour.
        _ghostMat ??= new StandardMaterial3D
        {
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Always, // only the front faces show: one clean see-through shape
            AlbedoColor = new Color(GhostOk, 0.5f),
            EmissionEnabled = true,
            Emission = GhostOk,
            EmissionEnergyMultiplier = 0.45f,
            Roughness = 1f,
        };
        _ghostFrameMat ??= new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(GhostOk, 0.85f),
        };
        if (_ghostFrame == null)
        {
            _ghostFrame = new Node3D { Name = "GhostFrame", Visible = false };
            _ghostFrame.SetMeta("fx", true);
            AddChild(_ghostFrame);
            foreach (var (size, pos) in new[]
                     {
                         (new Vector3(1.86f, 0.03f, 0.06f), new Vector3(0f, 0.02f, -0.93f)),
                         (new Vector3(1.86f, 0.03f, 0.06f), new Vector3(0f, 0.02f, 0.93f)),
                         (new Vector3(0.06f, 0.03f, 1.86f), new Vector3(-0.93f, 0.02f, 0f)),
                         (new Vector3(0.06f, 0.03f, 1.86f), new Vector3(0.93f, 0.02f, 0f)),
                     })
                _ghostFrame.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = _ghostFrameMat }, Position = pos, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            _ghostFrame.AddChild(new MeshInstance3D
            {
                Name = "Fill",
                Mesh = new PlaneMesh { Size = new Vector2(1.8f, 1.8f), Material = _ghostMat },
                Position = new Vector3(0f, 0.008f, 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
        if (_ghost != null && _ghostKind == BuildKind) return;
        _ghost?.QueueFree();
        _ghostKind = BuildKind;
        _ghost = BuildingFactory.Create(BuildKind);
        _ghost.Name = "Ghost";
        _ghost.Visible = false;
        _ghost.SetMeta("fx", true);
        Wear.Apply(_ghost, WearStage.Clean);
        Ghostify(_ghost);
        AddChild(_ghost);
    }

    /// <summary>Strips weather props, particles, lights and hidden wear parts; every mesh gets the ghost material.</summary>
    private void Ghostify(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is Node3D n && (n.HasMeta("fx") || !n.Visible || n is Light3D || n is CpuParticles3D || n is GpuParticles3D))
            {
                node.RemoveChild(n);
                n.Free();
                continue;
            }
            if (child is MeshInstance3D mi)
            {
                mi.MaterialOverride = _ghostMat;
                mi.MaterialOverlay = null;
                mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            }
            Ghostify(child);
        }
    }

    /// <summary>Per frame while placing: the ghost and its tile frame follow the tile under the mouse.</summary>
    private void UpdatePlacement()
    {
        if (!_placing || _ghost == null) return;
        var mouse = _mouseOverride ?? GetViewport().GetMousePosition();
        bool overUi = _hud.HelpOpen || mouse.Y < _hud.TopInset || (_hud.Dock.Visible && _hud.Dock.GetGlobalRect().HasPoint(mouse));
        (int, int)? hover = !overUi && _ui.Visible && TileAt(mouse, out int r, out int c) ? (r, c) : null;
        string block = hover is (int hr, int hc) ? BlockReason(hr, hc) : null;
        if (hover != _hover || block != _hoverBlock)
        {
            _hover = hover;
            _hoverBlock = block;
            if (hover != null) _buildNote = "";
            _buildInfo.Text = BuildInfoText();
        }
        bool show = hover != null;
        _ghost.Visible = _ghostFrame.Visible = show;
        if (!show) return;

        var (row, col) = hover.Value;
        float wave = Mathf.Sin(Time.GetTicksMsec() * 0.006f);
        var color = block == null ? GhostOk : GhostBlocked;
        _ghostMat.AlbedoColor = new Color(color, 0.5f + 0.08f * wave);
        _ghostMat.Emission = color;
        _ghostFrameMat.AlbedoColor = new Color(color, 0.75f + 0.2f * wave);
        var at = TileCenter(row, col);
        _ghostFrame.Position = at;
        _ghost.Position = at + new Vector3(0f, 0.02f + 0.015f * (wave + 1f), 0f);
    }

    /// <summary>The board tile under a screen point (ray to the ground plane), or false off the board.</summary>
    private bool TileAt(Vector2 screen, out int row, out int col)
    {
        row = col = -1;
        var origin = _camera.ProjectRayOrigin(screen);
        var dir = _camera.ProjectRayNormal(screen);
        if (Mathf.Abs(dir.Y) < 1e-4f) return false;
        var hit = origin + dir * (-origin.Y / dir.Y);
        col = Mathf.RoundToInt(hit.X / TileSize) + OriginCol;
        row = Mathf.RoundToInt(hit.Z / TileSize) + OriginRow;
        return row >= 0 && row < Rows && col >= 0 && col < Cols;
    }

    /// <summary>Why a tile cannot take a building (null when it is free): a building, a prop, or a unit stands there.</summary>
    private string BlockReason(int row, int col)
    {
        int idx = _placed.FindIndex(p => p.Row == row && p.Col == col);
        if (idx >= 0)
        {
            var b = _placed[idx].Node;
            return _sites.ContainsKey(b) ? $"{BuildingFactory.Display(b.Name)} is going up here" : $"{BuildingFactory.Display(b.Name)} stands here";
        }
        var center = TileCenter(row, col);
        bool Inside(Vector3 p) => Mathf.Abs(p.X - center.X) < 0.85f && Mathf.Abs(p.Z - center.Z) < 0.85f;
        if (GetNodeOrNull<Node3D>("Props") is Node3D props)
            foreach (var child in props.GetChildren())
                if (child is Node3D prop && Inside(prop.GlobalPosition))
                    return $"{PropName(prop.Name)} stands here";
        foreach (var u in AllUnits())
            if (u.Visible && Inside(u.GlobalPosition))
                return $"a {UnitFactory.Display(u.Kind)} is standing here";
        return null;
    }

    private static string PropName(string name) => name switch
    {
        "Well" => "the Well",
        "Campfire" => "the campfire",
        "MarketStall" => "a market stall",
        _ when name.StartsWith("BoundaryBanner") => "a boundary banner",
        _ => name,
    };

    // ---------------------------------------------------------------- place / remove

    /// <summary>Left click while placing: build on the tile under the mouse, or say why not.</summary>
    private void TryPlaceAt(Vector2 screen)
    {
        if (!TileAt(screen, out int row, out int col)) return;
        string block = BlockReason(row, col);
        if (block != null)
        {
            _buildNote = $"Can't build on {TileName(row, col)}: {block}.";
            RefreshUi();
            return;
        }
        PlaceBuilding(BuildKind, row, col);
    }

    private void PlaceBuilding(string kind, int row, int col)
    {
        var tile = GetNode<Node3D>($"Board/Tile_{row}_{col}");
        // The tile's scenery (grove trees, meadow, field rows) gives way; it comes back if the building is removed.
        foreach (var child in tile.GetChildren())
            if (child is Node3D n && n.Name != "Ground" && n.Visible)
            {
                n.Visible = false;
                _hiddenScenery[(row, col)] = n;
            }

        var b = BuildingFactory.Create(kind);
        tile.AddChild(b);
        Wear.Apply(b, WearStage.Clean);
        WeatherFx.ApplyTo(b);
        _buildings.Add(b);
        _placed.Add(new Placed(b, row, col));
        _built.Add(new BuiltRecord(b, row, col, Time.GetTicksMsec() / 1000.0, ++_builtCount));

        if (kind == "Market") _marketOpenShown = null; // the copy follows market hours too
        var site = new ConstructionSite { Name = "Construction", Building = b, Bounds = LocalBounds(b) };
        site.Finished += OnConstructionFinished;
        tile.AddChild(site);
        _sites[b] = site;

        // The new building becomes the selection, so the Selected panel shows it going up.
        _selected = _placed.Count - 1;
        _unitSelected = false;
        MoveSelectRing();
        _buildNote = $"Building {BuildingFactory.Display(kind)} on {TileName(row, col)}…";
        RefreshUi();
    }

    private void OnConstructionFinished(ConstructionSite site)
    {
        var b = site.Building;
        _sites.Remove(b);
        if (!IsInstanceValid(b)) return;
        _ambient.Register(b); // machines, bells, lights and activity start only once it is finished
        var rec = _built.FirstOrDefault(x => x.Node == b);
        if (_buildNote.StartsWith("Building ")) _buildNote = $"{BuildingFactory.Display(b.Name)} finished on {TileName(rec.Row, rec.Col)}.";
        RefreshUi();
    }

    /// <summary>Backspace: take away the newest placed building (finished or still going up) and bring the scenery back.</summary>
    private void RemoveLastPlaced()
    {
        if (_built.Count == 0)
        {
            _buildNote = "Nothing placed yet.";
            RefreshUi();
            return;
        }
        var rec = _built[^1];
        _built.RemoveAt(_built.Count - 1);
        var b = rec.Node;
        if (_sites.Remove(b, out var site) && IsInstanceValid(site))
        {
            site.Finished -= OnConstructionFinished;
            site.QueueFree();
        }
        _fires.Remove(b); // the fire is a child of the building and goes with it
        if (_tileOmens.Remove(b, out var omen) && IsInstanceValid(omen)) omen.End();
        _ambient.Unregister(b);
        int idx = _placed.FindIndex(p => p.Node == b);
        if (idx >= 0)
        {
            _placed.RemoveAt(idx);
            if (_selected == idx) _selected = Mathf.Max(0, _placed.FindIndex(p => p.Node.Name == "Keep"));
            else if (_selected > idx) _selected--;
        }
        _buildings.Remove(b);
        if (_hiddenScenery.Remove((rec.Row, rec.Col), out var scenery) && IsInstanceValid(scenery)) scenery.Visible = true;
        Effects.Clash(TileCenter(rec.Row, rec.Col) + new Vector3(0f, 0.04f, 0f), 1f, sparks: false);
        _buildNote = $"Removed {BuildingFactory.Display(b.Name)} from {TileName(rec.Row, rec.Col)}.";
        b.QueueFree();
        MoveSelectRing();
        RefreshUi();
    }

    // ---------------------------------------------------------------- selected panel

    /// <summary>Extra Selected-panel lines for a building placed in build mode: construction progress, then when it was built.</summary>
    private IEnumerable<string> BuildPanelLines(Node3D b, string gold, string dim)
    {
        int i = _built.FindIndex(x => x.Node == b);
        if (i < 0) yield break;
        var rec = _built[i];
        if (_sites.TryGetValue(b, out var site) && IsInstanceValid(site))
        {
            int pct = Mathf.RoundToInt(site.Progress * 100f);
            int filled = Mathf.Clamp(pct / 12, 0, 8);
            string bar = new string('▰', filled) + new string('▱', 8 - filled);
            yield return $"[color=#{gold}]Under construction[/color]  {pct}%";
            yield return $"{bar}  [color=#{dim}]{site.Step}[/color]";
        }
        else
        {
            double age = Time.GetTicksMsec() / 1000.0 - rec.At;
            string ago = age < 60 ? $"{age:0}s ago" : $"{age / 60:0} min ago";
            yield return $"[color=#8fd18a]Newly built[/color]  [color=#{dim}]#{rec.Number} · {ago}[/color]";
        }
    }

    // ---------------------------------------------------------------- batch preview

    /// <summary>
    /// `-- --build`: enters build mode, saves the ghost on a free tile and on a blocked one, places two buildings, saves one
    /// mid-construction and finished (with the Selected panel), checks the undo, then quits. Needs a window.
    /// </summary>
    private async void BatchBuild()
    {
        string dir = ExportDir();
        async Task Seconds(float s)
        {
            for (float t = 0f; t < s; t += (float)GetProcessDeltaTime()) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/build_{name}.png";
            GetViewport().GetTexture().GetImage().SavePng(path);
            GD.Print($"Saved {path}");
        }
        void Hover(int row, int col) => _mouseOverride = _camera.UnprojectPosition(TileCenter(row, col));

        _sky.JumpTo(DayPhase.Day);
        _hud.ShowTab(5);
        await Seconds(1f);
        _buildKind = System.Array.IndexOf(BuildKinds, "Chapel");
        StartPlacing();
        Hover(3, 3);
        await Seconds(0.5f);
        await Shot("ghost_free");
        Hover(2, 3);
        await Seconds(0.5f);
        await Shot("ghost_blocked");
        GD.Print($"Blocked reason on D3: {BlockReason(2, 3)}; on B4: {BlockReason(3, 1)}");

        PlaceBuilding("Chapel", 3, 3);
        await Seconds(1.4f);
        await Shot("construct");
        _buildKind = System.Array.IndexOf(BuildKinds, "Mint");
        EnsureGhost();
        PlaceBuilding("Mint", 5, 3);
        await Seconds(4f);
        _selected = _placed.FindIndex(p => p.Node == _built[0].Node);
        MoveSelectRing();
        RefreshUi();
        StopPlacing();
        await Seconds(0.3f);
        await Shot("done");
        _mouseOverride = null;
        int before = _placed.Count;
        RemoveLastPlaced();
        await Seconds(0.3f);
        GD.Print($"Undo: {before} → {_placed.Count} buildings; Mint tile free again: {BlockReason(5, 3) == null}");
        GetTree().Quit();
    }
}
