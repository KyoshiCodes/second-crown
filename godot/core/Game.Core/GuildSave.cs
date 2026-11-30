using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GameCore;

/// <summary>
/// Guild save as JSON text (the local guild file, user://guild.json in the prototype). Like <see cref="HeroSave"/>, the
/// core only converts; the caller owns the file and passes the wall-clock time in.
/// Values out of range are trimmed, unknown halls / stores / ranks are refused with <see cref="FormatException"/>.
/// Version 2 stores a running build as absolute real-world start and finish times; a version 1 file's "time left" is
/// counted from its save time.
/// </summary>
public static class GuildSave
{
    public const int Version = 2;

    private sealed class Dto
    {
        [JsonPropertyName("version")] public int Version { get; set; }
        [JsonPropertyName("savedAtUnixMs")] public long SavedAtUnixMs { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("tier")] public int Tier { get; set; } = 1;
        [JsonPropertyName("treasury")] public Dictionary<string, long> Treasury { get; set; } = new();
        [JsonPropertyName("members")] public List<MemberDto> Members { get; set; } = new();
        [JsonPropertyName("halls")] public Dictionary<string, HallDto> Halls { get; set; } = new();
        [JsonPropertyName("log")] public List<string>? Log { get; set; }
    }

    private sealed class MemberDto
    {
        [JsonPropertyName("id")] public string Id { get; set; } = "";
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("rank")] public string Rank { get; set; } = "";
        [JsonPropertyName("donated")] public long Donated { get; set; }
    }

    private sealed class HallDto
    {
        [JsonPropertyName("tier")] public int Tier { get; set; }
        [JsonPropertyName("buildLeftMs")] public long? BuildLeftMs { get; set; }
        [JsonPropertyName("buildStartUnixMs")] public long BuildStartUnixMs { get; set; }
        [JsonPropertyName("buildDoneUnixMs")] public long BuildDoneUnixMs { get; set; }
    }

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public static string ToJson(Guild g, long savedAtUnixMs)
    {
        var dto = new Dto
        {
            Version = Version,
            SavedAtUnixMs = savedAtUnixMs,
            Name = g.Name,
            Tier = g.Tier,
            Log = g.Log.ToList(),
        };
        foreach (var s in Guild.Stores) dto.Treasury[s] = g.Treasury(s);
        foreach (var m in g.Members) dto.Members.Add(new MemberDto { Id = m.Id, Name = m.Name, Rank = m.Rank.ToString(), Donated = m.Donated });
        foreach (var h in Guild.Halls)
        {
            var st = g.HallState(h.Id);
            dto.Halls[h.Id] = new HallDto { Tier = st.Tier, BuildStartUnixMs = st.Build.StartUnixMs, BuildDoneUnixMs = st.Build.EndUnixMs };
        }
        return JsonSerializer.Serialize(dto, Options);
    }

    public static Guild FromJson(string json, out long savedAtUnixMs)
    {
        Dto? dto;
        try { dto = JsonSerializer.Deserialize<Dto>(json); }
        catch (JsonException e) { throw new FormatException($"guild save is not valid JSON: {e.Message}", e); }
        if (dto == null) throw new FormatException("guild save is empty");
        if (dto.Version < 1 || dto.Version > Version) throw new FormatException($"guild save version {dto.Version} is not supported");

        var g = new Guild(dto.Name) { Tier = Math.Clamp(dto.Tier, 1, Guild.MaxTier) };
        foreach (var (store, amount) in dto.Treasury)
        {
            if (!Guild.Stores.Contains(store)) throw new FormatException($"unknown treasury store '{store}'");
            g.RestoreTreasury(store, amount);
        }
        if (dto.Members.Count == 0) throw new FormatException("guild has no members");
        foreach (var m in dto.Members.Take(Guild.MaxMembers))
        {
            if (!Enum.TryParse(m.Rank, out GuildRank rank) || !Enum.IsDefined(rank)) throw new FormatException($"unknown rank '{m.Rank}'");
            if (string.IsNullOrWhiteSpace(m.Id)) throw new FormatException("guild member without an id");
            var member = g.AddMember(m.Id, m.Name, rank);
            member.Donated = Math.Max(0, m.Donated);
        }
        if (g.Master == null) g.Members[0].Rank = GuildRank.GuildMaster; // a roster always has a master
        bool building = false;
        foreach (var (id, h) in dto.Halls)
        {
            if (Guild.Hall(id) is not { } def) throw new FormatException($"unknown guild hall '{id}'");
            int tier = Math.Clamp(h.Tier, 0, Math.Min(Guild.MaxTier, g.Tier));
            long longest = Guild.BuildMsPerTier * (tier + 1);
            var build = WallTimer.None;
            if (tier < g.Tier && !building)
            {
                if (dto.Version >= 2)
                {
                    // Trimmed, never trusted: a build lasts exactly its tier's length.
                    long done = Math.Max(0, h.BuildDoneUnixMs);
                    if (dto.SavedAtUnixMs > 0) done = Math.Min(done, dto.SavedAtUnixMs + longest);
                    if (done > 0 && h.BuildStartUnixMs < done) build = new WallTimer(done - longest, done);
                }
                else
                {
                    long left = Math.Clamp(h.BuildLeftMs ?? 0, 0, longest);
                    if (left > 0) build = new WallTimer(dto.SavedAtUnixMs + left - longest, dto.SavedAtUnixMs + left);
                }
            }
            building |= build.Active;
            g.RestoreHall(def.Id, tier, build);
        }
        g.RestoreLog(dto.Log ?? new List<string>());
        savedAtUnixMs = dto.SavedAtUnixMs;
        return g;
    }
}
