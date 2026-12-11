using Microsoft.AspNetCore.Components;

namespace RedAnts.Show.Features.Admin;

public abstract class EditorTab : ComponentBase
{
    protected string? Status { get; private set; }

    protected bool StatusIsError { get; private set; }

    protected bool Dirty { get; set; }

    protected void Touch() => Dirty = true;

    protected async Task Guarded(Func<Task> work)
    {
        Status = null;
        try { await work(); }
        catch (Exception ex) when (ex is DomainException or ConcurrencyException) { Fail(ex.Message); }
    }

    protected void Notify(string text)
    {
        Status = text;
        StatusIsError = false;
    }

    protected void Fail(string text)
    {
        Status = text;
        StatusIsError = true;
    }
}
