using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure.Content;
using Xunit;

namespace RedAnts.Show.Tests.LedMedia;

public class PauseKeyNameTests
{
    [Fact]
    public void The_pause_key_does_not_take_a_name_the_shipped_board_already_uses()
    {
        var board = TabBoardStart.Build(DefaultDecks.All, []);

        Assert.DoesNotContain(board.Buttons, button => button.Label.Equals(PauseKeyTopUp.Label, StringComparison.OrdinalIgnoreCase));
    }
}
