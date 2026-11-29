using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Entry point. Builds a 3x3 tile board with the five prototype buildings,
/// an isometric camera, the sky/weather controller and a small control panel.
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
    private SkyController _sky;
    private IsoCamera _camera;
    private Button _dayNightButton;
    private Button _weatherButton;
    private Label _status;
    private CanvasLayer _ui;

    public override void _Ready()
    {
        Palette.Init();

        _sky = new SkyController { Name = "Sky" };
        AddChild(_sky);

        BuildBoard();

        _camera = new IsoCamera { Name = "IsoCamera" };
        AddChild(_camera);

        BuildUi();
        _sky.Changed += RefreshUi;
        RefreshUi();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            switch (key.Keycode)
            {
                case Key.N: _sky.ToggleDayNight(); break;
                case Key.W: _sky.CycleWeather(); break;
                case Key.Key1: _sky.SetWeather(Weather.Clear); break;
                case Key.Key2: _sky.SetWeather(Weather.Rain); break;
                case Key.Key3: _sky.SetWeather(Weather.Snow); break;
                case Key.Q: _camera.SnapRotate(-1); break;
                case Key.E: _camera.SnapRotate(1); break;
                case Key.P: _camera.ToggleProjection(); RefreshUi(); break;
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
            var tile = new Node3D
            {
                Name = $"Tile_{row}_{col}",
                Position = new Vector3((col - 1) * TileSize, 0f, (row - 1) * TileSize),
            };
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

    // ---------------------------------------------------------------- UI

    private void BuildUi()
    {
        var layer = _ui = new CanvasLayer { Name = "UI" };
        AddChild(layer);

        var panel = new PanelContainer { Position = new Vector2(12f, 12f) };
        layer.AddChild(panel);

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        panel.AddChild(box);

        box.AddChild(new Label { Text = "Second Crown — building prototypes" });
        _dayNightButton = AddButton(box, () => _sky.ToggleDayNight());
        _weatherButton = AddButton(box, () => _sky.CycleWeather());
        AddButton(box, ExportGltf).Text = "Export glTF  [F9]";
        AddButton(box, SaveScreenshot).Text = "Save PNG  [F10]";
        box.AddChild(new Label
        {
            Text = "Q / E rotate 90°   Wheel zoom\nP ortho / perspective   1 2 3 weather",
            Modulate = new Color(1f, 1f, 1f, 0.75f),
        });

        _status = new Label { Modulate = new Color(1f, 1f, 1f, 0.75f) };
        box.AddChild(_status);
    }

    private static Button AddButton(Container parent, System.Action onPressed)
    {
        // FocusMode None keeps keyboard shortcuts working after a click.
        var b = new Button { FocusMode = Control.FocusModeEnum.None, Alignment = HorizontalAlignment.Left };
        b.Pressed += onPressed;
        parent.AddChild(b);
        return b;
    }

    private void RefreshUi()
    {
        _dayNightButton.Text = $"{(_sky.IsNight ? "Night" : "Day")} — toggle  [N]";
        _weatherButton.Text = $"Weather: {_sky.Weather} — cycle  [W]";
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

    /// <summary>Writes one .glb per building with base (clear-weather) colours.</summary>
    private void ExportGltf()
    {
        string dir = ExportDir();
        Palette.ApplyWeather(Weather.Clear);
        int written = 0;
        foreach (var building in _buildings)
        {
            var doc = new GltfDocument();
            var state = new GltfState();
            if (doc.AppendFromScene(building, state) != Error.Ok) continue;
            if (doc.WriteToFilesystem(state, $"{dir}/{building.Name}.glb") == Error.Ok) written++;
        }
        _sky.ReapplyMaterials();
        _status.Text = $"Exported {written}/{_buildings.Count} .glb to\n{dir}";
        GD.Print(_status.Text);
    }

    /// <summary>Saves the current view as a PNG with the control panel hidden.</summary>
    private async void SaveScreenshot()
    {
        string stamp = Time.GetDatetimeStringFromSystem().Replace(":", "-");
        string path = $"{ExportDir()}/board_{stamp}.png";
        _ui.Visible = false;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var err = GetViewport().GetTexture().GetImage().SavePng(path);
        _ui.Visible = true;
        _status.Text = err == Error.Ok ? $"Saved {path}" : $"PNG save failed: {err}";
        GD.Print(_status.Text);
    }
}
