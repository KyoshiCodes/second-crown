using System;

namespace SecondCrownShell;

/// <summary>
/// The last confirmed sign-in check made from Combat. The read-only <c>GET /me</c> gives the identity and HTTP
/// <c>Date</c> for the token's account. The zone preview and the planned combat features are separate from this read.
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
