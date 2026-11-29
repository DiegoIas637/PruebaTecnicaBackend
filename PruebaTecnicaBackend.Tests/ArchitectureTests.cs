using System.Reflection;

namespace PruebaTecnicaBackend.Tests;

public class ArchitectureTests
{
    private const string Root = "PruebaTecnicaBackend.";
    private static readonly Assembly Assembly = typeof(Program).Assembly;

    [Theory]
    [InlineData("Domain", new[] { "Application", "Adapters" }, new[] { "Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Microsoft.Extensions", "System.Text.Json" })]
    [InlineData("Application", new[] { "Adapters" }, new[] { "Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Microsoft.Data", "System.Text.Json" })]
    [InlineData("Adapters.Inbound", new[] { "Adapters.Outbound" }, new string[0])]
    [InlineData("Adapters.Outbound", new[] { "Adapters.Inbound" }, new string[0])]
    public void Dependencies_point_towards_the_core(string layer, string[] forbiddenLayers, string[] forbiddenExternals)
    {
        var violations =
            from type in Assembly.GetTypes()
            where type.Namespace?.StartsWith(Root + layer, StringComparison.Ordinal) == true
            from dependency in DependenciesOf(type)
            let ns = dependency.Namespace ?? ""
            where forbiddenLayers.Any(l => ns.StartsWith(Root + l, StringComparison.Ordinal))
                  || forbiddenExternals.Any(e => ns.StartsWith(e, StringComparison.Ordinal))
            select $"{type.FullName} -> {dependency.FullName}";

        Assert.Empty(violations.Distinct());
    }

    [Fact]
    public void Use_cases_are_exposed_only_through_inbound_ports()
    {
        var controller = Assembly.GetTypes().Single(t => t.Name == "CollectionsController");
        var parameters = controller.GetConstructors().Single().GetParameters().Select(p => p.ParameterType);

        Assert.All(parameters, p =>
        {
            Assert.True(p.IsInterface);
            Assert.StartsWith(Root + "Application.Ports.Inbound", p.Namespace);
        });
    }

    private static IEnumerable<Type> DependenciesOf(Type type)
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var types = new List<Type?> { type.BaseType };
        types.AddRange(type.GetInterfaces());
        types.AddRange(type.GetFields(all).Select(f => f.FieldType));
        types.AddRange(type.GetProperties(all).Select(p => p.PropertyType));
        foreach (var method in type.GetMethods(all))
        {
            types.Add(method.ReturnType);
            types.AddRange(method.GetParameters().Select(p => p.ParameterType));
        }
        foreach (var constructor in type.GetConstructors(all))
            types.AddRange(constructor.GetParameters().Select(p => p.ParameterType));

        return types.OfType<Type>().SelectMany(Expand);
    }

    private static IEnumerable<Type> Expand(Type t)
    {
        if (t.HasElementType)
        {
            foreach (var element in Expand(t.GetElementType()!))
                yield return element;
            yield break;
        }
        yield return t;
        if (t.IsGenericType)
            foreach (var argument in t.GetGenericArguments().SelectMany(Expand))
                yield return argument;
    }
}
