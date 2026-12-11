using Microsoft.AspNetCore.Components;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Admin;

namespace RedAnts.Show.Features.Setup.Admin;

public abstract class SetupTab : EditorTab
{
    [Inject] protected GetShowSetup.Handler SetupQuery { get; set; } = default!;
    [Inject] protected SaveShowSetup.Handler SetupSave { get; set; } = default!;

    protected ShowSetup Setup { get; private set; } = ShowSetup.Empty;

    protected override async Task OnInitializedAsync() => await LoadAsync();

    protected virtual Task OnSetupLoadedAsync() => Task.CompletedTask;

    protected async Task LoadAsync()
    {
        Setup = await SetupQuery.HandleAsync(new GetShowSetup.Query());
        Dirty = false;
        await OnSetupLoadedAsync();
    }

    protected async Task SaveSetupAsync(Func<ShowSetup, ShowSetup> change) => await Guarded(async () =>
    {
        Setup = await SetupSave.HandleAsync(new SaveShowSetup.Command(change(Setup)));
        Dirty = false;
        await OnSetupLoadedAsync();
        Notify("Gespeichert; verbundene Agenten haben die Änderung bereits.");
    });
}
