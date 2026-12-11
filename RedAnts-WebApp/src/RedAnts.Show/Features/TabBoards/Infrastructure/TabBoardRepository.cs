using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure;

namespace RedAnts.Show.Features.TabBoards.Infrastructure;

public sealed class TabBoardRepository(ShowDocuments documents) : ITabBoardRepository
{
    public const string Key = "Show:TabBoard";

    public async Task<TabBoard> GetAsync()
    {
        if (await documents.LoadAsync(Key) is not { } stored) return TabBoard.Empty;
        try { return (JsonSerializer.Deserialize<TabBoard>(stored.Value, ShowJson.Options) ?? TabBoard.Empty) with { Version = stored.Version }; }
        catch (JsonException e) { throw new DomainException($"Das gespeicherte Bord ({Key}) ist nicht lesbar und wird nicht überschrieben: {e.Message}"); }
    }

    public async Task<TabBoard> SaveAsync(TabBoard board) =>
        board with { Version = await documents.SaveAsync(Key, JsonSerializer.Serialize(board, ShowJson.Options), board.Version) };
}
