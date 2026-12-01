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
/// It also walks every living background (login, hold, research, guild, combat forest/mountain, skills, settings) in
/// both styles and measures the dim-text contrast over the content panel on each one (at least 7:1, WCAG AAA).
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
        _app.ApplyMode(ShellMode.Night);
        await Shot("login_night");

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
        ExpectReadable(shell, "Home (day)");
        _app.ApplyMode(ShellMode.Night);
        await Shot("home_night");
        ExpectReadable(shell, "Home (night)");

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
                ExpectReadable(shell, $"{id} ({style})");
            }
            Click(shell, "Navcombat");
            Click(shell, "ZoneMountain");
            await Frames();
            Expect(_app.Backdrop.Scene == BackdropScene.Combat && _app.Backdrop.Zone == BackdropZone.Mountain, $"combat zone preview switches to the mountain pass ({style})");
            await Shot($"combat_mountain_{style}");
            ExpectReadable(shell, $"combat mountain ({style})");
            Click(shell, "ZoneForest");
            Click(shell, "Navresearch");
            await Shot($"research_scene_{style}");
        }
        Expect(shell.View.ConfirmedAtMs == confirmed && shell.View.Have("Food") == food && !shell.Busy,
            "switching backgrounds sends nothing and keeps the confirmed view");
        Click(shell, "Navhome");
    }

    /// <summary>
    /// Dim text must keep WCAG AAA contrast (7:1) over the content panel with the background showing through.
    /// Samples three empty patches along the bottom of the content panel in the last screenshot.
    /// </summary>
    private void ExpectReadable(AppShell shell, string what)
    {
        if (_lastShot == null || shell.FindChild("Content", recursive: true, owned: false) is not Control content) { Expect(false, $"{what}: no screenshot to measure"); return; }
        var view = GetViewport().GetVisibleRect().Size;
        var scale = new Vector2(_lastShot.GetWidth() / view.X, _lastShot.GetHeight() / view.Y);
        var r = content.GetGlobalRect();
        var dim = shell.GetThemeColor("font_color", "Dim");
        float worstBg = 0f;
        foreach (float fx in new[] { 0.06f, 0.5f, 0.9f })
            for (int dy = 0; dy < 20; dy += 2)
                for (int dx = 0; dx < 40; dx += 2)
                {
                    int x = (int)((r.Position.X + r.Size.X * fx - 20 + dx) * scale.X);
                    int y = (int)((r.End.Y - 34 + dy) * scale.Y);
                    if (x < 0 || y < 0 || x >= _lastShot.GetWidth() || y >= _lastShot.GetHeight()) continue;
                    worstBg = Mathf.Max(worstBg, Luminance(_lastShot.GetPixel(x, y)));
                }
        float ratio = (Luminance(dim) + 0.05f) / (worstBg + 0.05f);
        Expect(ratio >= 7f, $"{what}: dim text contrast over the content panel {ratio:0.0}:1");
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
