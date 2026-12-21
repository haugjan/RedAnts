using RedAnts.Show.Domain;
using Xunit;

namespace RedAnts.Show.Tests.TabBoards;

// Every step a button can run has to be selectable, or it exists only for whoever knows it.
public class StepVocabularyTests
{
    [Theory]
    [InlineData(KeyActions.LedMedium)]
    [InlineData(KeyActions.LedBand)]
    [InlineData(KeyActions.LedLoop)]
    [InlineData(KeyActions.Wait)]
    [InlineData(KeyActions.WaitForContent)]
    public void A_step_the_agent_runs_can_be_chosen_in_the_editor(string action)
    {
        Assert.Contains(action, KeyActions.All);
    }

    [Fact]
    public void Every_step_in_the_list_says_what_it_does()
    {
        Assert.All(KeyActions.All, action => Assert.NotEqual(action, KeyActions.Label(action)));
    }
}
