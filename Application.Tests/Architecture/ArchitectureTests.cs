using System.Reflection;

namespace Application.Tests.Architecture;

public class ArchitectureTests
{
    private static readonly string[] SolutionProjects = ["API", "Application", "Domain", "Infrastructure"];

    [Theory]
    [InlineData("Domain", new string[0])]
    [InlineData("Application", new[] { "Domain" })]
    [InlineData("Infrastructure", new[] { "Application", "Domain" })]
    [InlineData("API", new[] { "Application", "Domain", "Infrastructure" })]
    public void Each_project_references_only_the_layers_below_it(string project, string[] allowed)
    {
        var references = Assembly.Load(project).GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(SolutionProjects.Contains)
            .ToList();

        Assert.All(references, r => Assert.Contains(r, allowed));
    }

    [Fact]
    public void The_domain_has_no_framework_dependencies()
    {
        var references = Assembly.Load("Domain").GetReferencedAssemblies().Select(a => a.Name!).ToList();

        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => r.StartsWith("System.Text.Json", StringComparison.Ordinal));
    }

    [Fact]
    public void The_application_does_not_depend_on_persistence_or_http()
    {
        var references = Assembly.Load("Application").GetReferencedAssemblies().Select(a => a.Name!).ToList();

        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.Data.SqlClient", StringComparison.Ordinal));
    }
}
