using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// First screen (scenes/menu.tscn, the project's main scene). Two views over one 3D backdrop (<see cref="MenuStage"/>):
///   Title    "Second Crown", subtitle, and Play / Gallery / Quit. Play loads scenes/main.tscn (the 6x6 board).
///   Gallery  every exported building and unit in a list on the left; the picked model turns on a plinth on the
///            right, with wear stage (clean / worn / damaged) and, for units, pose (idle / walk / ready / attack).
/// Keys: Enter = Play, G = Gallery, Esc = back from the gallery (or quit from the title), Up / Down = previous / next
/// model in the gallery. Batch flags (-- --export, --shots, --skirmish, --gallery, --ui) skip the menu and go
/// straight to the board, which runs them.
/// </summary>
public partial class MainMenu : Control
{
    public const string BoardScene = "res://scenes/main.tscn";
    public const string MenuScene = "res://scenes/menu.tscn";

    private static readonly string[] BoardFlags = { "--export", "--shots", "--skirmish", "--gallery", "--ui" };

    private SubViewportContainer _view;
    private MenuStage _stage;
    private Control _title, _gallery;
    private Label _loading;
    private VBoxContainer _list;
    private Label _modelName, _modelInfo;
    private HBoxContainer _poseRow;
    private Button _buildingsTab, _unitsTab, _playButton;
    private Button[] _wearButtons, _poseButtons;
    private bool _showUnits;
    private int _index;
    private WearStage _wear = WearStage.Clean;
    private string _pose = "idle";
    private bool _dragging;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        if (args.Any(a => BoardFlags.Contains(a)))
        {
            // Batch runs: the board scene owns them. "--ui" wants a menu shot first, so it is taken here.
            if (args.Contains("--ui")) { BuildScreens(); CallDeferred(MethodName.BatchUiShots); }
            else CallDeferred(MethodName.GoToBoard);
            return;
        }
        BuildScreens();
        ShowTitle();
    }

    private void BuildScreens()
    {
        // The board may have left the shared materials tinted for rain / snow and the cards in their night tint.
        Palette.Init();
        Palette.ApplyWeather(Weather.Clear);
        UiTheme.SetDarkness(0f);

        Theme = UiTheme.Theme;
        SetAnchorsPreset(LayoutPreset.FullRect);

        // ---- 3D backdrop (a walnut fill shows behind the gallery list, where the viewport is pulled aside)
        var fill = new ColorRect { Color = new Color(0.07f, 0.065f, 0.06f), MouseFilter = MouseFilterEnum.Ignore };
        fill.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(fill);
        _view = new SubViewportContainer { Name = "Stage", Stretch = true, MouseFilter = MouseFilterEnum.Stop };
        _view.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_view);
        var vp = new SubViewport
        {
            OwnWorld3D = true,
            Msaa3D = Viewport.Msaa.Msaa2X,
            HandleInputLocally = false,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        _view.AddChild(vp);
        _stage = new MenuStage { Name = "MenuStage" };
        vp.AddChild(_stage);
        _view.GuiInput += OnStageInput;

        BuildTitle();
        BuildGallery();

        _loading = UiTheme.Heading("Raising the hold…", 22);
        _loading.SetAnchorsPreset(LayoutPreset.Center);
        _loading.GrowHorizontal = GrowDirection.Both;
        _loading.GrowVertical = GrowDirection.Both;
        _loading.Visible = false;
        AddChild(_loading);
    }

    // ---------------------------------------------------------------- title

    private void BuildTitle()
    {
        _title = new Control { Name = "Title", MouseFilter = MouseFilterEnum.Ignore };
        _title.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_title);

        // Left-hand shade so the title reads over the bright sky.
        var shade = new TextureRect
        {
            Texture = new GradientTexture2D
            {
                Gradient = new Gradient
                {
                    Offsets = new[] { 0f, 0.55f, 1f },
                    Colors = new[] { new Color(0.04f, 0.035f, 0.03f, 0.88f), new Color(0.04f, 0.035f, 0.03f, 0.45f), new Color(0f, 0f, 0f, 0f) },
                },
                FillFrom = new Vector2(0f, 0f),
                FillTo = new Vector2(1f, 0f),
                Width = 256,
                Height = 4,
            },
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        shade.AnchorBottom = 1f;
        shade.AnchorRight = 0.5f;
        _title.AddChild(shade);

        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 10);
        col.AnchorTop = 0.5f;
        col.AnchorBottom = 0.5f;
        col.OffsetLeft = 84f;
        col.OffsetTop = -190f;
        col.OffsetBottom = 190f;
        col.OffsetRight = 520f;
        _title.AddChild(col);

        var kicker = UiTheme.Caption("A KINGDOM-BUILDER OF HOLDS AND WARS", 12);
        kicker.AddThemeColorOverride("font_color", UiTheme.GoldDeep);
        col.AddChild(kicker);
        var title = UiTheme.Heading("Second Crown", 56);
        title.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.6f));
        title.AddThemeConstantOverride("shadow_offset_y", 3);
        col.AddChild(title);
        var sub = new Label { Text = "Raise a hold, weather the seasons, and hold the line\nwhen the banners come over the hill." };
        sub.AddThemeFontSizeOverride("font_size", 16);
        sub.AddThemeColorOverride("font_color", new Color(UiTheme.Text, 0.9f));
        col.AddChild(sub);
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 14f), MouseFilter = MouseFilterEnum.Ignore });

        _playButton = UiTheme.MenuButton(col, "Play", Play);
        _playButton.TooltipText = "Open the 6×6 board  (Enter)";
        UiTheme.MenuButton(col, "Gallery", ShowGallery).TooltipText = "Every building and unit model  (G)";
        UiTheme.MenuButton(col, "Quit", () => GetTree().Quit()).TooltipText = "Close the prototype  (Esc)";

        var foot = UiTheme.Caption("Godot 4.7.2 prototype · buildings & units · not the live game");
        foot.AnchorTop = 1f;
        foot.AnchorBottom = 1f;
        foot.OffsetLeft = 84f;
        foot.OffsetTop = -40f;
        foot.OffsetRight = 700f;
        _title.AddChild(foot);
    }

    private void ShowTitle()
    {
        _title.Visible = true;
        _gallery.Visible = false;
        _view.OffsetLeft = 0f;
        _stage.ShowDiorama();
        _playButton.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void Play()
    {
        _title.Visible = false;
        _gallery.Visible = false;
        _loading.Visible = true;
        CallDeferred(MethodName.GoToBoardSoon);
    }

    private async void GoToBoardSoon()
    {
        // Two frames so "Raising the hold…" is on screen while the board builds.
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        GoToBoard();
    }

    private void GoToBoard() => GetTree().ChangeSceneToFile(BoardScene);

    // ---------------------------------------------------------------- gallery

    private void BuildGallery()
    {
        _gallery = new Control { Name = "Gallery", MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        _gallery.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_gallery);

        var card = new PanelContainer { Name = "GalleryCard" };
        card.AddThemeStyleboxOverride("panel", UiTheme.Card);
        card.AnchorBottom = 1f;
        card.OffsetLeft = UiTheme.Margin;
        card.OffsetTop = UiTheme.Margin;
        card.OffsetRight = GalleryWidth - UiTheme.Margin;
        card.OffsetBottom = -UiTheme.Margin;
        _gallery.AddChild(card);

        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", UiTheme.Gap);
        card.AddChild(col);

        col.AddChild(UiTheme.Heading("Gallery", 22));
        col.AddChild(UiTheme.Caption("The models behind the .glb exports. Drag to turn, wheel to zoom."));

        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride("separation", 4);
        col.AddChild(tabs);
        var group = new ButtonGroup();
        _buildingsTab = UiTheme.Button(tabs, $"Buildings ({MenuStage.Buildings.Count})", () => SetCategory(false), fill: true);
        _unitsTab = UiTheme.Button(tabs, $"Units ({MenuStage.Units.Count})", () => SetCategory(true), fill: true);
        foreach (var b in new[] { _buildingsTab, _unitsTab })
        {
            b.ToggleMode = true;
            b.ButtonGroup = group;
            b.Alignment = HorizontalAlignment.Center;
        }

        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        col.AddChild(scroll);
        _list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _list.AddThemeConstantOverride("separation", 2);
        scroll.AddChild(_list);

        col.AddChild(new HSeparator());
        col.AddChild(UiTheme.Caption("Wear stage"));
        var wearRow = new HBoxContainer();
        wearRow.AddThemeConstantOverride("separation", 4);
        col.AddChild(wearRow);
        var wearGroup = new ButtonGroup();
        _wearButtons = new[] { WearStage.Clean, WearStage.Worn, WearStage.Damaged }.Select(s =>
        {
            var b = UiTheme.Button(wearRow, s.ToString(), () => { _wear = s; ShowCurrent(); }, fill: true);
            b.ToggleMode = true;
            b.ButtonGroup = wearGroup;
            b.Alignment = HorizontalAlignment.Center;
            return b;
        }).ToArray();
        _wearButtons[0].ButtonPressed = true;

        _poseRow = new HBoxContainer();
        _poseRow.AddThemeConstantOverride("separation", 4);
        col.AddChild(_poseRow);
        var poseGroup = new ButtonGroup();
        _poseButtons = new[] { "idle", "walk", "ready", "attack" }.Select(p =>
        {
            var b = UiTheme.Button(_poseRow, char.ToUpper(p[0]) + p[1..], () => { _pose = p; _stage.SetPose(p); }, fill: true);
            b.ToggleMode = true;
            b.ButtonGroup = poseGroup;
            b.Alignment = HorizontalAlignment.Center;
            return b;
        }).ToArray();
        _poseButtons[0].ButtonPressed = true;

        col.AddChild(new HSeparator());
        UiTheme.MenuButton(col, "Back", ShowTitle, width: 0f).CustomMinimumSize = new Vector2(0f, 36f);

        // Name plate over the model (bottom centre of the viewport area).
        var plate = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        plate.AddThemeStyleboxOverride("panel", UiTheme.Card);
        plate.AnchorLeft = 0f;
        plate.AnchorRight = 1f;
        plate.AnchorTop = 1f;
        plate.AnchorBottom = 1f;
        plate.OffsetLeft = GalleryWidth + 120f;
        plate.OffsetRight = -120f;
        plate.OffsetTop = -84f;
        plate.OffsetBottom = -UiTheme.Margin - 6f;
        _gallery.AddChild(plate);
        var plateCol = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        plateCol.AddThemeConstantOverride("separation", 0);
        plate.AddChild(plateCol);
        _modelName = UiTheme.Heading("", 20);
        _modelName.HorizontalAlignment = HorizontalAlignment.Center;
        plateCol.AddChild(_modelName);
        _modelInfo = UiTheme.Caption();
        _modelInfo.HorizontalAlignment = HorizontalAlignment.Center;
        plateCol.AddChild(_modelInfo);
    }

    private const float GalleryWidth = 300f;

    private void ShowGallery()
    {
        _title.Visible = false;
        _gallery.Visible = true;
        _view.OffsetLeft = GalleryWidth; // the model centres in the space right of the list
        SetCategory(_showUnits);
    }

    private void SetCategory(bool units)
    {
        _showUnits = units;
        (units ? _unitsTab : _buildingsTab).ButtonPressed = true;
        _poseRow.Visible = units;
        foreach (var c in _list.GetChildren())
        {
            _list.RemoveChild(c);
            c.QueueFree();
        }
        var kinds = units ? MenuStage.Units : MenuStage.Buildings;
        var group = new ButtonGroup();
        for (int i = 0; i < kinds.Count; i++)
        {
            int idx = i;
            string label = units ? UnitFactory.Display(kinds[i]) : BuildingFactory.Display(kinds[i]);
            var b = UiTheme.Button(_list, label, () => Pick(idx), fill: true);
            b.ToggleMode = true;
            b.ButtonGroup = group;
        }
        Pick(0);
    }

    private void Pick(int index)
    {
        var kinds = _showUnits ? MenuStage.Units : MenuStage.Buildings;
        _index = Mathf.PosMod(index, kinds.Count);
        if (_list.GetChildCount() > _index && _list.GetChild(_index) is Button b) b.ButtonPressed = true;
        ShowCurrent();
    }

    private void ShowCurrent()
    {
        var kinds = _showUnits ? MenuStage.Units : MenuStage.Buildings;
        string kind = kinds[_index];
        _stage.SetPose(_pose);
        _stage.ShowModel(kind, _showUnits, _wear);

        string suffix = _wear == WearStage.Clean ? "" : $"_{_wear.ToString().ToLower()}";
        string file = $"{kind}{suffix}.glb";
        bool exported = File.Exists(ProjectSettings.GlobalizePath($"res://exports/{file}"));
        _modelName.Text = _showUnits ? UnitFactory.Display(kind) : BuildingFactory.Display(kind);
        string what = _showUnits ? (UnitFactory.Mounted(kind) ? "mounted unit" : kind == "Catapult" ? "siege engine" : "foot unit") : "building";
        _modelInfo.Text = $"{what}  ·  {_wear.ToString().ToLower()}  ·  {file}{(exported ? "  ✓ in exports/" : "  (not exported yet: F8 / F9 on the board)")}";
    }

    private void OnStageInput(InputEvent e)
    {
        if (!_gallery.Visible) return;
        if (e is InputEventMouseButton mb)
        {
            if (mb.ButtonIndex == MouseButton.Left) _dragging = mb.Pressed;
            else if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelUp) _stage.Zoom(0.9f);
            else if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelDown) _stage.Zoom(1.1f);
        }
        else if (e is InputEventMouseMotion mm && _dragging)
        {
            _stage.Drag(mm.Relative);
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (_loading.Visible) return;
        if (_gallery.Visible)
        {
            switch (key.Keycode)
            {
                case Key.Escape or Key.Backspace: ShowTitle(); break;
                case Key.Down or Key.S: Pick(_index + 1); break;
                case Key.Up or Key.W: Pick(_index - 1); break;
                case Key.Tab: SetCategory(!_showUnits); break;
                default: return;
            }
        }
        else
        {
            switch (key.Keycode)
            {
                case Key.Enter or Key.KpEnter: Play(); break; // a focused menu button takes Enter itself first
                case Key.G: ShowGallery(); break;
                case Key.Escape: GetTree().Quit(); break;
                default: return;
            }
        }
        GetViewport().SetInputAsHandled();
    }

    // ---------------------------------------------------------------- batch

    /// <summary>-- --ui: saves ui_menu.png and ui_gallery_*.png here, then opens the board, which saves the board shots.</summary>
    private async void BatchUiShots()
    {
        async Task Frames(int n)
        {
            for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string dir = ProjectSettings.GlobalizePath(OS.HasFeature("editor") ? "res://exports" : "user://exports");
            DirAccess.MakeDirRecursiveAbsolute(dir);
            string path = $"{dir}/ui_{name}.png";
            GetViewport().GetTexture().GetImage().SavePng(path);
            GD.Print($"Saved {path}");
        }
        ShowTitle();
        await Frames(45);
        await Shot("menu");
        ShowGallery();
        Pick(4); // Keep
        await Frames(30);
        await Shot("gallery_building");
        SetCategory(true);
        Pick(5); // Knight
        _pose = "ready";
        _poseButtons[2].ButtonPressed = true;
        _stage.SetPose("ready");
        await Frames(40);
        await Shot("gallery_unit");
        GoToBoard();
    }
}
