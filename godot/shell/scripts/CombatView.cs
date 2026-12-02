using System;

namespace SecondCrownShell;

/// <summary>
/// The last confirmed sign-in check made from Combat. The read-only <c>GET /me</c> gives the identity and HTTP
/// <c>Date</c> for the token's account. The zone preview and the planned combat features are separate from this read.
/// </summary>
public sealed class CombatView : IAccountCheck
{
    /// <summary>Server time (HTTP Date) of the last confirmed read (0 = never).</summary>
    public long ConfirmedAtMs { get; private set; }
    public bool HasView => ConfirmedAtMs > 0;

    /// <summary>Validates the whole reply before replacing the view; anything else keeps the last confirmed read.</summary>
    public bool Apply(ApiResult result, string accountId)
    {
        long server = ConfirmedTime(result, accountId);
        if (server <= 0) return false;
        ConfirmedAtMs = server;
        return true;
    }

    /// <summary>The server time of a complete HTTP 200 <c>GET /me</c> reply for this account, or 0 when the reply
    /// does not confirm it. Shared by every panel that confirms through the sign-in route.</summary>
    internal static long ConfirmedTime(ApiResult result, string accountId)
    {
        long server = result?.ServerDateMs ?? 0;
        if (result == null || !result.IsOk || result.Http != 200 || result.Body == null || string.IsNullOrEmpty(accountId) ||
            server <= 0 || server > DateTimeOffset.MaxValue.ToUnixTimeMilliseconds() ||
            ShellApi.Str(result.Body, "id") != accountId) return 0;
        return server;
    }
}

/// <summary>A panel's confirmed account check: a validated <c>GET /me</c> reply for the login token's account.</summary>
public interface IAccountCheck
{
    long ConfirmedAtMs { get; }
    bool HasView { get; }
    bool Apply(ApiResult result, string accountId);
}
