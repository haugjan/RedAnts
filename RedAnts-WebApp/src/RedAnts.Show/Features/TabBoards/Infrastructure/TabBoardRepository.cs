using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure;

namespace RedAnts.Show.Features.TabBoards.Infrastructure;

public sealed class TabBoardRepository(ShowDocuments documents) : ITabBoardRepository
{
    public const string Key = "Show:TabBoard";

    public async Task<TabBoard> GetAsync()
    {
        if (await documents.ReadAsync(Key) is not { } json) return TabBoard.Empty;
        try { return JsonSerializer.Deserialize<TabBoard>(json, ShowJson.Options) ?? TabBoard.Empty; }
        catch (JsonException e) { throw new DomainException($"Das gespeicherte Bord ({Key}) ist nicht lesbar und wird nicht überschrieben: {e.Message}"); }
    }

    public Task SaveAsync(TabBoard board) =>
        documents.WriteAsync(Key, JsonSerializer.Serialize(board, ShowJson.Options));
}
