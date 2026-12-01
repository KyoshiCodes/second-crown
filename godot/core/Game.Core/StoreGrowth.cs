using System;
using System.Collections.Generic;
using System.Linq;

namespace GameCore;

/// <summary>
/// The store growth cap, the same rule as the Node server (server/playerstores.mjs capGrowth). A reported store may
/// rise by at most <see cref="PerSecond"/> for each second of service wall-clock time since the copy was last written by
/// a report, counting at most <see cref="WindowMs"/>. A first report may hold at most <see cref="FirstReportMax"/> per
/// store. A rise above the cap is clamped to the allowed maximum; drops are always taken (the player spent).
/// The Node server always applies it; <see cref="LocalGuildService"/> only when <c>CapStoreGrowth</c> is on.
/// </summary>
public static class StoreGrowth
{
    public const long PerSecond = 60;
    public const long WindowMs = 12L * 60 * 60 * 1000;
    public const long FirstReportMax = 20_000;

    /// <summary>
    /// The totals the service accepts and the stores it lowered (display order). <paramref name="reportedAtUnixMs"/>
    /// null or 0 with an old copy counts the whole window (a copy saved before the cap existed).
    /// </summary>
    public static (Dictionary<string, long> Stores, IReadOnlyList<string> Clamped) Cap(
        IReadOnlyDictionary<string, long>? old, long? reportedAtUnixMs, IReadOnlyDictionary<string, long> reported, long nowUnixMs)
    {
        long elapsed = old != null && reportedAtUnixMs is > 0 ? Math.Clamp(nowUnixMs - reportedAtUnixMs.Value, 0, WindowMs) : WindowMs;
        long rise = PerSecond * elapsed / 1000;
        var stores = new Dictionary<string, long>();
        var clamped = new List<string>();
        foreach (var s in Guild.Stores)
        {
            long had = old != null && old.TryGetValue(s, out long h) ? h : 0;
            long max = old != null ? Math.Min(int.MaxValue, had + rise) : FirstReportMax;
            long v = reported[s];
            if (v > max && v > had)
            {
                stores[s] = Math.Max(max, had);
                clamped.Add(s);
            }
            else stores[s] = v;
        }
        return (stores, clamped);
    }

    /// <summary>The same note text as the Node server.</summary>
    public static string Note(IEnumerable<string> clamped, IReadOnlyDictionary<string, long> stores) =>
        $"Server cap: {string.Join(", ", clamped.Select(s => $"{s} {stores[s].ToString("N0", System.Globalization.CultureInfo.InvariantCulture)}"))}. Stores grow at most {PerSecond} per second since your last report.";
}
