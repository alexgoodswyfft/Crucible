using Xunit;

namespace Crucible.Core.Tests;

public sealed class FoundationTests
{
    [Fact]
    public void CoreAssemblyCanBeLoaded()
    {
        // Bootstrap smoke test verifies the test runner and production reference.
        var assembly = System.Reflection.Assembly.Load("Crucible.Core");
        Assert.Equal("Crucible.Core", assembly.GetName().Name);
    }
}
