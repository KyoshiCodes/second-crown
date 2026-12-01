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
/// model in the gallery. Batch flags (-- --export, --shots, --skirmish, --gallery, --ui, --build, --train, --stores, --save, --player, --shared, --login, --bridge) skip the menu and go
/// straight to the board, which runs them.
/// </summary>
public partial class MainMenu : Control
{
    public const string BoardScene = "res://scenes/main.tscn";
    public const string MenuScene = "res://scenes/menu.tscn";

    private static readonly string[] BoardFlags = { "--export", "--shots", "--skirmish", "--gallery", "--ui", "--build", "--train", "--stores", "--save", "--player", "--shared", "--login", "--hero", "--gear", "--guild", "--raid", "--research", "--bridge" };
    internal static bool IsBoardBatch(string[] args) => args.Any(a => BoardFlags.Contains(a) || a.StartsWith("--bridge="));

    private SubViewportContainer _view;
    private MenuStage _stage;
    private Control _title, _gallery;
    private ColorRect _transitionOverlay;
    private ScrollContainer _scroll;
    private VBoxContainer _list;
    private Label _modelName, _modelInfo, _poseHeader;
    private HBoxContainer _poseRow;
    private Button _buildingsTab, _unitsTab, _playButton;
    private Button[] _wearButtons, _poseButtons;
    private bool _showUnits;
    private int _index;
    private WearStage _wear = WearStage.Clean;
    private string _pose = "idle";
    private bool _dragging, _leaving;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        if (IsBoardBatch(args))
        {
            // Batch runs: the board scene owns them. "--ui" wants a menu shot first, so it is taken here.
            if (args.Contains("--ui")) { BuildScreens(); CallDeferred(MethodName.BatchUiShots); }
            else CallDeferred(MethodName.GoToBoard);
            return;
        }
        BuildScreens();
        ShowTitle();
        var veil = UiTheme.FadeVeil(this, 1f);
        var fade = CreateTween();
        fade.TweenProperty(veil, "color:a", 0f, 0.22);
        fade.TweenCallback(Callable.From(veil.QueueFree));
    }

    private void BuildScreens()
    {
        // The board may have left the shared materials tinted for rain / snow and the cards in their night tint.
        Palette.Init();
        Palette.ApplyWeather(Weather.Clear);
        WeatherFx.Apply(GetTree(), Weather.Clear, instant: true);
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

        _transitionOverlay = new ColorRect
        {
            Name = "TransitionOverlay",
            Color = new Color(0.05f, 0.048f, 0.045f, 0.92f),
            MouseFilter = MouseFilterEnum.Stop,
            Visible = false,
            Modulate = new Color(1f, 1f, 1f, 0f),
        };
        _transitionOverlay.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_transitionOverlay);

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        _transitionOverlay.AddChild(center);

        var loadCard = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        loadCard.AddThemeStyleboxOverride("panel", UiTheme.ModalCard);
        center.AddChild(loadCard);

        var loadCol = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        loadCol.AddThemeConstantOverride("separation", 6);
        loadCard.AddChild(loadCol);
        loadCol.AddChild(UiTheme.Crest(24, 30));
        var loadHeading = UiTheme.Heading("Raising the hold…", 22);
        loadHeading.HorizontalAlignment = HorizontalAlignment.Center;
        loadCol.AddChild(loadHeading);
        var loadSub = UiTheme.Caption("Preparing the 6×6 board");
        loadSub.HorizontalAlignment = HorizontalAlignment.Center;
        loadCol.AddChild(loadSub);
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
        col.OffsetTop = -205f;
        col.OffsetBottom = 205f;
        col.OffsetRight = 540f;
        _title.AddChild(col);

        var kickerRow = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        kickerRow.AddThemeConstantOverride("separation", 8);
        col.AddChild(kickerRow);
        kickerRow.AddChild(UiTheme.Crest(18, 22));
        var kicker = UiTheme.Caption("A KINGDOM-BUILDER OF HOLDS AND WARS", 12);
        kicker.VerticalAlignment = VerticalAlignment.Center;
        kicker.AddThemeColorOverride("font_color", UiTheme.GoldDeep);
        kickerRow.AddChild(kicker);

        var title = UiTheme.Heading("Second Crown", 56);
        title.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.6f));
        title.AddThemeConstantOverride("shadow_offset_y", 3);
        col.AddChild(title);
        var sub = new Label { Text = "Raise a hold, weather the seasons, and hold the line\nwhen the banners come over the hill." };
        sub.AddThemeFontSizeOverride("font_size", 16);
        sub.AddThemeColorOverride("font_color", new Color(UiTheme.Text, 0.9f));
        col.AddChild(sub);

        col.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 4f), MouseFilter = MouseFilterEnum.Ignore });
        col.AddChild(UiTheme.GoldRule(160f));
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 6f), MouseFilter = MouseFilterEnum.Ignore });

        _playButton = UiTheme.MenuButton(col, "Play", Play, primary: true);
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

        var keysFoot = UiTheme.Caption("Enter Play · G Gallery · Esc Quit");
        keysFoot.AnchorLeft = 1f;
        keysFoot.AnchorRight = 1f;
        keysFoot.AnchorTop = 1f;
        keysFoot.AnchorBottom = 1f;
        keysFoot.OffsetLeft = -360f;
        keysFoot.OffsetRight = -40f;
        keysFoot.OffsetTop = -40f;
        keysFoot.HorizontalAlignment = HorizontalAlignment.Right;
        _title.AddChild(keysFoot);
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
        if (_leaving) return;
        _leaving = true;
        _title.Visible = false;
        _gallery.Visible = false;
        _transitionOverlay.Visible = true;
        CallDeferred(MethodName.GoToBoardSoon);
    }

    private async void GoToBoardSoon()
    {
        var tween = CreateTween();
        tween.TweenProperty(_transitionOverlay, "modulate:a", 1f, 0.18);
        await ToSignal(tween, Tween.SignalName.Finished);
        // Two frames so the card sits cleanly before the scene load hitches.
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

        // Soft edge shadow where the sidebar meets the 3D viewport.
        var edgeShadow = new TextureRect
        {
            Texture = new GradientTexture2D
            {
                Gradient = new Gradient
                {
                    Offsets = new[] { 0f, 1f },
                    Colors = new[] { new Color(0.03f, 0.028f, 0.025f, 0.55f), new Color(0f, 0f, 0f, 0f) },
                },
                FillFrom = new Vector2(0f, 0f),
                FillTo = new Vector2(1f, 0f),
                Width = 32,
                Height = 4,
            },
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        edgeShadow.AnchorBottom = 1f;
        edgeShadow.OffsetLeft = GalleryWidth;
        edgeShadow.OffsetRight = GalleryWidth + 24f;
        _gallery.AddChild(edgeShadow);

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
        col.AddChild(UiTheme.Caption("The models behind the .glb exports."));

        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride("separation", 4);
        col.AddChild(tabs);
        var group = new ButtonGroup();
        _buildingsTab = UiTheme.Button(tabs, $"Buildings ({MenuStage.Buildings.Count})", () => SetCategory(false), "Tab", fill: true);
        _unitsTab = UiTheme.Button(tabs, $"Units ({MenuStage.Units.Count})", () => SetCategory(true), "Tab", fill: true);
        foreach (var b in new[] { _buildingsTab, _unitsTab })
        {
            b.ToggleMode = true;
            b.ButtonGroup = group;
            b.Alignment = HorizontalAlignment.Center;
        }

        _scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        col.AddChild(_scroll);
        _list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _list.AddThemeConstantOverride("separation", 2);
        _scroll.AddChild(_list);

        col.AddChild(new HSeparator());
        col.AddChild(UiTheme.Caption("Wear stage (1 / 2 / 3)"));
        var wearRow = new HBoxContainer();
        wearRow.AddThemeConstantOverride("separation", 4);
        col.AddChild(wearRow);
        var wearGroup = new ButtonGroup();
        _wearButtons = new[] { WearStage.Clean, WearStage.Worn, WearStage.Damaged }.Select((s, i) =>
        {
            var b = UiTheme.Button(wearRow, s.ToString(), () => { _wear = s; ShowCurrent(); }, $"{i + 1}", fill: true);
            b.ToggleMode = true;
            b.ButtonGroup = wearGroup;
            b.Alignment = HorizontalAlignment.Center;
            return b;
        }).ToArray();
        _wearButtons[0].ButtonPressed = true;

        _poseHeader = UiTheme.Caption("Unit pose");
        col.AddChild(_poseHeader);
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
        var backBtn = UiTheme.MenuButton(col, "Back", ShowTitle, width: 0f);
        backBtn.CustomMinimumSize = new Vector2(0f, 36f);
        backBtn.FocusMode = FocusModeEnum.None;
        backBtn.TooltipText = "Back to title  (Esc / Backspace)";

        var galleryHint = UiTheme.Caption("Drag spin · Wheel zoom · R / right-click reset");
        galleryHint.HorizontalAlignment = HorizontalAlignment.Center;
        col.AddChild(galleryHint);

        // Name plate over the model (bottom centre of the viewport area).
        var plate = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        plate.AddThemeStyleboxOverride("panel", UiTheme.Card);
        plate.AnchorLeft = 0f;
        plate.AnchorRight = 1f;
        plate.AnchorTop = 1f;
        plate.AnchorBottom = 1f;
        plate.OffsetLeft = GalleryWidth + 48f;
        plate.OffsetRight = -48f;
        plate.OffsetTop = -78f;
        plate.OffsetBottom = -UiTheme.Margin - 6f;
        _gallery.AddChild(plate);
        var plateCol = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        plateCol.AddThemeConstantOverride("separation", 2);
        plate.AddChild(plateCol);
        _modelName = UiTheme.Heading("", 20);
        _modelName.HorizontalAlignment = HorizontalAlignment.Center;
        plateCol.AddChild(_modelName);
        _modelInfo = UiTheme.Caption();
        _modelInfo.HorizontalAlignment = HorizontalAlignment.Center;
        _modelInfo.ClipText = true;
        _modelInfo.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        plateCol.AddChild(_modelInfo);
    }

    private const float GalleryWidth = 300f;

    private void ShowGallery()
    {
        _title.Visible = false;
        _gallery.Visible = true;
        _view.OffsetLeft = GalleryWidth; // the model centres in the space right of the list
        GetViewport().GuiReleaseFocus();
        SetCategory(_showUnits);
    }

    private void SetCategory(bool units)
    {
        _showUnits = units;
        (units ? _unitsTab : _buildingsTab).ButtonPressed = true;
        _poseHeader.Visible = units;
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
        if (_list.GetChildCount() > _index && _list.GetChild(_index) is Button b)
        {
            b.ButtonPressed = true;
            _scroll.CallDeferred(ScrollContainer.MethodName.EnsureControlVisible, b);
        }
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
        _modelInfo.Text = $"{_index + 1}/{kinds.Count}  ·  {what}  ·  {_wear.ToString().ToLower()}  ·  {file}  {(exported ? "✓ exported" : "not exported (F8 / F9)")}";
    }

    private void OnStageInput(InputEvent e)
    {
        if (!_gallery.Visible) return;
        if (e is InputEventMouseButton mb)
        {
            if (mb.ButtonIndex == MouseButton.Left) _dragging = mb.Pressed;
            else if (mb.Pressed && mb.ButtonIndex == MouseButton.Right) _stage.ResetView();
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
        if (_leaving) return;
        if (_gallery.Visible)
        {
            switch (key.Keycode)
            {
                case Key.Escape or Key.Backspace: ShowTitle(); break;
                case Key.Down or Key.S: Pick(_index + 1); break;
                case Key.Up or Key.W: Pick(_index - 1); break;
                case Key.Tab: SetCategory(!_showUnits); break;
                case Key.Key1: SetGalleryWear(WearStage.Clean, 0); break;
                case Key.Key2: SetGalleryWear(WearStage.Worn, 1); break;
                case Key.Key3: SetGalleryWear(WearStage.Damaged, 2); break;
                case Key.R: _stage.ResetView(); break;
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

    private void SetGalleryWear(WearStage stage, int buttonIndex)
    {
        _wear = stage;
        _wearButtons[buttonIndex].ButtonPressed = true;
        ShowCurrent();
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
