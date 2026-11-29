using Xunit;

namespace RedAnts.Architecture.Tests;

public class AnimationTemplateRules
{
    static readonly string Agent = Path.Combine("src", "RedAnts.Show.Agent", "wwwroot", "animation");
    static readonly string Board = Path.Combine("src", "RedAnts.Show", "wwwroot", "show", "led");

    [Fact]
    public void Board_preview_plays_the_same_templates_the_agent_renders_into_clips()
    {
        var root = RedAntsArchitecture.RepoRoot();
        var agent = Path.Combine(root, Agent);
        var board = Path.Combine(root, Board);
        var differing = Directory.GetFiles(agent, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(agent, file))
            .Where(file => !file.Equals("render.html", StringComparison.OrdinalIgnoreCase))
            .Where(file => !File.Exists(Path.Combine(board, file))
                || !File.ReadAllBytes(Path.Combine(agent, file)).SequenceEqual(File.ReadAllBytes(Path.Combine(board, file))))
            .ToList();
        Assert.True(differing.Count == 0,
            $"Copy these files from {Agent} to {Board} so the board preview matches the clips: {string.Join(", ", differing)}");
    }
}
