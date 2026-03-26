namespace YRoute.Keycloak.Maui.Services;

public sealed class MauiOidcState
{
    public string? CodeVerifier { get; private set; }
    public string? State { get; private set; }
    public string? Authority { get; private set; }
    public string? ClientId { get; private set; }
    public string? RedirectUri { get; private set; }

    public void SetPending(string codeVerifier, string state, string authority, string clientId, string redirectUri)
    {
        CodeVerifier = codeVerifier;
        State = state;
        Authority = authority;
        ClientId = clientId;
        RedirectUri = redirectUri;
    }

    public void Clear()
    {
        CodeVerifier = null;
        State = null;
        Authority = null;
        ClientId = null;
        RedirectUri = null;
    }
}
