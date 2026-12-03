namespace SecondCrownShell;

/// <summary>
/// Map's last confirmed account name and check time from read-only <c>GET /me</c>. The server has no map route yet,
/// so this confirms only who is signed in; the location cards stay fixed previews and only their status lines
/// move once a check is confirmed.
/// </summary>
public sealed class MapView : IAccountCheck
{
    /// <summary>Server time (HTTP Date) of the last confirmed check (0 = never).</summary>
    public long ConfirmedAtMs { get; private set; }
    public bool HasView => ConfirmedAtMs > 0;
    /// <summary>The account name from the last confirmed reply.</summary>
    public string AccountName { get; private set; } = "";

    /// <summary>Validates the whole reply before replacing the view; anything else keeps the last confirmed check.</summary>
    public bool Apply(ApiResult result, string accountId)
    {
        long server = CombatView.ConfirmedTime(result, accountId);
        if (server <= 0) return false;
        string name = ShellApi.Str(result.Body, "name");
        if (string.IsNullOrWhiteSpace(name)) return false;
        ConfirmedAtMs = server;
        AccountName = name.Trim();
        return true;
    }
}
