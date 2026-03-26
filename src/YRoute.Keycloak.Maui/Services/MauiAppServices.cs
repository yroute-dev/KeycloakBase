namespace YRoute.Keycloak.Maui.Services;

public static class MauiAppServices
{
    private static readonly object SyncRoot = new();
    private static Uri? _pendingUri;

    public static IServiceProvider? Provider { get; private set; }

    public static void SetProvider(IServiceProvider provider)
    {
        lock (SyncRoot)
        {
            Provider = provider;
            if (_pendingUri is null)
            {
                return;
            }

            var handler = Provider.GetService<MauiOidcCallbackHandler>();
            if (handler != null)
            {
                _ = handler.HandleAsync(_pendingUri);
            }

            _pendingUri = null;
        }
    }

    public static void SetPendingUri(Uri uri)
    {
        lock (SyncRoot)
        {
            if (Provider is null)
            {
                _pendingUri = uri;
                return;
            }

            var handler = Provider.GetService<MauiOidcCallbackHandler>();
            if (handler != null)
            {
                _ = handler.HandleAsync(uri);
            }
        }
    }
}
