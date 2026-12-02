namespace SecondCrownShell;

/// <summary>
/// Settings' last confirmed account summary: name, kind and the server time of the last confirmed sign-in.
/// Fed only by validated <c>GET /me</c> replies (or the sign-in reply itself) for the login token's account.
/// </summary>
public sealed class SettingsView : IAccountCheck
{
    /// <summary>Server time (HTTP Date) of the last confirmed sign-in (0 = never).</summary>
    public long ConfirmedAtMs { get; private set; }
    public bool HasView => ConfirmedAtMs > 0;
    /// <summary>The account name from the last confirmed reply.</summary>
    public string AccountName { get; private set; } = "";
    /// <summary>The confirmed account kind. Guest creation omits it, so the initial summary can use the session kind.</summary>
    public string Kind { get; private set; } = "";
    /// <summary>True while the time shown came from the sign-in itself rather than a Settings check.</summary>
    public bool FromSignIn { get; private set; }

    /// <summary>Validates the whole reply before replacing the summary; anything else keeps the last confirmed one.</summary>
    public bool Apply(ApiResult result, string accountId) => Take(result, accountId, signIn: false);

    /// <summary>Seeds the summary from the reply that opened the menu, through the same validation.</summary>
    public bool ApplySignIn(ApiResult result, string accountId) => Take(result, accountId, signIn: true);

    private bool Take(ApiResult result, string accountId, bool signIn)
    {
        long server = CombatView.ConfirmedTime(result, accountId);
        if (server <= 0) return false;
        string name = ShellApi.Str(result.Body, "name");
        string kind = ShellApi.Str(result.Body, "kind");
        if (string.IsNullOrWhiteSpace(name) ||
            (string.IsNullOrWhiteSpace(kind) && (!signIn || result.Body.ContainsKey("kind")))) return false;
        ConfirmedAtMs = server;
        AccountName = name.Trim();
        Kind = kind?.Trim() ?? "";
        FromSignIn = signIn;
        return true;
    }
}
