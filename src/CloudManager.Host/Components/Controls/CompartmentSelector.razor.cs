namespace CloudManager.Host.Components.Controls;

using CloudManager.Host.Infrastructure.Components;
using CloudManager.Infrastructure.OracleCloud;

using Microsoft.AspNetCore.Components;

// Compartment switch shown in the app bar; pages reload through the session change event
public sealed partial class CompartmentSelector
{
    [Inject]
    public required OciClientFactory ClientFactory { get; set; }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        ClientFactory.ListingWarning += OnListingWarning;
    }

    protected override Task OnInitializedAsync() => LoadCompartmentsAsync();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ClientFactory.ListingWarning -= OnListingWarning;
        }

        base.Dispose(disposing);
    }

    private void OnListingWarning(object? sender, OciListingWarningEventArgs e)
    {
        var names = String.Join(", ", e.CompartmentIds.Take(3).Select(CompartmentPath));
        Snackbar.AddWarning($"{e.CompartmentIds.Count} 件のコンパートメントを取得できませんでした: {names}{(e.CompartmentIds.Count > 3 ? " ほか" : string.Empty)} ({e.Message})");
    }

    // The list is reloaded after a profile switch
    protected override Task OnSessionChangedAsync() => LoadCompartmentsAsync();

    private async Task LoadCompartmentsAsync()
    {
        if (!Session.IsProfileAvailable || Session.IsLoaded)
        {
            return;
        }

        try
        {
            await Session.EnsureLoadedAsync(IdentityService);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Snackbar.AddWarning($"コンパートメントの取得に失敗しました: {FormatError(ex)}");
        }
    }

    private void OnCompartmentChanged(string? compartmentId)
    {
        if (!String.IsNullOrEmpty(compartmentId))
        {
            Session.SetCompartment(compartmentId);
        }
    }
}
