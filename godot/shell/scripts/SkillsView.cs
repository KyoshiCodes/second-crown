using System.Collections.Generic;

namespace SecondCrownShell;

/// <summary>
/// The skill catalog (name, one-line blurb, short card description) and XP preview, plus the last confirmed sign-in
/// check made from Skills. The timestamp belongs to the same-account <c>GET /me</c> reply; the server keeps no skill XP yet,
/// so level and XP stay "—" whatever it confirms.
/// </summary>
public sealed class SkillsView : IAccountCheck
{
    public enum Kind { Farming, Woodcutting, Mining, Fishing, Combat, Research }

    public readonly record struct Skill(Kind Kind, string Name, string Blurb, string Description);

    public static readonly IReadOnlyList<Skill> All = new Skill[]
    {
        new(Kind.Farming, "Farming", "Grow Food for the hold", "Tend the fields so the hold never goes hungry."),
        new(Kind.Woodcutting, "Woodcutting", "Fell trees for Wood", "Fell pine and oak for planks and fuel."),
        new(Kind.Mining, "Mining", "Quarry Stone and ore", "Quarry stone and dig ore from the hills."),
        new(Kind.Fishing, "Fishing", "Net fish from the river", "Cast nets in the river for a steady catch."),
        new(Kind.Combat, "Combat", "Train the hero's arms", "Drill the hero's sword arm and guard."),
        new(Kind.Research, "Research", "Study at the royal library", "Read old tomes to unlock new crafts."),
    };

    /// <summary>
    /// Visual fill (0..1) for the empty XP preview.
    /// </summary>
    public static float XpFraction(Kind kind) => 0f;

    public const string LevelLine = "Level —";
    public const string XpCaption = "— XP";
    public const string Unconfirmed = "XP unavailable · not checked yet";

    /// <summary>The line inside every skill card's dark inset. It changes only when a confirmed check replaces the view.</summary>
    public static string StatusLine(IAccountCheck view) =>
        view.HasView ? $"XP unavailable · checked at {ShellTheme.Clock(view.ConfirmedAtMs)}" : Unconfirmed;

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
