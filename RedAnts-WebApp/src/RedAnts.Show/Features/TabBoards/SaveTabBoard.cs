using RedAnts.Show.Domain;
using RedAnts.Show.Features.Agents;

namespace RedAnts.Show.Features.TabBoards;

public static class SaveTabBoard
{
    public sealed record Command(TabBoard Board);

    public sealed class Handler(ITabBoardRepository boards, IAgentPush push)
    {
        public async Task<TabBoard> HandleAsync(Command command)
        {
            var board = await boards.SaveAsync(command.Board.Validated());
            await push.AllAsync();
            return board;
        }
    }
}
