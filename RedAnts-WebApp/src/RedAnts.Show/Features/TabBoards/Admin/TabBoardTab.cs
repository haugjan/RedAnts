using Microsoft.AspNetCore.Components;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Admin;

namespace RedAnts.Show.Features.TabBoards.Admin;

public abstract class TabBoardTab : EditorTab
{
    [Inject] protected GetTabBoard.Handler BoardQuery { get; set; } = default!;
    [Inject] protected SaveTabBoard.Handler BoardSave { get; set; } = default!;

    protected TabBoard Board { get; private set; } = TabBoard.Empty;

    protected override async Task OnInitializedAsync() => await LoadAsync();

    protected virtual Task OnBoardLoadedAsync() => Task.CompletedTask;

    protected async Task LoadAsync()
    {
        Board = await BoardQuery.HandleAsync(new GetTabBoard.Query());
        Dirty = false;
        await OnBoardLoadedAsync();
    }

    protected async Task<bool> SaveBoardAsync(Func<TabBoard, TabBoard> change)
    {
        var saved = false;
        await Guarded(async () =>
        {
            Board = await BoardSave.HandleAsync(new SaveTabBoard.Command(change(Board)));
            Dirty = false;
            await OnBoardLoadedAsync();
            Notify("Gespeichert.");
            saved = true;
        });
        return saved;
    }
}
