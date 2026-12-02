using System;

namespace SecondCrownShell;

/// <summary>
/// The last confirmed Combat read for the signed-in account. The server has no combat routes yet, so the Combat
/// panel's Refresh uses the read-only <c>GET /me</c> with the login Bearer token as its confirmation: a complete
/// HTTP 200 reply naming the token's own account id, stamped with the server's HTTP <c>Date</c>. While the server
/// holds no combat state, a confirmed read always means "no fight in progress". Nothing here is computed locally.
/// </summary>
public sealed class CombatView
{
    /// <summary>Server time (HTTP Date) of the last confirmed read (0 = never).</summary>
    public long ConfirmedAtMs { get; private set; }
    public bool HasView => ConfirmedAtMs > 0;

    /// <summary>Validates the whole reply before replacing the view; anything else keeps the last confirmed read.</summary>
    public bool Apply(ApiResult result, string accountId)
    {
        long server = result?.ServerDateMs ?? 0;
        if (result == null || !result.IsOk || result.Http != 200 || result.Body == null || string.IsNullOrEmpty(accountId) ||
            server <= 0 || server > DateTimeOffset.MaxValue.ToUnixTimeMilliseconds() ||
            ShellApi.Str(result.Body, "id") != accountId) return false;
        ConfirmedAtMs = server;
        return true;
    }
}
