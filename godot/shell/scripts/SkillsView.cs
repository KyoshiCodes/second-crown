using System.Collections.Generic;

namespace SecondCrownShell;

/// <summary>
/// The static skill catalog, the placeholder XP and progress lines, and the last confirmed sign-in check made from Skills. The timestamp belongs to the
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

    /// <summary>
    /// Placeholder XP fill (0..1) for a skill's bar. The server has no skill data yet, so every skill is untrained;
    /// replace this with the confirmed value once a skills read exists.
    /// </summary>
    public static float XpFraction(Kind kind) => 0f;

    /// <summary>A skill card's progress line: "Preview" until a confirmed read, then "Not started" (never for a pending or failed read).</summary>
    public string ProgressLine => HasView ? "Not started" : "Preview · not confirmed";

    /// <summary>The caption beside a skill's XP bar.</summary>
    public string XpCaption => HasView ? "0 XP" : "— XP";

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
