using RedAnts.Show.Domain;
using RedAnts.Show.Features.Agents;

namespace RedAnts.Show.Features.TabBoards;

public static class SaveTabBoard
{
    public sealed record Command(TabBoard Board);

    public sealed class Handler(ITabBoardRepository boards, AgentSync sync)
    {
        public async Task<TabBoard> HandleAsync(Command command)
        {
            var board = command.Board.Validated();
            await boards.SaveAsync(board);
            // Connected halls get the new keys right away, so the Streamdecks show what the admin just changed.
            await sync.PushAllAsync();
            return board;
        }
    }
}
