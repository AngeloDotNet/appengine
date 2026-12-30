using AppEngine.Results;

namespace AppEngine.Results.Abstractions.Tests;

public class DependencyTests
{
    [Fact]
    public void The_package_depends_only_on_the_base_library()
        => Assert.All(typeof(Result).Assembly.GetReferencedAssemblies(),
            reference => Assert.StartsWith("System.", reference.Name));
}
