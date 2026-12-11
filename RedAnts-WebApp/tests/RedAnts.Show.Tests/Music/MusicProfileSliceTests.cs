using RedAnts.Domain;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Music;
using Xunit;

namespace RedAnts.Show.Tests.Music;

public class MusicProfileSliceTests
{
    [Fact]
    public async Task SaveDJProfiles_rejects_duplicate_ids_without_saving()
    {
        var profiles = new RecordingProfiles();
        var handler = new SaveDJProfiles.Handler(profiles);
        var command = new SaveDJProfiles.Command([new DJProfile("a", "A", null, []), new DJProfile("a", "B", null, [])]);

        await Assert.ThrowsAsync<DomainException>(() => handler.HandleAsync(command));
        Assert.Null(profiles.Saved);
    }

    [Fact]
    public async Task SaveDJProfiles_stores_valid_profiles()
    {
        var profiles = new RecordingProfiles();
        var list = new List<DJProfile> { new("a", "A", null, []), new("b", "B", null, []) };

        await new SaveDJProfiles.Handler(profiles).HandleAsync(new SaveDJProfiles.Command(list));

        Assert.Same(list, profiles.Saved);
    }

    [Fact]
    public async Task GetDJProfiles_returns_the_stored_profiles()
    {
        var profiles = new RecordingProfiles { Stored = [new DJProfile("x", "X", null, [])] };

        var result = await new GetDJProfiles.Handler(profiles).HandleAsync(new GetDJProfiles.Query());

        Assert.Single(result);
        Assert.Equal("x", result[0].Id);
    }

    private sealed class RecordingProfiles : IDJProfiles
    {
        public IReadOnlyList<DJProfile> Stored { get; set; } = [];
        public IReadOnlyList<DJProfile>? Saved { get; private set; }

        public Task<IReadOnlyList<DJProfile>> GetAllAsync() => Task.FromResult(Stored);

        public Task SaveAllAsync(IReadOnlyList<DJProfile> profiles)
        {
            Saved = profiles;
            return Task.CompletedTask;
        }
    }
}
