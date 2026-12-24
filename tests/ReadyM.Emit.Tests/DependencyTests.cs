using Xunit;

namespace ReadyM.Emit.Tests;

public class DependencyTests
{
    [Fact]
    public void CoreCanBeUsedWithoutCecil()
    {
        Assert.DoesNotContain(typeof(ILMethod).Assembly.GetReferencedAssemblies(),
            assembly => assembly.Name is "Mono.Cecil" or "ReadyM.Emit.Cecil");
    }
}
