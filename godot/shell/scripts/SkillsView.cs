using System.Collections.Generic;

namespace SecondCrownShell;

/// <summary>
/// The static skill catalog and the last confirmed sign-in check made from Skills. The timestamp belongs to the
/// same-account <c>GET /me</c> reply and is independent of Combat's sign-in check.
/// </summary>
public sealed class SkillsView : IAccountCheck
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

    /// <summary>Validates the whole reply before replacing the view; anything else keeps the last confirmed check.</summary>
    public bool Apply(ApiResult result, string accountId)
    {
        long server = CombatView.ConfirmedTime(result, accountId);
        if (server <= 0) return false;
        ConfirmedAtMs = server;
        return true;
    }
}
