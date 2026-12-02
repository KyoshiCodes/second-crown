namespace SecondCrownShell;

/// <summary>
/// The last confirmed Guild check. The server's guild routes are all POSTs that can change state
/// (<c>/api/guild/fetch</c> settles arrived raids and marks defender notices read), so Guild confirms through the
/// read-only <c>GET /me</c> with the login token instead. That reply names the account but carries no roster, so the
/// member list stays empty until the server offers a read-only roster.
/// </summary>
public sealed class GuildView : IAccountCheck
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
        ConfirmedAtMs = server;
        AccountName = ShellApi.Str(result.Body, "name") ?? "";
        return true;
    }
}
