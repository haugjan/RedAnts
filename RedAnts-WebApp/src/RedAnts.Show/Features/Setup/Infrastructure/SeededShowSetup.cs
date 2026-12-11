using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure.Content;

namespace RedAnts.Show.Features.Setup.Infrastructure;

public sealed class SeededShowSetup : IShowSetupDefaults
{
    public ShowSetup All() => ShowDefaults.Setup;
}
