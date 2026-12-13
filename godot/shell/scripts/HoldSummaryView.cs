using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;

namespace SecondCrownShell;

/// <summary>
/// Home's <b>Your hold</b> card: a short digest of the signed-in player's own saved hold, from read-only
/// <c>GET /hold/summary</c> (sent with the login token). The server reads the save the web game last sent with
/// <c>PUT /save</c> and answers <c>{ "hold": null }</c> (no save yet) or
/// <c>{ "hold": { name, tick, prestige, savedAt, resources: { food: "1200", … }, buildings: { total, building,
/// types: [ { type, count } ] } } }</c>. It never runs the sim, so the numbers are the hold as last saved.
///   · not signed in → <see cref="SignedOut"/>
///   · before any confirmed read → <see cref="NotChecked"/>
///   · a dated reply with <c>hold: null</c> → <see cref="NoHold"/>
///   · a dated reply with a readable hold → headline, resources line, buildings line and a saved-at note
///   · a dated reply without a readable <c>hold</c> (or a server answering 404 / a web page) → <see cref="NotAvailable"/>
/// Undated replies, outages, 401, 503 and other 5xx never move it: the last confirmed card stays.
/// </summary>
public sealed class HoldSummaryView
{
    public const string SignedOut = "Sign in to see your hold";
    public const string NotChecked = "Hold not loaded yet. Press Refresh hold to read your saved hold.";
    public const string NoHold = "No saved hold yet. Play the web game once and your hold appears here.";
    public const string NotAvailable = "Hold summary not available from this server yet.";
    /// <summary>Calm hint lines under the hold list (<c>HoldSummaryHint</c>). Wording only; they never send a request.</summary>
    public const string HintLoading = "Gathering your stores and buildings… this takes a moment.";
    public const string HintUnread = "Your stores and buildings are listed here after one Refresh hold.";
    public const string HintEmpty = "The list is empty for now. It fills in once the web game saves your hold.";
    /// <summary>Refresh hold button wording (<c>HoldSummaryRefresh</c>) and its calm progress note. Wording only.</summary>
    public const string RefreshLabel = "Refresh hold";
    public const string RefreshBusyLabel = "Refreshing hold…";
    public const string RefreshTooltip = "Read your saved hold from the server. Read-only: nothing in your hold changes.";
    public const string RefreshStarted = "Asking the server for your saved hold…";
    public const string RefreshSlow = "Still reading your hold… the server can take a few seconds.";

    /// <summary>Build farm button wording (<c>HoldBuildFarm</c>). The button is enabled only when a confirmed hold with a
    /// server <c>savedAt</c> is on the card; a press sends one <c>POST /intent</c> build (ADR-012) through
    /// <see cref="AppShell.BuildFarm"/>. The server's sim decides; the shell writes nothing until a 200 comes back.</summary>
    public const string BuildFarmLabel = "Build farm";
    public const string BuildFarmBusyLabel = "Building farm…";
    public const string BuildFarmTooltip = "Ask the server to raise one farm (6 wood) on the next open plot. The server checks the rules; nothing changes unless it says yes.";
    public const string BuildFarmNeedsHoldTooltip = "Press Refresh hold first: Build farm needs your saved hold from the server.";
    /// <summary>Calm Build farm notes (<c>HoldSummaryNote</c> and the status bar). Wording only.</summary>
    public const string BuildFarmStarted = "Asking the server to raise a farm…";
    public const string BuildFarmStale = "Your hold changed since it was last read, so nothing was built. Refreshing your hold now; then press Build farm again.";
    public const string BuildFarmRefused = "The server did not build a farm there (the plot may be taken, or the hold may be short of wood or free work plots). Nothing changed. Press Build farm again to try the next plot.";
    public const string BuildFarmFailed = "Could not build right now. Nothing changed. Try again shortly.";

    /// <summary>The hold grid the sim builds on (packages/sim build.ts HOLD_W × HOLD_H). Wording for the tile rule only:
    /// the server's sim is still the one that says whether a tile is open.</summary>
    public const int HoldWidth = 16, HoldHeight = 10;

    /// <summary>
    /// The tile Build farm asks for. GET /hold/summary does not list free tiles, so the shell walks the 16 × 10 hold in
    /// reading order (row by row, left to right) and starts at index <c>buildingsTotal + skip</c>: a new web-game hold has
    /// its two starter buildings at (0,0) and (1,0), so its first ask is (2,0). <paramref name="skip"/> counts the sim's
    /// 400 refusals since the last successful build, so each press after a refusal tries the next plot; it wraps at 160.
    /// </summary>
    public static (int X, int Y) FarmTile(long buildingsTotal, int skip)
    {
        long cells = HoldWidth * HoldHeight;
        long i = ((Math.Max(0, buildingsTotal) + Math.Max(0, skip)) % cells + cells) % cells;
        return ((int)(i % HoldWidth), (int)(i / HoldWidth));
    }

    /// <summary>True when Build farm may send: a confirmed hold with the server's savedAt (the intent's baseSavedAt).</summary>
    public bool CanBuildFarm => HasHold && SavedAtMs > 0;

    /// <summary>Section captions and calm read-only lines of the polished card (<c>HoldSummaryStoresTitle</c>,
    /// <c>HoldSummaryBuildingsTitle</c>, <c>HoldSummaryBuildingsEmpty</c>, <c>HoldSummaryArmy</c>). Wording only.</summary>
    public const string StoresTitle = "Stores";
    public const string BuildingsTitle = "Buildings";
    public const string BuildingsEmpty = "No buildings yet. Raise your first farm in the web game, then press Refresh hold.";
    public const string ArmyLine = "Army: not loaded yet. The desktop client reads stores and buildings only for now.";
    /// <summary>The calm, read-only research line (<c>HoldSummaryResearch</c>). <c>GET /hold/summary</c> carries no
    /// research, so this is a fixed placeholder: no action, no request. The Research panel has its own read.</summary>
    public const string ResearchLine = "Research: not part of the hold summary yet. The Research panel shows your research.";
    public const string ResearchTooltip = "Read-only placeholder. Research is not part of the hold summary yet. Nothing here sends a request.";
    /// <summary>The calm, read-only culture line (<c>HoldSummaryCulture</c>). <c>GET /hold/summary</c> carries no
    /// culture, so this is a fixed placeholder: no action, no request.</summary>
    public const string CultureLine = "Culture: not part of the hold summary yet. Your hold's customs and traditions will be listed here later.";
    public const string CultureTooltip = "Read-only placeholder. Culture is not part of the hold summary yet. Nothing here sends a request.";
    /// <summary>The calm, read-only walls line (<c>HoldSummaryWalls</c>). <c>GET /hold/summary</c> carries no walls or
    /// defences, so this is a fixed placeholder: no action, no request.</summary>
    public const string WallsLine = "Walls: not part of the hold summary yet. Your hold's walls and towers will be listed here later.";
    public const string WallsTooltip = "Read-only placeholder. Walls are not part of the hold summary yet. Nothing here sends a request.";
    /// <summary>The calm, read-only vision line (<c>HoldSummaryVision</c>). <c>GET /hold/summary</c> carries no sight
    /// or scouting range, so this is a fixed placeholder: no action, no request.</summary>
    public const string VisionLine = "Vision: not part of the hold summary yet. What your hold can see around it will be listed here later.";
    public const string VisionTooltip = "Read-only placeholder. Vision is not part of the hold summary yet. Nothing here sends a request.";

    /// <summary>The calm, read-only recent-activity line (<c>HoldSummaryRecent</c>). Today's <c>GET /hold/summary</c>
    /// carries no recent events, so the card shows <see cref="RecentPending"/>. If a later summary adds an optional
    /// <c>hold.recent</c> list (newest first; each a string or <c>{ text }</c>), the first entry is shown and an empty
    /// list reads <see cref="RecentNone"/>. Wording only; the line has no action.</summary>
    public const string RecentPending = "Recent activity: not part of the hold summary yet.";
    public const string RecentNone = "Recent activity: No recent activity";
    public const string RecentPrefix = "Recent activity: ";
    public const string RecentTooltip = "Read-only. The newest entry in your hold's ledger, as last saved. Nothing here sends a request.";
    /// <summary>Longest recent entry shown before it is cut with an ellipsis.</summary>
    public const int RecentMaxChars = 120;

    /// <summary>The progress note while Refresh hold runs: a start line, then a calmer one after three seconds.</summary>
    public static string RefreshProgress(double elapsedSeconds) => elapsedSeconds >= 3.0 ? RefreshSlow : RefreshStarted;

    public sealed record Store(string Id, string Name, string Amount);
    public sealed record BuildingType(string Type, string Name, long Count);

    /// <summary>Server time (HTTP Date) of the last confirmed read (0 = never).</summary>
    public long ConfirmedAtMs { get; private set; }
    public bool HasView => ConfirmedAtMs > 0;
    /// <summary>True when the last confirmed reply carried a readable <c>hold</c> key (a hold or null).</summary>
    public bool Known { get; private set; }
    /// <summary>True when the last confirmed reply carried a saved hold.</summary>
    public bool HasHold { get; private set; }
    public string Name { get; private set; }
    public long Prestige { get; private set; }
    public long Tick { get; private set; }
    /// <summary>When the server accepted the save (Unix ms, 0 = not sent).</summary>
    public long SavedAtMs { get; private set; }
    public IReadOnlyList<Store> Stores { get; private set; } = Array.Empty<Store>();
    public long BuildingsTotal { get; private set; }
    public long BuildingsUnderway { get; private set; }
    public IReadOnlyList<BuildingType> Types { get; private set; } = Array.Empty<BuildingType>();
    /// <summary>True when the last confirmed hold carried a readable <c>recent</c> list (it may be empty).</summary>
    public bool RecentKnown { get; private set; }
    /// <summary>The newest recent entry's text (null when there is none or the summary has no recent list).</summary>
    public string RecentText { get; private set; }

    /// <summary>Replaces the view only for a dated server reply: a summary (Ok) or a server without the route
    /// (Refused, HTTP 404 or 200 page). Anything else keeps the last confirmed card.</summary>
    public bool Apply(ApiResult result)
    {
        if (result == null || result.ServerDateMs <= 0) return false;
        bool missingRoute = result.Outcome == ApiOutcome.Refused && result.Http is 404 or 200;
        if (!result.IsOk && !missingRoute) return false;
        ConfirmedAtMs = result.ServerDateMs;
        Known = HasHold = RecentKnown = false;
        Name = RecentText = null;
        Prestige = Tick = SavedAtMs = BuildingsTotal = BuildingsUnderway = 0;
        Stores = Array.Empty<Store>();
        Types = Array.Empty<BuildingType>();
        if (result.IsOk) Read(result.Body);
        return true;
    }

    private void Read(JsonObject body)
    {
        if (body == null || !body.ContainsKey("hold")) return;
        var node = body["hold"];
        if (node == null) { Known = true; return; }
        if (node is not JsonObject hold || hold["resources"] is not JsonObject res || hold["buildings"] is not JsonObject b) return;
        long total = ShellApi.Long(b, "total", -1), underway = ShellApi.Long(b, "building", -1);
        if (total < 0 || underway < 0 || underway > total) return;

        var stores = new List<Store>();
        foreach (var kv in res)
        {
            if (kv.Value is not JsonValue v || !v.TryGetValue<string>(out var raw) || !TryAmount(raw, out var shown)) return;
            stores.Add(new Store(kv.Key, Label(kv.Key), shown));
        }
        var types = new List<BuildingType>();
        if (b["types"] is JsonArray list)
            foreach (var item in list)
            {
                if (item is not JsonObject t || ShellApi.Str(t, "type") is not { Length: > 0 } type) return;
                long count = ShellApi.Long(t, "count", -1);
                if (count < 1) return;
                types.Add(new BuildingType(type, Label(type), count));
            }

        Known = HasHold = true;
        string name = ShellApi.Str(hold, "name");
        Name = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        Prestige = Math.Max(0, ShellApi.Long(hold, "prestige"));
        Tick = Math.Max(0, ShellApi.Long(hold, "tick"));
        SavedAtMs = Math.Max(0, ShellApi.Long(hold, "savedAt"));
        Stores = stores;
        BuildingsTotal = total;
        BuildingsUnderway = underway;
        Types = types;
        ReadRecent(hold["recent"]);
    }

    /// <summary>Reads the optional <c>hold.recent</c> list. Anything odd leaves it unknown (the pending line); it never
    /// makes the rest of the hold unreadable.</summary>
    private void ReadRecent(JsonNode node)
    {
        try
        {
            if (node is not JsonArray list) return;
            if (list.Count == 0) { RecentKnown = true; return; }
            string text = list[0] switch
            {
                JsonValue v when v.TryGetValue<string>(out var str) => str,
                JsonObject o => ShellApi.Str(o, "text"),
                _ => null,
            };
            if (string.IsNullOrWhiteSpace(text)) return;
            text = string.Join(" ", text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
            RecentKnown = true;
            RecentText = text.Length > RecentMaxChars ? text[..(RecentMaxChars - 1)].TrimEnd() + "…" : text;
        }
        catch
        {
            RecentKnown = false;
            RecentText = null;
        }
    }

    /// <summary>"lumber_camp" → "Lumber camp".</summary>
    public static string Label(string id)
    {
        string s = (id ?? "").Replace('_', ' ').Trim();
        return s.Length == 0 ? "?" : char.ToUpperInvariant(s[0]) + s[1..];
    }

    /// <summary>A save amount ("1200.5", "3e21") as shown: whole numbers with separators, very large ones as 1.2e21.</summary>
    public static bool TryAmount(string raw, out string shown)
    {
        shown = "";
        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) || double.IsNaN(n) || double.IsInfinity(n))
            return false;
        shown = Math.Abs(n) < 1e15 ? Math.Floor(n).ToString("N0", CultureInfo.InvariantCulture)
            : n.ToString("0.##e0", CultureInfo.InvariantCulture);
        return true;
    }

    /// <summary>The card's first line: the hold's name (or "Your hold") and prestige, or the state line.</summary>
    public string Headline(bool signedIn) =>
        !signedIn ? SignedOut
        : !HasView ? NotChecked
        : !Known ? NotAvailable
        : !HasHold ? NoHold
        : $"{Name ?? "Your hold"} · Prestige {Prestige}";

    /// <summary>The calm hint under the hold list: a loading line while a read is in flight, else a short
    /// unread or empty-list line ("" when signed out, when the server lacks the route, or when the list is shown).</summary>
    public string ListHint(bool signedIn, bool refreshing) =>
        !signedIn ? ""
        : refreshing ? HintLoading
        : !HasView ? HintUnread
        : !Known ? ""
        : !HasHold ? HintEmpty
        : "";

    /// <summary>"Food 1,200 · Wood 75 · Stone 40 · Gold 300" ("" when there is no hold to show).</summary>
    public string ResourcesLine =>
        !HasHold ? "" : Stores.Count == 0 ? "No resources in the save yet." : string.Join(" · ", Stores.Select(s => $"{s.Name} {s.Amount}"));

    /// <summary>"4 buildings (1 under construction) · 2 Farm, 1 Cottage, 1 Keep" ("" when there is no hold to show).</summary>
    public string BuildingsLine
    {
        get
        {
            if (!HasHold) return "";
            if (BuildingsTotal == 0) return BuildingsEmpty;
            string head = $"{BuildingsTotal} {(BuildingsTotal == 1 ? "building" : "buildings")}" +
                (BuildingsUnderway > 0 ? $" ({BuildingsUnderway} under construction)" : "");
            return Types.Count == 0 ? head : head + " · " + string.Join(", ", Types.Select(t => $"{t.Count} {t.Name}"));
        }
    }

    /// <summary>The Buildings caption with its count: "Buildings · 3 (1 under construction)", plain "Buildings" with
    /// none, "" when there is no hold to show.</summary>
    public string BuildingsHeading =>
        !HasHold ? ""
        : BuildingsTotal == 0 ? BuildingsTitle
        : $"{BuildingsTitle} · {BuildingsTotal}" + (BuildingsUnderway > 0 ? $" ({BuildingsUnderway} under construction)" : "");

    /// <summary>The stores as name / amount pairs for the scan grid (empty when there is no hold to show).</summary>
    public IReadOnlyList<(string Name, string Value)> StoreCells =>
        !HasHold ? Array.Empty<(string, string)>() : Stores.Select(s => (s.Name, s.Amount)).ToArray();

    /// <summary>The building types as count / name pairs for the scan grid, largest count first, then by name.</summary>
    public IReadOnlyList<(string Count, string Name)> BuildingCells =>
        !HasHold ? Array.Empty<(string, string)>()
        : Types.OrderByDescending(t => t.Count).ThenBy(t => t.Name, StringComparer.Ordinal)
            .Select(t => ($"{t.Count}×", t.Name)).ToArray();

    /// <summary>The recent-activity line ("" when there is no hold to show).</summary>
    public string RecentLine =>
        !HasHold ? ""
        : !RecentKnown ? RecentPending
        : RecentText == null ? RecentNone
        : RecentPrefix + RecentText;

    /// <summary>A save time with its date, since a hold may have been saved days ago: "2026-12-04 18:20".</summary>
    public static string SavedStamp(long unixMs) =>
        unixMs <= 0 ? "—" : DateTimeOffset.FromUnixTimeMilliseconds(unixMs).ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    /// <summary>When the hold was saved and confirmed ("" when there is no hold to show).</summary>
    public string SavedLine =>
        !HasHold ? ""
        : (SavedAtMs > 0 ? $"Saved by the web game {SavedStamp(SavedAtMs)}." : "Saved by the web game.") +
          " Shown as last saved; the web game runs the hold.";
}
