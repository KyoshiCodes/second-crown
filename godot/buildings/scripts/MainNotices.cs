using System.Collections.Generic;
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
///            it marked "local stub".
///   Screen   one card at a time under the toast in the top-left corner (GameHud.ShowNotice): clear of the 6×6 board
///            and the dock, on the shared card that is walnut by day and slate by night. Click it, or wait
///            <see cref="GameHud.NoticeSeconds"/> s, for the next one.
/// </summary>
public partial class Main
{
    /// <summary>Which transport fed each HTTP service (only the selected service's notices are shown).</summary>
    private readonly ConditionalWeakTable<RemoteGuildService, HttpGuildTransport> _noticeSources = new();
    private readonly Queue<DefenderNotice> _noticeQueue = new();
    private readonly HashSet<string> _noticesSeen = new();
    private readonly List<DefenderNotice> _noticesShown = new(); // shown this session, oldest first (checks read it)
    private bool _noticeHooked;
    private DefenderNotice _noticeCurrent;

    /// <summary>Notices shown so far this session (checked by -- --raid).</summary>
    private IReadOnlyList<DefenderNotice> NoticesShown => _noticesShown;

    private void NoteNoticeSource(RemoteGuildService remote, HttpGuildTransport transport) => _noticeSources.AddOrUpdate(remote, transport);

    /// <summary>Queues a notice unless its id was already queued or shown this session. True when queued.</summary>
    private bool QueueNotice(DefenderNotice notice)
    {
        if (notice == null || !_noticesSeen.Add(notice.Id)) return false;
        _noticeQueue.Enqueue(notice);
        if (!_hud.NoticePanel.Visible) ShowNextNotice();
        else if (_noticeCurrent != null) RenderNotice(_noticeCurrent, restart: false); // the "· N more" count
        return true;
    }

    /// <summary>The local stub's stand-in for the server: one notice per resolved snapshot raid in a confirmed reply.</summary>
    private void QueueLocalNotices(IGuildService service, RaidReply reply)
    {
        if (service.Remote || reply == null) return;
        foreach (string id in reply.Resolved)
            if (reply.Raid(id) is { } raid) QueueNotice(DefenderNotice.FromRaid(raid));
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
        if (_noticeQueue.Count == 0) return;
        _noticeCurrent = _noticeQueue.Dequeue();
        _noticesShown.Add(_noticeCurrent);
        RenderNotice(_noticeCurrent, restart: true);
    }

    private void RenderNotice(DefenderNotice n, bool restart)
    {
        string title = n.Title;
        var color = n.Victory ? GameHud.RefuseColor : GameHud.GainColor;
        string when = n.AtUnixMs > 0 ? ClockTime(n.AtUnixMs) : "";
        string more = _noticeQueue.Count > 0 ? $" · {_noticeQueue.Count} more" : "";
        string source = n.Local ? $"local stub · what {n.Holder} would get" : "from the server";
        _hud.ShowNotice(title, color, n.Text, $"{when}{(when.Length > 0 ? " · " : "")}{source}{more} · click to dismiss", restart);
    }
}
