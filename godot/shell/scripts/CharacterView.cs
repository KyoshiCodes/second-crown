namespace SecondCrownShell;

/// <summary>
/// Character's last confirmed hero summary from read-only <c>GET /me</c> with the login token: name, account type,
/// motto, crest and the server time of the check. Starts empty; only a complete reply for this account fills it, and
/// anything else keeps the last confirmed summary.
/// </summary>
public sealed class CharacterView : IAccountCheck
{
    /// <summary>Server time (HTTP Date) of the last confirmed read (0 = never).</summary>
    public long ConfirmedAtMs { get; private set; }
    public bool HasView => ConfirmedAtMs > 0;
    public string AccountName { get; private set; } = "";
    public string Kind { get; private set; } = "";
    /// <summary>The account's motto from the web game ("" when none is set).</summary>
    public string Motto { get; private set; } = "";
    /// <summary>The account's crest id from the web game (the server's default is "sun").</summary>
    public string Crest { get; private set; } = "";
    /// <summary>Counts confirmed replies, so the portrait can tell a new summary from a redraw.</summary>
    public int Revision { get; private set; }

    /// <summary>Validates the whole reply before replacing the summary: same account ID, server <c>Date</c>, a
    /// nonblank name and kind. Motto and crest are optional strings; a non-string value rejects the reply.</summary>
    public bool Apply(ApiResult result, string accountId)
    {
        long server = CombatView.ConfirmedTime(result, accountId);
        if (server <= 0) return false;
        var body = result.Body;
        string name = ShellApi.Str(body, "name");
        string kind = ShellApi.Str(body, "kind");
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(kind)) return false;
        string motto = ShellApi.Str(body, "motto");
        string crest = ShellApi.Str(body, "crest");
        if ((body["motto"] != null && motto == null) || (body["crest"] != null && crest == null)) return false;
        ConfirmedAtMs = server;
        AccountName = name.Trim();
        Kind = kind.Trim();
        Motto = motto?.Trim() ?? "";
        Crest = crest?.Trim() ?? "";
        Revision++;
        return true;
    }
}
