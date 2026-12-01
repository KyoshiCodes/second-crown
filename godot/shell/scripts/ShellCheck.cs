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
///   Home refresh · Research list · start field_drills · early claim refused · log out.
/// On localhost only, it first reports test stores (POST /api/guild/stores) so a start can be paid.
/// Screenshots go to godot/shell/exports/shell_*.png. Prints "SHELL CHECK ok n/n" and quits (exit 1 on any failure).
/// </summary>
public partial class ShellCheck : Node
{
    private readonly ShellApp _app;
    private readonly string _url;
    private int _ok, _total;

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
        image.SavePng($"{dir}/shell_{name}.png");
        GD.Print($"     saved exports/shell_{name}.png");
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
        _app.Session.BaseUrl = _url;
        _app.Api.SetBase(_url);
        _app.ApplyMode(ShellMode.Day);

        // ---- login, both styles
        var login = _app.ShowLogin();
        await Shot("login_day");
        _app.ApplyMode(ShellMode.Night);
        await Shot("login_night");

        var r = await login.SubmitToken("not-a-real-token");
        Expect(r?.Outcome == ApiOutcome.SignIn && login.LastOutcome == ApiOutcome.SignIn, "wrong token shows 'Wrong token'");
        await Shot("login_wrong_token_night");

        _app.Api.SetBase("http://127.0.0.1:9");
        var dead = await _app.Api.Me("anything");
        Expect(dead.Outcome == ApiOutcome.Unavailable, $"dead address is 'Server unavailable' ({dead.Message})");
        login.ShowError(dead.Outcome, dead.Message);
        _app.ApplyMode(ShellMode.Day);
        await Shot("login_unavailable_day");
        _app.Api.SetBase(_url);

        // ---- guest sign-in
        r = await login.SubmitGuest("Shell Check");
        Expect(r?.IsOk == true, $"guest sign-in ({r?.Message})");
        if (_app.Screen is not AppShell shell) { Expect(false, "menu opens after sign-in"); return; }
        Expect(_app.Api.Token.Length > 0 && _app.Session.AccountId.Length > 0, "token kept as identity");
        await Frames();

        var host = new Uri(_url).Host;
        bool local = host is "localhost" or "127.0.0.1";
        if (local)
        {
            var seed = await _app.Api.Call("/api/guild/stores", new JsonObject
            {
                ["stores"] = new JsonObject { ["Food"] = 400, ["Wood"] = 300, ["Stone"] = 300, ["Gold"] = 300 },
            });
            // With no guild the reply is "Refused · No guild yet", but the store copy is still saved and returned.
            Expect(seed.Body?["stores"] is JsonObject, $"test stores reported to the local server ({seed.Outcome}: {seed.Message})");
        }

        // ---- Home
        r = await shell.Refresh();
        Expect(r?.IsOk == true && shell.View.HasView, "Home refresh confirms a view");
        if (local) Expect(shell.View.Stores != null && shell.View.Have("Food") == 400, "Home shows the server's stores");
        await Shot("home_day");
        _app.ApplyMode(ShellMode.Night);
        await Shot("home_night");

        // ---- Research
        shell.Open("research");
        await Frames();
        Expect(ResearchTree.Techs.Count == 6, "research.json lists six techs");
        await Shot("research_night");
        r = await shell.StartResearch("field_drills");
        if (local)
        {
            Expect(r?.IsOk == true && shell.View.ActiveId == "field_drills", $"start Field Drills ({r?.Message})");
            Expect(shell.View.Have("Food") == 340 && shell.View.Have("Wood") == 260, "cost paid from server stores");
            var early = await shell.ClaimResearch("field_drills");
            Expect(early?.Outcome == ApiOutcome.Refused, $"early claim refused ({early?.Message})");
        }
        else Expect(r != null && r.Outcome != ApiOutcome.SignIn, $"start answered ({r?.Outcome}: {r?.Message})");
        ((ResearchPanel)shell.Panel("research")).Select("field_drills");
        await Shot("research_active_night");
        _app.ApplyMode(ShellMode.Day);
        ((ResearchPanel)shell.Panel("research")).Select("royal_library");
        await Shot("research_day");

        shell.Open("settings");
        await Shot("settings_day");
        shell.Open("skills");
        _app.ApplyMode(ShellMode.Night);
        await Shot("skills_night");

        // ---- log out
        _app.SignOut();
        await Frames();
        Expect(_app.Screen is LoginScreen && !_app.Session.HasToken, "log out returns to sign-in and forgets the token");
    }
}
