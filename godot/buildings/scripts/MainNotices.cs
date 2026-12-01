using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Raid-defender notices (partial <see cref="Main"/>): "Cole raided your hold. Your defenders fell. Taken: 32 Food.
/// Farm was left worn."
///
///   Server   a fetch reply (guild, stores or raids) may carry "notifications" for you (server/notices.mjs). The HTTP
///            transport copies them into its queue as the reply arrives; <see cref="UpdateNotices"/> drains it here on
///            the main thread. The server sends each notice once and marks it read; an id already shown this session
///            is dropped (a failed "read" write on the server can send one twice).
///   Stub     the local stub has no other players, so when one of your raids on a snapshot resolves the shell builds
///            the notice that hold's owner would get (<see cref="DefenderNotice.FromRaid"/>, the same text) and shows
///            it marked "Local preview". It is addressed the server's way: to the hold's account id from the visit
///            card, or (older cards) to the holder's name; the tooltip says which. A notice addressed to you
///            (<see cref="NoticeIsMine"/>) is shown as yours rather than as a preview.
///   Screen   one card at a time under the toast in the top-left corner (GameHud.ShowNotice): clear of the 6×6 board
///            and the dock, on the shared card that is walnut by day and slate by night. Click it, or wait
///            <see cref="GameHud.NoticeSeconds"/> s, for the next one.
/// </summary>
public partial class Main
{
    /// <summary>Which transport fed each HTTP service (only the selected service's notices are shown).</summary>
    private readonly ConditionalWeakTable<RemoteGuildService, HttpGuildTransport> _noticeSources = new();
    private readonly Queue<DefenderNotice> _noticeQueue = new();
    private readonly List<DefenderNotice> _localNoticesAwaitingSave = new();
    private readonly HashSet<(string Endpoint, string Actor, string Id)> _noticesSeen = new();
    private (string Endpoint, string Actor) _noticeContext;
    private readonly List<DefenderNotice> _noticesShown = new(); // shown this session, oldest first (checks read it)
    private bool _noticeHooked;
    private DefenderNotice _noticeCurrent;

    /// <summary>Notices shown so far this session (checked by -- --raid).</summary>
    private IReadOnlyList<DefenderNotice> NoticesShown => _noticesShown;

    private void NoteNoticeSource(RemoteGuildService remote, HttpGuildTransport transport) => _noticeSources.AddOrUpdate(remote, transport);

    /// <summary>Your account ids: the one in use (server account or profile id) and the profile id (local fallback).</summary>
    private IEnumerable<string> MyAccountIds => new[] { MyGuildId, _player?.Id }.Where(id => !string.IsNullOrEmpty(id)).Distinct();

    /// <summary>The server's matching rule (account id; display name only for cards without one) applied to you.</summary>
    private bool NoticeIsMine(DefenderNotice n) =>
        n != null && n.For(MyAccountIds, new[] { _player?.Name, ActiveSession?.Name }.Where(x => !string.IsNullOrEmpty(x)));

    private void RefreshNoticeContext()
    {
        _localNoticesAwaitingSave.Clear();
        var context = ((_guildService as RemoteGuildService)?.Endpoint ?? "", MyGuildId);
        if (context == _noticeContext) return;
        _noticeContext = context;
        _noticeQueue.Clear();
        _noticeCurrent = null;
        _hud.NoticePanel.TooltipText = "";
        _hud.DismissNotice();
    }

    /// <summary>Queues a notice unless its id was already queued or shown this session. True when queued.</summary>
    private bool QueueNotice(DefenderNotice notice)
    {
        if (notice == null || !_noticesSeen.Add((_noticeContext.Endpoint, _noticeContext.Actor, notice.Id))) return false;
        _noticeQueue.Enqueue(notice);
        if (!_hud.NoticePanel.Visible) ShowNextNotice();
        else if (_noticeCurrent != null) RenderNotice(_noticeCurrent, restart: false); // the "· N more" count
        return true;
    }

    /// <summary>The local stub's stand-in for the server: one notice per resolved snapshot raid in a confirmed reply.</summary>
    private void QueueLocalNotices(IGuildService service, RaidReply reply)
    {
        if (service.Remote || reply is not { Ok: true }) return;
        foreach (string id in reply.Resolved)
            if (reply.Raid(id) is { } raid && DefenderNotice.FromRaid(raid) is { } notice)
                _localNoticesAwaitingSave.Add(notice);
        if (!reply.Persisted) return;
        foreach (var notice in _localNoticesAwaitingSave) QueueNotice(notice);
        _localNoticesAwaitingSave.Clear();
    }

    /// <summary>Every frame from _Process: takes notices the selected HTTP service received.</summary>
    private void UpdateNotices()
    {
        if (!_noticeHooked)
        {
            _hud.NoticeDismissed += ShowNextNotice;
            _noticeHooked = true;
        }
        if (_guildService is RemoteGuildService remote && _noticeSources.TryGetValue(remote, out var transport))
            while (transport.Notices.TryDequeue(out var notice)) QueueNotice(notice);
    }

    private void ShowNextNotice()
    {
        if (_noticeQueue.Count == 0)
        {
            _noticeCurrent = null;
            return;
        }
        _noticeCurrent = _noticeQueue.Dequeue();
        _noticesShown.Add(_noticeCurrent);
        RenderNotice(_noticeCurrent, restart: true);
    }

    private void RenderNotice(DefenderNotice n, bool restart)
    {
        var color = n.Victory ? GameHud.RefuseColor : GameHud.GainColor;
        string when = n.AtUnixMs > 0 ? ClockTime(n.AtUnixMs, "HH:mm") : "";
        string more = _noticeQueue.Count > 0 ? $"{_noticeQueue.Count} more" : "";
        bool preview = n.Local && !NoticeIsMine(n);
        string footer = string.Join(" · ", new[] { preview ? "Local preview" : "", when, more }.Where(s => s.Length > 0));
        var body = new List<string> { $"{OneLine(n.Raider)} · {OneLine(n.Target)}" };
        if (n.LootTaken)
        {
            var lootLines = n.Loot.Select(kv => $"{kv.Value:N0} {kv.Key}").Chunk(2)
                .Select(pair => string.Join(", ", pair));
            body.Add($"Loot taken · {string.Join("\n", lootLines)}");
        }
        else body.Add("No loot taken");
        if (!string.IsNullOrEmpty(n.DamagedLabel)) body.Add($"{OneLine(n.DamagedLabel)} · {OneLine(n.DamagedState)}");
        string addressed = n.DefenderId.Length > 0 ? $"account {ShortId(n.DefenderId)}" : "older card · matched by name";
        string detail = preview ? $"Preview for {n.Holder} ({addressed})\n{n.Text}" : n.Text;
        _hud.ShowNotice(n.Victory ? "Your hold was raided" : "Raid repelled", color, string.Join("\n", body), footer,
            $"{detail}\nClick to dismiss", restart);
    }

    private static string ShortId(string id) => id.Length <= 12 ? id : $"{id[..8]}…";

    private static string OneLine(string text) => text?.Replace('\r', ' ').Replace('\n', ' ') ?? "";
}
