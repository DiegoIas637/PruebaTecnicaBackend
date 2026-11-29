using System.Reflection;

namespace PruebaTecnicaBackend.Tests;

public class ArquitecturaTests
{
    private const string Raiz = "PruebaTecnicaBackend.";
    private static readonly Assembly Ensamblado = typeof(Program).Assembly;

    [Theory]
    [InlineData("Dominio", new[] { "Aplicacion", "Adaptadores" }, new[] { "Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Microsoft.Extensions" })]
    [InlineData("Aplicacion", new[] { "Adaptadores" }, new[] { "Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Microsoft.Data" })]
    [InlineData("Adaptadores.Entrada", new[] { "Adaptadores.Salida" }, new string[0])]
    [InlineData("Adaptadores.Salida", new[] { "Adaptadores.Entrada" }, new string[0])]
    public void Las_dependencias_apuntan_hacia_el_nucleo(string capa, string[] capasProhibidas, string[] externosProhibidos)
    {
        var violaciones =
            from tipo in Ensamblado.GetTypes()
            where tipo.Namespace?.StartsWith(Raiz + capa, StringComparison.Ordinal) == true
            from dependencia in DependenciasDe(tipo)
            let ns = dependencia.Namespace ?? ""
            where capasProhibidas.Any(c => ns.StartsWith(Raiz + c, StringComparison.Ordinal))
                  || externosProhibidos.Any(e => ns.StartsWith(e, StringComparison.Ordinal))
            select $"{tipo.FullName} -> {dependencia.FullName}";

        Assert.Empty(violaciones.Distinct());
    }

    [Fact]
    public void Los_casos_de_uso_se_exponen_solo_por_puertos_de_entrada()
    {
        var controlador = Ensamblado.GetTypes().Single(t => t.Name == "RecoleccionesController");
        var parametros = controlador.GetConstructors().Single().GetParameters().Select(p => p.ParameterType);

        Assert.All(parametros, p =>
        {
            Assert.True(p.IsInterface);
            Assert.StartsWith(Raiz + "Aplicacion.Puertos.Entrada", p.Namespace);
        });
    }

    private static IEnumerable<Type> DependenciasDe(Type tipo)
    {
        const BindingFlags todo = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var tipos = new List<Type?> { tipo.BaseType };
        tipos.AddRange(tipo.GetInterfaces());
        tipos.AddRange(tipo.GetFields(todo).Select(f => f.FieldType));
        tipos.AddRange(tipo.GetProperties(todo).Select(p => p.PropertyType));
        foreach (var m in tipo.GetMethods(todo))
        {
            tipos.Add(m.ReturnType);
            tipos.AddRange(m.GetParameters().Select(p => p.ParameterType));
        }
        foreach (var c in tipo.GetConstructors(todo))
            tipos.AddRange(c.GetParameters().Select(p => p.ParameterType));

        return tipos.OfType<Type>().SelectMany(Expandir);
    }

    private static IEnumerable<Type> Expandir(Type t)
    {
        if (t.HasElementType)
        {
            foreach (var e in Expandir(t.GetElementType()!)) yield return e;
            yield break;
        }
        yield return t;
        if (t.IsGenericType)
            foreach (var a in t.GetGenericArguments().SelectMany(Expandir))
                yield return a;
    }
}
