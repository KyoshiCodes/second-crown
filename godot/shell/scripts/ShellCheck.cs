using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Windowed self-check: <c>--path godot/shell --resolution 1280x720 -- --shell-check[=URL]</c> (default
/// http://localhost:8787, a local <c>node server/index.mjs</c>). Uses its own session file, so a real sign-in on this
/// PC is untouched. Walks the real screens against the real server:
///   login (day + night) · wrong token → "Wrong token" · dead address → "Server unavailable" · guest sign-in ·
///   saved-token sign-in · Home refresh · Research start · early claim refused · confirmed claim · log out.
/// It also checks contrast on every living background in both styles and measures decorative redraws.
/// It reports test stores (POST /api/guild/stores) to the loopback server so a start can be paid.
/// Screenshots go to godot/shell/exports/shell_*.png. Prints "SHELL CHECK ok n/n" and quits (exit 1 on any failure).
/// </summary>
public partial class ShellCheck : Node
{
    private readonly ShellApp _app;
    private readonly string _url;
    private int _ok, _total;
    private Image _lastShot;

    public ShellCheck() { }

    public ShellCheck(ShellApp app, string url)
    {
        _app = app;
        _url = url;
    }

    public override void _Ready() => _ = Run();

    private void Expect(bool pass, string what)
    {
        _total++;
        if (pass) _ok++;
        GD.Print($"{(pass ? "ok  " : "FAIL")} {what}");
    }

    private async Task Frames(int n = 3)
    {
        for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private async Task Shot(string name)
    {
        var fade = _app.Backdrop.GetNode<ColorRect>("Fade");
        while (fade.Color.A > 0.001f) await Frames(1);
        await Frames(4);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        string dir = ProjectSettings.GlobalizePath("res://exports");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var image = GetViewport().GetTexture().GetImage();
        _lastShot = image;
        var result = image.SavePng($"{dir}/shell_{name}.png");
        Expect(result == Error.Ok, $"capture exports/shell_{name}.png");
    }

    private async Task Run()
    {
        try { await Steps(); }
        catch (Exception e) { Expect(false, "check threw: " + e); }
        GD.Print($"SHELL CHECK {(_ok == _total ? "ok" : "FAILED")} {_ok}/{_total}");
        GetTree().Quit(_ok == _total ? 0 : 1);
    }

    private async Task Steps()
    {
        if (!Uri.TryCreate(_url, UriKind.Absolute, out var address) || !address.IsLoopback || !ShellApi.IsValidBase(_url))
            throw new InvalidOperationException("The shell check needs a loopback Second Crown server.");

        _app.Session.BaseUrl = _url;
        _app.Api.SetBase(_url);
        _app.ApplyMode(ShellMode.Day);

        // ---- login, both styles
        var login = _app.ShowLogin();
        Expect(_app.Backdrop.Scene == BackdropScene.Login && _app.Backdrop.Mode == ShellMode.Day, "login shows the dusk login scene");
        await Shot("login_day");
        ExpectReadable(login, "LoginCard", "sign-in (Day)");
        ExpectReadableButtons(login, "Day");
        _app.ApplyMode(ShellMode.Night);
        await Shot("login_night");
        ExpectReadable(login, "LoginCard", "sign-in (Snowy night)");
        ExpectReadableButtons(login, "Snowy night");

        var r = await login.SubmitToken("not-a-real-token");
        Expect(r?.Outcome == ApiOutcome.SignIn && login.LastOutcome == ApiOutcome.SignIn, "wrong token shows 'Wrong token'");
        await Shot("login_wrong_token_night");

        var serverField = login.FindChild("LoginServer", recursive: true, owned: false) as LineEdit;
        serverField.Text = "http://127.0.0.1:9";
        var dead = await login.SubmitToken("not-a-real-token");
        Expect(dead?.Outcome == ApiOutcome.Unavailable && login.LastOutcome == ApiOutcome.Unavailable,
            $"dead address is 'Server unavailable' ({dead?.Message})");
        _app.ApplyMode(ShellMode.Day);
        await Shot("login_unavailable_day");
        serverField.Text = _url;

        // ---- guest sign-in
        r = await login.SubmitGuest("Shell Check");
        Expect(r?.IsOk == true, $"guest sign-in ({r?.Message})");
        if (_app.Screen is not AppShell shell) { Expect(false, "menu opens after sign-in"); return; }
        Expect(_app.Api.Token.Length > 0 && _app.Session.AccountId.Length > 0, "token kept as identity");
        await Frames();

        string id = _app.Session.AccountId;
        string token = _app.Api.Token;
        var seed = await _app.Api.Call("/api/guild/stores", new JsonObject
        {
            ["stores"] = new JsonObject { ["Food"] = 400, ["Wood"] = 300, ["Stone"] = 300, ["Gold"] = 300 },
        });
        // Without a guild, the rules reply can be Refused even though the store copy was saved.
        Expect(seed.Body?["stores"] is JsonObject, $"test stores reported to the local server ({seed.Outcome}: {seed.Message})");
        await _app.Resume();
        if (_app.Screen is not AppShell resumed) { Expect(false, "saved token opens the menu"); return; }
        shell = resumed;
        Expect(_app.Session.AccountId == id && _app.Api.Token == token, "saved token resolves to the same confirmed account");
        await WaitForIdle(shell);

        // ---- Home
        r = await shell.Refresh();
        Expect(r?.IsOk == true && shell.View.HasView, "Home refresh confirms a view");
        Expect(shell.View.Stores != null && shell.View.Have("Food") == 400 &&
            shell.FindChild("HomeFood", recursive: true, owned: false) is Label { Text: "400" }, "Home shows the server's stores");
        Expect(_app.Backdrop.Scene == BackdropScene.Hold, "Home shows the hold courtyard");
        await Shot("home_day");
        ExpectReadable(shell, "Content", "Home (Day)");
        _app.ApplyMode(ShellMode.Night);
        await Shot("home_night");
        ExpectReadable(shell, "Content", "Home (Snowy night)");

        // ---- Research
        Click(shell, "Navresearch");
        await Frames();
        Expect(_app.Backdrop.Scene == BackdropScene.Research, "Research shows the library scene");
        Expect(ResearchTree.Techs.Count == 6, "research.json lists six techs");
        await Shot("research_night");
        Click(shell, "PrimaryAction");
        await WaitForIdle(shell);
        Expect(shell.View.ActiveId == "field_drills" && shell.View.ActiveFinishesMs - shell.View.ActiveStartedMs == ResearchTree.Find("field_drills").DurationMs,
            "Start confirms Field Drills and its server deadline");
        Expect(shell.View.Have("Food") == 340 && shell.View.Have("Wood") == 260, "confirmed start deducts 60 Food and 40 Wood");
        if (shell.View.ActiveId != "field_drills") return;

        long confirmed = shell.View.ConfirmedAtMs;
        var early = await shell.ClaimResearch("field_drills");
        Expect(early?.Outcome == ApiOutcome.Refused && shell.View.ConfirmedAtMs == confirmed &&
            shell.View.ActiveId == "field_drills" && !shell.View.Completed.Contains("field_drills") && shell.View.Have("Food") == 340,
            $"early claim refused and view retained ({early?.Message})");
        CheckUnconfirmedReplies(shell.View, early);
        ((ResearchPanel)shell.Panel("research")).Select("field_drills");
        await Shot("research_active_night");
        _app.ApplyMode(ShellMode.Day);
        ((ResearchPanel)shell.Panel("research")).Select("royal_library");
        await Shot("research_day");

        _app.Api.SetBase("http://127.0.0.1:9");
        var unavailable = await shell.Refresh();
        Expect(unavailable?.Outcome == ApiOutcome.Unavailable && confirmed == shell.View.ConfirmedAtMs &&
            shell.View.Have("Food") == 340, "unavailable server keeps the last confirmed balances");
        await Shot("research_unavailable_day");
        _app.Api.SetBase(_url);
        ((ResearchPanel)shell.Panel("research")).Select("field_drills");
        await ToSignal(GetTree().CreateTimer((shell.View.RemainingMs + 1100) / 1000.0), SceneTreeTimer.SignalName.Timeout);
        Expect(!shell.View.Completed.Contains("field_drills"), "elapsed timer alone does not unlock research");
        Click(shell, "PrimaryAction");
        await WaitForIdle(shell);
        Expect(shell.View.Completed.Contains("field_drills") && shell.View.ActiveId == null && shell.View.Have("Food") == 340,
            "Claim confirms the unlock without another charge");
        await Shot("research_claimed_day");

        await Backgrounds(shell);

        _app.Api.Token = "not-a-real-token";
        var rejected = await shell.Refresh();
        Expect(rejected?.Outcome == ApiOutcome.SignIn && !_app.Session.HasToken &&
            _app.Screen is LoginScreen { LastOutcome: ApiOutcome.SignIn }, "a research 401 returns to sign-in and clears the session");
        if (_app.Screen is not LoginScreen signedOut) return;
        r = await signedOut.SubmitToken(token);
        Expect(r?.IsOk == true && _app.Screen is AppShell && _app.Session.AccountId == id, "pasted token signs back in to the same account");

        _app.SignOut();
        await Frames();
        Expect(_app.Screen is LoginScreen && !_app.Session.HasToken, "log out returns to sign-in and forgets the token");
    }

    /// <summary>Every section's living background, both styles. Purely visual: the confirmed view must not move.</summary>
    private async Task Backgrounds(AppShell shell)
    {
        long confirmed = shell.View.ConfirmedAtMs;
        long food = shell.View.Have("Food");
        foreach (var mode in new[] { ShellMode.Day, ShellMode.Night })
        {
            _app.ApplyMode(mode);
            string style = mode == ShellMode.Day ? "day" : "night";
            foreach (var (id, scene) in new[] { ("guild", BackdropScene.Guild), ("combat", BackdropScene.Combat), ("skills", BackdropScene.Skills), ("settings", BackdropScene.Settings) })
            {
                Click(shell, "Nav" + id);
                await Frames();
                Expect(_app.Backdrop.Scene == scene, $"{id} shows its own background ({style})");
                await Shot($"{id}_{style}");
                ExpectReadable(shell, "Content", $"{id} ({style})");
                if (scene == BackdropScene.Settings)
                {
                    Expect(StyleSelected(shell, mode), $"Settings highlights only the {style} style");
                    var other = mode == ShellMode.Day ? ShellMode.Night : ShellMode.Day;
                    _app.ApplyMode(other);
                    Expect(StyleSelected(shell, other), "Settings reflects a style change while open");
                    _app.ApplyMode(mode);
                }
            }
            Click(shell, "Navcombat");
            Click(shell, "ZoneMountain");
            await Frames();
            Expect(_app.Backdrop.Scene == BackdropScene.Combat && _app.Backdrop.Zone == BackdropZone.Mountain &&
                shell.FindChild("ZoneMountain", recursive: true, owned: false) is Button { ButtonPressed: true },
                $"combat zone preview selects and shows the mountain pass ({style})");
            await Shot($"combat_mountain_{style}");
            ExpectReadable(shell, "Content", $"combat mountain ({style})");
            await ExpectMotionCadence($"Combat mountain ({style})", outdoorSnow: mode == ShellMode.Night);
            Click(shell, "ZoneForest");
            Click(shell, "Navresearch");
            await Shot($"research_scene_{style}");
            ExpectReadable(shell, "Content", $"Research ({style})");
            ExpectReadable(shell, "Detail", $"Research details ({style})");
            if (mode == ShellMode.Night)
                await ExpectMotionCadence("Research (Snowy night)", outdoorSnow: false);
        }
        Expect(shell.View.ConfirmedAtMs == confirmed && shell.View.Have("Food") == food && !shell.Busy,
            "switching backgrounds sends nothing and keeps the confirmed view");
        Click(shell, "Navhome");
    }

    private static bool StyleSelected(AppShell shell, ShellMode mode) =>
        shell.FindChild("StyleDay", recursive: true, owned: false) is Button day &&
        shell.FindChild("StyleNight", recursive: true, owned: false) is Button night &&
        day.ButtonPressed == (mode == ShellMode.Day) && night.ButtonPressed == (mode == ShellMode.Night);

    /// <summary>Sample the rendered panel's inner margins, where the backdrop is visible through the fill.</summary>
    private void ExpectReadable(Control screen, string panelName, string what)
    {
        if (_lastShot == null || screen.FindChild(panelName, recursive: true, owned: false) is not Control panel)
        {
            Expect(false, $"{what}: no rendered panel to measure");
            return;
        }
        var view = GetViewport().GetVisibleRect().Size;
        var scale = new Vector2(_lastShot.GetWidth() / view.X, _lastShot.GetHeight() / view.Y);
        var r = panel.GetGlobalRect().Grow(-9f);
        float worstBg = 0f;
        void Sample(float x, float y)
        {
            int px = (int)(x * scale.X), py = (int)(y * scale.Y);
            if (px >= 0 && py >= 0 && px < _lastShot.GetWidth() && py < _lastShot.GetHeight())
                worstBg = Mathf.Max(worstBg, Luminance(_lastShot.GetPixel(px, py)));
        }
        for (float x = r.Position.X; x <= r.End.X; x += 4)
        {
            Sample(x, r.Position.Y);
            Sample(x, r.End.Y);
        }
        for (float y = r.Position.Y; y <= r.End.Y; y += 4)
        {
            Sample(r.Position.X, y);
            Sample(r.End.X, y);
        }
        var dim = screen.GetThemeColor("font_color", "Dim");
        float ratio = (Luminance(dim) + 0.05f) / (worstBg + 0.05f);
        Expect(worstBg > 0f && ratio >= 7f, $"{what}: sampled panel contrast {ratio:0.0}:1");
    }

    private void ExpectReadableButtons(Control screen, string style)
    {
        float lowest = float.PositiveInfinity;
        foreach (string type in new[] { "Button", "Primary", "Danger", "Sidebar" })
            foreach (var (state, font) in new[] { ("normal", "font_color"), ("hover", "font_hover_color"), ("pressed", "font_pressed_color") })
            {
                var fill = (StyleBoxFlat)screen.GetThemeStylebox(state, type);
                var panel = (StyleBoxFlat)screen.GetThemeStylebox("panel", "SideBar");
                Color background = panel.BgColor.Lerp(fill.BgColor, fill.BgColor.A);
                float text = Luminance(screen.GetThemeColor(font, type));
                lowest = Mathf.Min(lowest, (text + 0.05f) / (Luminance(background) + 0.05f));
            }
        Expect(lowest >= 4.5f, $"{style}: enabled button labels {lowest:0.0}:1 or better");
    }

    private async Task ExpectMotionCadence(string scene, bool outdoorSnow)
    {
        var still = _app.Backdrop.GetNode<Control>("Still");
        var motion = _app.Backdrop.GetNode<Control>("Motion");
        var snow = _app.GetNode<SnowLayer>("Snow");
        int stillDraws = 0, motionDraws = 0, snowDraws = 0;
        void CountStill() => stillDraws++;
        void CountMotion() => motionDraws++;
        void CountSnow() => snowDraws++;
        still.Draw += CountStill;
        motion.Draw += CountMotion;
        snow.Draw += CountSnow;
        ulong from = Time.GetTicksMsec();
        ulong frames = Engine.GetProcessFrames();
        try { await ToSignal(GetTree().CreateTimer(1.0), SceneTreeTimer.SignalName.Timeout); }
        finally
        {
            still.Draw -= CountStill;
            motion.Draw -= CountMotion;
            snow.Draw -= CountSnow;
        }
        double seconds = (Time.GetTicksMsec() - from) / 1000.0;
        double budget = Math.Ceiling(seconds * 30) + 1;
        bool snowState = outdoorSnow ? snow.IsProcessing() && snowDraws > 0 && snowDraws <= budget
            : !snow.IsProcessing() && snowDraws == 0;
        double fps = (Engine.GetProcessFrames() - frames) / seconds;
        Expect(stillDraws == 0 && motionDraws > 0 && motionDraws <= budget && snowState,
            $"{scene}: {stillDraws} still, {motionDraws} motion, {snowDraws} outdoor snow redraws over {seconds:0.00}s ({fps:0} FPS)");
    }

    private static float Luminance(Color c)
    {
        static float Lin(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
        return 0.2126f * Lin(c.R) + 0.7152f * Lin(c.G) + 0.0722f * Lin(c.B);
    }

    private async Task WaitForIdle(AppShell shell)
    {
        while (shell.Busy) await Frames(1);
        await Frames();
    }

    private static void Click(AppShell shell, string name)
    {
        if (shell.FindChild(name, recursive: true, owned: false) is not Button { Disabled: false } button ||
            !button.IsVisibleInTree())
            throw new InvalidOperationException($"{name} is not available.");
        if (button.ToggleMode) button.ButtonPressed = true;
        button.EmitSignal(Button.SignalName.Pressed);
    }

    private void CheckUnconfirmedReplies(ServerView view, ApiResult refused)
    {
        if (refused?.Body == null) return;
        const string claim = "/api/research/claim";
        const string fetch = "/api/research/fetch";
        const string id = "field_drills";
        var body = (JsonObject)refused.Body.DeepClone();
        var ok = new ApiResult(ApiOutcome.Ok, 200, body, "");
        long confirmed = view.ConfirmedAtMs;
        body["status"] = "Ok";
        Expect(!view.Apply(ok, claim, id), "success without a matching claim receipt is ignored");
        body["persisted"] = false;
        Expect(!view.Apply(ok, fetch, null), "success without persistence is ignored");
        body["persisted"] = true;
        body["stores"]!.AsObject().Remove("Food");
        Expect(!view.Apply(ok, fetch, null) && view.ConfirmedAtMs == confirmed && view.Have("Food") == 340 &&
            view.ActiveId == id, "incomplete stores cannot replace any part of the confirmed view");
    }
}
