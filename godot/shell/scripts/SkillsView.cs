using System.Collections.Generic;

namespace SecondCrownShell;

/// <summary>
/// The skills the Skills panel lists, and the last confirmed skills check. The server keeps no skill progress yet,
/// so the check is the read-only <c>GET /me</c> with the login token: a complete reply for this account, stamped
/// with the server's HTTP <c>Date</c>, confirms that the account has no skill started. Until then the cards wait.
/// Kept apart from <see cref="CombatView"/> so a Skills check never moves Combat's sign-in time.
/// </summary>
public sealed class SkillsView
{
    public enum Kind { Farming, Woodcutting, Mining, Combat, Research }

    public readonly record struct Skill(Kind Kind, string Name, string Blurb);

    public static readonly IReadOnlyList<Skill> All = new Skill[]
    {
        new(Kind.Farming, "Farming", "Grow Food for the hold"),
        new(Kind.Woodcutting, "Woodcutting", "Fell trees for Wood"),
        new(Kind.Mining, "Mining", "Quarry Stone and ore"),
        new(Kind.Combat, "Combat", "Train the hero's arms"),
        new(Kind.Research, "Research", "Study at the royal library"),
    };

    /// <summary>Server time (HTTP Date) of the last confirmed check (0 = never).</summary>
    public long ConfirmedAtMs { get; private set; }
    public bool HasView => ConfirmedAtMs > 0;

    /// <summary>Every card's status line: only a confirmed check says anything about progress, and the server has
    /// no skill progress to report yet.</summary>
    public string Status => HasView ? "Not started" : "Awaiting server check";

    /// <summary>Validates the whole reply before replacing the view; anything else keeps the last confirmed check.</summary>
    public bool Apply(ApiResult result, string accountId)
    {
        long server = CombatView.ConfirmedTime(result, accountId);
        if (server <= 0) return false;
        ConfirmedAtMs = server;
        return true;
    }
}
