using Xunit;

namespace SubmittalTracker.Tests.Web.Fixtures;

/// <summary>
/// One instance per test class. Provides the factory (one DB per class) and
/// the seeded world so individual tests don't repeat setup.
/// </summary>
public sealed class WebTestFixture : IAsyncLifetime
{
    public SubmittalTrackerWebFactory Factory { get; } = new();
    public SeededWorld World { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        World = await WebTestData.SeedStandardWorldAsync(Factory);
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
    }
}