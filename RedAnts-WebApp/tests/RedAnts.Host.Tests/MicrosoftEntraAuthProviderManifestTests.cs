using System.Text.Json;
using RedAnts.Infrastructure.Shared;
using Xunit;

namespace RedAnts.Host.Tests;

public class MicrosoftEntraAuthProviderManifestTests
{
    private readonly MicrosoftEntraAuthProviderManifestReader _reader = new();

    private async Task<JsonElement> ProviderAsync()
    {
        var manifest = (await _reader.ReadPackageManifestsAsync()).Single();
        var json = JsonSerializer.Serialize(manifest.Extensions);
        return JsonDocument.Parse(json).RootElement[0].Clone();
    }

    [Fact]
    public async Task The_provider_is_the_entra_scheme_of_the_composer()
    {
        var provider = await ProviderAsync();

        Assert.Equal("authProvider", provider.GetProperty("type").GetString());
        Assert.Equal("Umbraco.MicrosoftEntra", provider.GetProperty("forProviderName").GetString());
    }

    [Fact]
    public async Task The_login_goes_straight_to_microsoft_without_a_click()
    {
        var provider = await ProviderAsync();

        Assert.True(provider.GetProperty("meta").GetProperty("behavior").GetProperty("autoRedirect").GetBoolean());
    }

    [Fact]
    public async Task Accounts_are_not_linked_by_hand()
    {
        var provider = await ProviderAsync();

        Assert.False(provider.GetProperty("meta").GetProperty("linking").GetProperty("allowManualLinking").GetBoolean());
    }
}
