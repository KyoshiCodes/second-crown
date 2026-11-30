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
/// Prototype only: free, instant, and not part of the sim. F5 / F6 save and load placed buildings (<c>MainSave.cs</c>).
/// </summary>
public partial class Main
{
    /// <summary>What build mode can place: every building kind except the one-off Keep and the rim Walls / Gate.</summary>
    private static readonly string[] BuildKinds = BuildingFactory.Kinds.Where(k => k is not ("Keep" or "Walls" or "Gate")).ToArray();

    private static readonly Color GhostOk = new(0.42f, 0.96f, 0.58f);
    private static readonly Color GhostBlocked = new(1f, 0.43f, 0.36f);

    /// <summary>One building placed in build mode, newest last (Backspace removes the newest).</summary>
    private readonly record struct BuiltRecord(Node3D Node, int Row, int Col, double FinishedAt);

    private bool _placing;
    private int _buildKind;                 // index into BuildKinds
    private Node3D _ghost, _ghostFrame;
    private string _ghostKind;
    private StandardMaterial3D _ghostMat, _ghostFrameMat, _ghostFillMat;
    private (int Row, int Col)? _hover;
    private string _hoverBlock;
    private string _buildNote = "";
    private readonly List<BuiltRecord> _built = new();
    private readonly Dictionary<Node3D, ConstructionSite> _sites = new();
    private readonly Dictionary<(int, int), Node3D> _hiddenScenery = new();
    private Control _buildPage;
    private Button _placeButton, _undoBuildButton;
    private Label _buildKindLabel, _buildStatus, _buildHint;
    private Vector2? _mouseOverride;        // batch preview only: a fixed hover point instead of the real mouse

    private string BuildKind => BuildKinds[_buildKind];

    // ---------------------------------------------------------------- dock

    private void BuildBuildTab()
    {
        var page = _hud.AddTab("Build");
        _buildPage = page;
        // Two sections share the tab: Buildings (A) and Train units (I); the switch only changes what the tab shows.
        var segRow = GameHud.Row(page);
        _segBuild = Btn(segRow, () => ShowBuildSection(false), "A starts placing", "Buildings");
        _segTrain = Btn(segRow, () => ShowBuildSection(true), "I starts training", "Train units");
        foreach (var seg in new[] { _segBuild, _segTrain })
        {
            seg.ToggleMode = true;
            seg.Alignment = HorizontalAlignment.Center;
        }
        var build = new VBoxContainer();
        build.AddThemeConstantOverride("separation", 3);
        page.AddChild(build);
        _buildingsBox = build;
        BuildTrainSection(page);
        var kindRow = GameHud.Row(build);
        var previous = UiTheme.Button(kindRow, "◂", () => CycleBuildKind(-1), "[ (previous building)");
        _buildKindLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        kindRow.AddChild(_buildKindLabel);
        var next = UiTheme.Button(kindRow, "▸", () => CycleBuildKind(1), "] (next building)");
        foreach (var arrow in new[] { previous, next })
        {
            arrow.CustomMinimumSize = new Vector2(34f, 0f);
            arrow.Alignment = HorizontalAlignment.Center;
        }

        var actions = GameHud.Row(build);
        _placeButton = Btn(actions, TogglePlacing, "A (Esc / right-click exits)");
        _placeButton.ToggleMode = true;
        _undoBuildButton = Btn(actions, RemoveLastPlaced, "Backspace", "Undo last");
        _placeButton.Alignment = _undoBuildButton.Alignment = HorizontalAlignment.Center;

        _buildStatus = UiTheme.Caption();
        _buildHint = UiTheme.Caption();
        _buildHint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _buildHint.CustomMinimumSize = new Vector2(0f, 30f);
        build.AddChild(_buildStatus);
        build.AddChild(_buildHint);
    }

    private void RefreshBuildUi()
    {
        if (_placeButton == null) return;
        _segBuild.SetPressedNoSignal(!_trainSection);
        _segTrain.SetPressedNoSignal(_trainSection);
        _buildingsBox.Visible = !_trainSection;
        _trainBox.Visible = _trainSection;
        RefreshTrainUi();
        _placeButton.Text = _placing ? "Stop placing" : "Start placing";
        _placeButton.SetPressedNoSignal(_placing);
        _buildKindLabel.Text = BuildingFactory.Display(BuildKind);
        _undoBuildButton.Disabled = _built.Count == 0;
        _undoBuildButton.TooltipText = _built.Count == 0 ? "No placed buildings to undo"
            : $"Backspace · Remove {BuildingFactory.Display(_built[^1].Node.Name)} from {TileName(_built[^1].Row, _built[^1].Col)}";
        RefreshBuildStatus();
    }

    private void RefreshBuildStatus()
    {
        if (_placing && _hover is (int row, int col))
        {
            bool free = _hoverBlock == null;
            _buildStatus.Text = $"{TileName(row, col)} · {(free ? "Free tile" : "Blocked")}";
            _buildStatus.AddThemeColorOverride("font_color", free ? GhostOk : GhostBlocked.Lightened(0.2f));
            _buildHint.Text = free ? "Left-click to build." : _hoverBlock + ".";
            return;
        }

        _buildStatus.Text = _placing ? "Choose a tile" : "Placement off";
        _buildStatus.AddThemeColorOverride("font_color", _placing ? UiTheme.Gold : UiTheme.Dim);
        _buildHint.Text = _buildNote != "" ? _buildNote
            : _placing ? "Move the pointer onto the board. Esc stops placing."
            : "A to start · [ / ] to choose a building";
    }

    // ---------------------------------------------------------------- mode

    private void TogglePlacing()
    {
        if (_placing) StopPlacing();
        else StartPlacing();
    }

    private void StartPlacing()
    {
        if (VisitRefuses()) return;
        if (_training) StopTraining();
        _placing = true;
        _buildNote = "";
        _trainSection = false;
        _hud.ShowTab(_buildPage);
        EnsureGhost();
        RefreshUi();
    }

    private void StopPlacing()
    {
        _placing = false;
        _hover = null;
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
        EnsureGhostFrame();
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

    /// <summary>The see-through ghost materials and the tile frame, shared by build mode and train mode.</summary>
    private void EnsureGhostFrame()
    {
        // Keep the model lit for readable roofs and walls, and give it enough emission to read at night.
        _ghostMat ??= new StandardMaterial3D
        {
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Always, // only the front faces show: one clean see-through shape
            AlbedoColor = new Color(GhostOk, 0.64f),
            EmissionEnabled = true,
            Emission = GhostOk,
            EmissionEnergyMultiplier = 0.48f,
            Roughness = 1f,
        };
        _ghostFrameMat ??= new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = GhostOk,
        };
        _ghostFillMat ??= new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(GhostOk, 0.12f),
        };
        if (_ghostFrame == null)
        {
            _ghostFrame = new Node3D { Name = "GhostFrame", Visible = false };
            _ghostFrame.SetMeta("fx", true);
            AddChild(_ghostFrame);
            const float rim = TileSize / 2f - 0.10f;
            var backing = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor = new Color(0.07f, 0.09f, 0.08f),
            };
            void FramePart(Vector3 size, Vector3 pos, Material mat) =>
                _ghostFrame.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = size, Material = mat },
                    Position = pos,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });

            foreach (float edge in new[] { -rim, rim })
            {
                FramePart(new Vector3(2f * rim, 0.032f, 0.095f), new Vector3(0f, 0.024f, edge), backing);
                FramePart(new Vector3(0.095f, 0.032f, 2f * rim), new Vector3(edge, 0.024f, 0f), backing);
                FramePart(new Vector3(2f * rim, 0.014f, 0.052f), new Vector3(0f, 0.045f, edge), _ghostFrameMat);
                FramePart(new Vector3(0.052f, 0.014f, 2f * rim), new Vector3(edge, 0.045f, 0f), _ghostFrameMat);
                foreach (float corner in new[] { -rim, rim })
                {
                    FramePart(new Vector3(0.095f, 0.115f, 0.095f), new Vector3(edge, 0.06f, corner), backing);
                    FramePart(new Vector3(0.071f, 0.04f, 0.071f), new Vector3(edge, 0.125f, corner), _ghostFrameMat);
                }
            }
            _ghostFrame.AddChild(new MeshInstance3D
            {
                Name = "Fill",
                Mesh = new PlaneMesh { Size = Vector2.One * (2f * rim), Material = _ghostFillMat },
                Position = new Vector3(0f, 0.01f, 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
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
        (int, int)? hover = PlacementTileAt(mouse, out int r, out int c) ? (r, c) : null;
        bool constructing = false;
        string block = hover != null ? BlockReason(r, c, out constructing) : null;
        if (hover != _hover || block != _hoverBlock)
        {
            _hover = hover;
            _hoverBlock = block;
            RefreshBuildStatus();
        }
        bool show = hover != null;
        _ghostFrame.Visible = show;
        _ghost.Visible = show && !constructing;
        if (!show) return;

        var (row, col) = hover.Value;
        TintGhost(block == null);
        _ghost.Position = _ghostFrame.Position = TileCenter(row, col);
    }

    /// <summary>Green ghost and frame on a free tile, red where something stands (build and train mode alike).</summary>
    private void TintGhost(bool free, bool unit = false)
    {
        var color = free ? GhostOk : GhostBlocked;
        float opacity = free ? 0.64f : 0.48f;
        var modelColor = unit ? color.Darkened(0.36f * (1f - DayCycle.Darkness)) : color;
        _ghostMat.AlbedoColor = new Color(modelColor, unit ? opacity + 0.19f : opacity);
        _ghostMat.Emission = color;
        _ghostMat.EmissionEnergyMultiplier = unit
            ? Mathf.Lerp(0.25f, 0.76f, DayCycle.Darkness)
            : Mathf.Lerp(0.28f, 0.60f, DayCycle.Darkness);
        _ghostFrameMat.AlbedoColor = color;
        _ghostFillMat.AlbedoColor = new Color(color, free ? 0.12f : 0.18f);
    }

    /// <summary>Preview and click use the same board area, excluding the HUD cards.</summary>
    private bool PlacementTileAt(Vector2 screen, out int row, out int col)
    {
        row = col = -1;
        if (!_ui.Visible || _hud.HelpOpen || screen.Y < _hud.TopInset || !GetViewport().GetVisibleRect().HasPoint(screen))
            return false;
        bool Covers(Control card) => card.IsVisibleInTree() && card.GetGlobalRect().HasPoint(screen);
        if (Covers(_hud.Dock) || Covers(_selectionPanel.Panel) || Covers(_encounterPanel.Panel)
            || (_skillOverlay != null && Covers(_skillOverlay)) || (HeroSummaryOpen && Covers(_heroSummaryCard)))
            return false;
        return TileAt(screen, out row, out col);
    }

    /// <summary>The board tile under a screen point (ray to the ground plane), or false off the board.</summary>
    private bool TileAt(Vector2 screen, out int row, out int col)
    {
        row = col = -1;
        var origin = _camera.ProjectRayOrigin(screen);
        var dir = _camera.ProjectRayNormal(screen);
        if (Mathf.Abs(dir.Y) < 1e-4f) return false;
        var hit = origin + dir * (-origin.Y / dir.Y);
        col = Mathf.FloorToInt(hit.X / TileSize + 0.5f) + OriginCol;
        row = Mathf.FloorToInt(hit.Z / TileSize + 0.5f) + OriginRow;
        return row >= 0 && row < Rows && col >= 0 && col < Cols;
    }

    /// <summary>Why a tile cannot take a building (null when it is free): a building, a prop, or a unit stands there.</summary>
    private string BlockReason(int row, int col) => BlockReason(row, col, out _);

    private string BlockReason(int row, int col, out bool constructing)
    {
        constructing = false;
        int idx = _placed.FindIndex(p => p.Row == row && p.Col == col);
        if (idx >= 0)
        {
            var b = _placed[idx].Node;
            constructing = _sites.ContainsKey(b);
            return constructing ? $"{BuildingFactory.Display(b.Name)} is going up here" : $"{BuildingFactory.Display(b.Name)} stands here";
        }
        var prop = PropAtTile(row, col);
        if (prop != null) return $"{PropName(prop.Name)} stands here";
        var center = TileCenter(row, col);
        foreach (var u in AllUnits())
            if (u.Visible && NearTileCenter(u.GlobalPosition, center))
                return $"a {UnitFactory.Display(u.Kind)} is standing here";
        return null;
    }

    private Node3D PropAtTile(int row, int col)
    {
        var center = TileCenter(row, col);
        foreach (var child in GetNode<Node3D>("Props").GetChildren())
            if (child is Node3D prop && NearTileCenter(prop.GlobalPosition, center))
                return prop;
        return null;
    }

    private static bool NearTileCenter(Vector3 position, Vector3 center) =>
        Mathf.Abs(position.X - center.X) < 0.85f && Mathf.Abs(position.Z - center.Z) < 0.85f;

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
        if (!PlacementTileAt(screen, out int row, out int col)) return;
        string block = BlockReason(row, col);
        if (block != null)
        {
            _hover = (row, col);
            _hoverBlock = block;
            RefreshBuildStatus();
            return;
        }
        PlaceBuilding(BuildKind, row, col);
    }

    /// <summary>
    /// Puts a building on a tile. <paramref name="progress"/> below 1 starts (or, from a save, resumes) construction;
    /// 1 places it finished. <paramref name="select"/> makes it the selection (off while loading a save).
    /// </summary>
    private Node3D PlaceBuilding(string kind, int row, int col, float progress = 0f, bool select = true)
    {
        var tile = GetNode<Node3D>($"Board/Tile_{row}_{col}");
        // The tile's scenery (grove trees, meadow, field rows) gives way; it comes back if the building is removed.
        // Effects (a construction pop still fading, a site) and nodes already queued for deletion are not scenery.
        foreach (var child in tile.GetChildren())
            if (child is Node3D n && n.Name != "Ground" && n.Visible && !n.HasMeta("fx") && !n.IsQueuedForDeletion())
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
        _built.Add(new BuiltRecord(b, row, col, progress >= 1f ? Now : 0));

        if (kind == "Market") _marketOpenShown = null; // the copy follows market hours too
        if (progress >= 1f)
        {
            _ambient.Register(b); // already finished: machines, bells and lights run straight away
        }
        else
        {
            var site = new ConstructionSite { Name = "Construction", Building = b, Bounds = LocalBounds(b), StartProgress = progress };
            site.Finished += OnConstructionFinished;
            tile.AddChild(site);
            _sites[b] = site;
        }
        if (!select) return b;

        // The new building becomes the selection, so the Selected panel shows it going up.
        _selected = _placed.Count - 1;
        _unitSelected = false;
        MoveSelectRing();
        _buildNote = $"Placed {BuildingFactory.Display(kind)} on {TileName(row, col)}.";
        UpdatePlacement();
        RefreshUi();
        return b;
    }

    private void OnConstructionFinished(ConstructionSite site)
    {
        var b = site.Building;
        _sites.Remove(b);
        if (!IsInstanceValid(b)) return;
        _ambient.Register(b); // machines, bells, lights and activity start only once it is finished
        int index = _built.FindIndex(x => x.Node == b);
        if (index >= 0) _built[index] = _built[index] with { FinishedAt = Time.GetTicksMsec() / 1000.0 };
        RefreshUi();
    }

    /// <summary>Backspace: take away the newest placed building (finished or still going up) and bring the scenery back.</summary>
    private void RemoveLastPlaced()
    {
        if (!VisitRefuses()) RemoveNewestBuilt(fx: true);
    }

    /// <summary>Removes the newest placed building; <paramref name="fx"/> off (loading a save) skips the dust and the note.</summary>
    private void RemoveNewestBuilt(bool fx)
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
            site.SetProcess(false);
            site.GetParent()?.RemoveChild(site);
            site.QueueFree();
        }
        _fires.Remove(b); // the fire is a child of the building and goes with it
        _lastAction.Remove(b);
        if (_tileOmens.Remove(b, out var omen) && IsInstanceValid(omen)) omen.End();
        _ambient.Unregister(b);
        int idx = _placed.FindIndex(p => p.Node == b);
        if (idx >= 0)
        {
            _placed.RemoveAt(idx);
            if (_selected == idx)
            {
                _selected = Mathf.Max(0, _placed.FindIndex(p => p.Node.Name == "Keep"));
                if (!_unitSelected) MoveSelectRing();
                else _selectRing.Position = TileCenter(_placed[_selected].Row, _placed[_selected].Col);
            }
            else if (_selected > idx) _selected--;
        }
        _buildings.Remove(b);
        if (_hiddenScenery.Remove((rec.Row, rec.Col), out var scenery) && IsInstanceValid(scenery)) scenery.Visible = true;
        if (fx)
        {
            Effects.Clash(TileCenter(rec.Row, rec.Col) + new Vector3(0f, 0.04f, 0f), 1f, sparks: false);
            _buildNote = $"Removed {BuildingFactory.Display(b.Name)} from {TileName(rec.Row, rec.Col)}.";
        }
        // Out of the tree now (freed at the end of the frame), so the tile reads as free straight away and a building
        // placed on it in the same frame (loading a save) keeps its own name instead of being renamed by Godot.
        b.GetParent()?.RemoveChild(b);
        b.QueueFree();
        UpdatePlacement();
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
            int pct = Mathf.Min(99, Mathf.FloorToInt(site.Progress * 100f));
            int filled = pct * 8 / 100;
            yield return $"[color=#{gold}]Under construction[/color]  {pct}%";
            yield return $"[color=#{gold}]{new string('■', filled)}[/color][color=#{dim}]{new string('□', 8 - filled)}  {site.Step}[/color]";
        }
        else
        {
            int age = (int)(Time.GetTicksMsec() / 1000.0 - rec.FinishedAt);
            string ago = age < 5 ? "just now" : age < 60 ? $"{age}s ago" : $"{age / 60} min ago";
            yield return $"[color=#8fd18a]Built[/color]  [color=#{dim}]{ago}[/color]";
        }
    }

    // ---------------------------------------------------------------- batch preview

    /// <summary>
    /// `-- --build`: previews placement by day and snowy night, then checks the controls, fit and construction lifecycle.
    /// </summary>
    private async void BatchBuild()
    {
        string dir = ExportDir();
        bool passed = true;
        void Check(bool condition, string description)
        {
            if (condition) return;
            GD.PushError($"Build check failed: {description}");
            passed = false;
        }
        async Task Seconds(float s)
        {
            for (float t = 0f; t < s; t += (float)GetProcessDeltaTime()) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/build_{name}.png";
            var error = GetViewport().GetTexture().GetImage().SavePng(path);
            Check(error == Error.Ok, $"save {path}: {error}");
            if (error == Error.Ok) GD.Print($"Saved {path}");
        }
        void KeyPress(Key key)
        {
            GetViewport().PushInput(new InputEventKey { Keycode = key, Pressed = true });
            GetViewport().PushInput(new InputEventKey { Keycode = key, Pressed = false });
        }
        void Click(Vector2 screen, MouseButton button = MouseButton.Left)
        {
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = button, Position = screen, Pressed = true });
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = button, Position = screen, Pressed = false });
        }
        Vector2 ScreenTile(int row, int col) => _camera.UnprojectPosition(TileCenter(row, col));
        void Hover(int row, int col) => _mouseOverride = ScreenTile(row, col);

        _sky.JumpTo(DayPhase.Day);
        _buildKind = System.Array.IndexOf(BuildKinds, "Chapel");
        KeyPress(Key.A);
        Check(_placing && _buildPage.Visible, "A enters placement and opens Build");
        KeyPress(Key.Bracketright);
        Check(BuildKind == "Infirmary", "] advances the building choice");
        KeyPress(Key.Bracketleft);
        Check(BuildKind == "Chapel", "[ returns to the previous building");
        Hover(3, 3);
        await Seconds(0.5f);
        foreach (var (row, col) in new[] { (3, 3), (3, 4), (5, 0), (5, 2), (5, 3), (5, 4) })
            Check(PlacementTileAt(ScreenTile(row, col), out int r, out int c) && (r, c) == (row, col)
                  && BlockReason(row, col) == null, $"free tile {TileName(row, col)} is reachable at home");
        Check(_ghost.Visible && _ghost.Position.IsEqualApprox(TileCenter(3, 3)), "the free ghost is seated on D4");
        var previewTransform = _ghost.GlobalTransform;
        await Shot("ghost_free");
        Hover(2, 3);
        await Seconds(0.2f);
        Click(_mouseOverride.Value);
        Check(_hoverBlock?.Contains("Barracks") == true && _built.Count == 0, "clicking the Barracks tile is blocked");
        await Shot("ghost_blocked");
        Check(BlockReason(3, 1)?.Contains("Catapult") == true, "an occupied unit tile is blocked");
        Check(BlockReason(3, 2)?.Contains("Well") == true, "a prop tile is blocked");
        Check(!PlacementTileAt(_selectionPanel.Panel.GetGlobalRect().GetCenter(), out _, out _), "the Selected card blocks placement");

        Hover(3, 3);
        Click(_mouseOverride.Value);
        var chapel = SelectedBuilding;
        Check(_sites.ContainsKey(chapel) && chapel.Name == "Chapel", "placement selects the new Chapel immediately");
        await Seconds(1.65f);
        Check(_selectionPanel.Body.Text.Contains("Raising building") && !_ghost.Visible && _ghostFrame.Visible,
            "Selected shows progress and the scaffold is visible through the placement marker");
        await Shot("construct");
        await Seconds(1.9f);
        Check(chapel.GlobalTransform.IsEqualApprox(previewTransform), "the finished Chapel matches the preview height and scale");
        Check(!_sites.ContainsKey(chapel) && _ambient.HasMotion(chapel), "the finished Chapel's bell is registered");
        Check(_selectionPanel.Body.Text.Contains("just now") && !_selectionPanel.Body.Text.Contains("Under construction"),
            "Selected switches to the completion state");
        KeyPress(Key.Escape);
        Check(!_placing && !_ghost.Visible, "Esc stops placement");
        await Shot("done");

        KeyPress(Key.N);
        KeyPress(Key.Key3);
        _buildKind = System.Array.IndexOf(BuildKinds, "Mint");
        KeyPress(Key.A);
        Hover(5, 2);
        await Seconds(2.8f);
        Check(DayCycle.Phase == DayPhase.Night && WeatherFx.Current == Weather.Snow, "N and 3 switch to snowy night");
        await Shot("night_ghost_free");
        Hover(2, 3);
        await Seconds(0.2f);
        await Shot("night_ghost_blocked");

        Hover(5, 3);
        Click(_mouseOverride.Value);
        await Seconds(1.45f);
        await Shot("night_construct");
        KeyPress(Key.Backspace);
        Check(_built.Count == 1 && BlockReason(5, 3) == null && _sites.Count == 0
            && !_hiddenScenery.ContainsKey((5, 3)), "Backspace undoes an active site and restores its tile");
        Click(_hud.Dock.GetGlobalRect().GetCenter(), MouseButton.Right);
        Check(!_placing, "right-click over the dock stops placement");
        _mouseOverride = null;
        KeyPress(Key.Backspace);
        Check(_built.Count == 0 && BlockReason(3, 3) == null && !_ambient.HasMotion(chapel)
            && _undoBuildButton.Disabled, "undo also removes a finished building while placement is off");
        if (passed) GD.Print("Build checks passed: controls, six free tiles, construction and undo.");
        GetTree().Quit(passed ? 0 : 1);
    }
}
