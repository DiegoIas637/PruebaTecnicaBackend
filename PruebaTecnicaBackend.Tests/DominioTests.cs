using PruebaTecnicaBackend.Domain;

namespace PruebaTecnicaBackend.Tests;

public class TablaAforoTests
{
    private static readonly TablaAforo T0412 = new(
    [
        (15m, 98), (25m, 205), (35m, 328), (45m, 461), (55m, 599),
        (65m, 737), (75m, 870), (85m, 993), (95m, 1099), (105m, 1178),
    ]);

    [Theory]
    [InlineData(15.0, 98)]     // primera fila: nivel del agitador
    [InlineData(25.0, 205)]    // fila exacta
    [InlineData(105.0, 1178)]  // última fila: altura máxima
    [InlineData(20.9, 161)]    // 98 + 5.9/10 * 107 = 161.13
    [InlineData(20.0, 152)]    // 98 + 5/10 * 107 = 151.5 → mitad hacia arriba
    [InlineData(15.1, 99)]     // 98 + 0.1/10 * 107 = 99.07
    [InlineData(104.9, 1177)]  // 1099 + 9.9/10 * 79 = 1177.21
    public void Interpola_linealmente_y_redondea_mitad_hacia_arriba(double altura, int litrosEsperados) =>
        Assert.Equal(litrosEsperados, T0412.CalcularLitros((decimal)altura));

    [Theory]
    [InlineData(14.9)]
    [InlineData(105.1)]
    public void Rechaza_alturas_fuera_de_la_tabla(double altura) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => T0412.CalcularLitros((decimal)altura));

    [Fact]
    public void Rechaza_alturas_con_mas_de_un_decimal() =>
        Assert.Throws<ArgumentException>(() => T0412.CalcularLitros(20.95m));

    [Fact]
    public void Redondea_la_mitad_exacta_hacia_arriba_y_lo_inferior_hacia_abajo()
    {
        var t = new TablaAforo([(10m, 0), (20m, 1)]);
        Assert.Equal(1, t.CalcularLitros(15.0m));  // 0.5 → 1
        Assert.Equal(0, t.CalcularLitros(14.9m));  // 0.49 → 0
    }

    [Fact]
    public void Expone_agitador_y_altura_maxima()
    {
        Assert.Equal(15m, T0412.AlturaMinimaCm);
        Assert.Equal(105m, T0412.AlturaMaximaCm);
        Assert.True(T0412.EstaPorDebajoDelAgitador(14.9m));
        Assert.False(T0412.EstaPorDebajoDelAgitador(15.0m));
        Assert.True(T0412.SuperaAlturaMaxima(105.1m));
        Assert.False(T0412.SuperaAlturaMaxima(105.0m));
    }

    [Fact]
    public void Rechaza_tablas_mal_formadas()
    {
        Assert.Throws<ArgumentException>(() => new TablaAforo([(10m, 5)]));
        Assert.Throws<ArgumentException>(() => new TablaAforo([(20m, 5), (10m, 9)]));
        Assert.Throws<ArgumentException>(() => new TablaAforo([(10m, 9), (20m, 5)]));
    }
}

public class PoliticaRecoleccionTests
{
    private static readonly TablaAforo Aforo = new([(15m, 98), (25m, 205), (35m, 328)]);
    private static readonly TipoLeche Vaca = new("VACA", 1032, 2180, 30, 4.0m, 6.0m);

    [Fact]
    public void Calcula_litros_peso_y_valor_con_bonificacion_por_frio()
    {
        var r = PoliticaRecoleccion.Evaluar(Aforo, Vaca, 20.9m, 3.8m, Antibiotico.Negativo);

        Assert.Equal(EstadoRecoleccion.Recolectada, r.Estado);
        Assert.Null(r.Motivo);
        Assert.Equal(161, r.Litros);
        Assert.Equal(166_152, r.Gramos);
        Assert.Equal(355_810, r.ValorCop);
        Assert.Equal(166.2m, Medidas.GramosAKg(r.Gramos));
    }

    [Theory]
    [InlineData(4.0, 2210)]  // 4.0 °C o menos: bonificación
    [InlineData(4.1, 2180)]
    [InlineData(6.0, 2180)]  // 6.0 todavía se recolecta
    public void Bonificacion_y_limite_de_temperatura(double temperatura, int pesosPorLitro)
    {
        var r = PoliticaRecoleccion.Evaluar(Aforo, Vaca, 15.0m, (decimal)temperatura, Antibiotico.Negativo);
        Assert.Equal(EstadoRecoleccion.Recolectada, r.Estado);
        Assert.Equal(98L * pesosPorLitro, r.ValorCop);
    }

    [Fact]
    public void Temperatura_sobre_el_limite_no_se_recolecta()
    {
        var r = PoliticaRecoleccion.Evaluar(Aforo, Vaca, 25.0m, 6.1m, Antibiotico.Negativo);
        Assert.Equal(EstadoRecoleccion.NoRecolectada, r.Estado);
        Assert.Equal(MotivoNoRecoleccion.Temperatura, r.Motivo);
        Assert.Equal((0, 0L, 0L), (r.Litros, r.Gramos, r.ValorCop));
    }

    [Theory]
    [InlineData(12.0, 7.0, Antibiotico.Positivo, MotivoNoRecoleccion.AlturaMinima)]   // las tres: gana la altura
    [InlineData(14.9, 3.0, Antibiotico.Negativo, MotivoNoRecoleccion.AlturaMinima)]
    [InlineData(25.0, 7.0, Antibiotico.Positivo, MotivoNoRecoleccion.Antibiotico)]    // antibiótico antes que temperatura
    [InlineData(25.0, 3.0, Antibiotico.Positivo, MotivoNoRecoleccion.Antibiotico)]
    public void El_primer_motivo_en_el_orden_del_glosario_fija_el_resultado(
        double altura, double temperatura, Antibiotico antibiotico, MotivoNoRecoleccion esperado)
    {
        var r = PoliticaRecoleccion.Evaluar(Aforo, Vaca, (decimal)altura, (decimal)temperatura, antibiotico);
        Assert.Equal(EstadoRecoleccion.NoRecolectada, r.Estado);
        Assert.Equal(esperado, r.Motivo);
    }

    [Fact]
    public void Un_tipo_de_leche_distinto_cambia_peso_y_precio_sin_tocar_las_reglas()
    {
        var cabra = new TipoLeche("CABRA", 1030, 3000, 0, 4.0m, 6.0m);
        var r = PoliticaRecoleccion.Evaluar(Aforo, cabra, 15.0m, 3.0m, Antibiotico.Negativo);
        Assert.Equal(98L * 1030, r.Gramos);
        Assert.Equal(98L * 3000, r.ValorCop);
    }
}

public class CargaViajeTests
{
    // TTR-412: 6000 L y 6150 kg
    private static CargaViaje Ttr412(long litros) => new(litros, litros * 1032, 6000, 6_150_000, 1032);

    [Fact]
    public void Restante_es_el_menor_entre_capacidad_y_peso()
    {
        var c = Ttr412(5861);
        Assert.Equal(98, c.RestanteLitros);           // por peso: 101.4 kg / 1.032; por litros quedarían 139
        Assert.Equal(6048.6m, c.Kg);
        Assert.Equal(101.4m, c.RestanteKg);
    }

    [Fact]
    public void Restante_nunca_es_negativo()
    {
        var c = Ttr412(5959);
        Assert.Equal(0, c.RestanteLitros);
        Assert.Equal(0.3m, c.RestanteKg);
    }

    [Theory]
    [InlineData(98, true)]
    [InlineData(99, false)]
    public void Cabe_respeta_el_peso_aunque_sobre_capacidad(int litros, bool esperado) =>
        Assert.Equal(esperado, Ttr412(5861).Cabe(litros, litros * 1032L));

    [Fact]
    public void Cabe_respeta_la_capacidad_en_litros_cuando_el_peso_alcanza()
    {
        // Un carrotanque con holgura de peso: capacidad 1000 L, carga útil 2000 kg.
        var c = new CargaViaje(990, 990 * 1032, 1000, 2_000_000, 1032);
        Assert.True(c.Cabe(10, 10 * 1032L));
        Assert.False(c.Cabe(11, 11 * 1032L));
    }

    [Fact]
    public void Incidente_R03_la_v1_aceptaba_610_L_que_excedian_la_carga_util()
    {
        // TUB-209: 20000 L y 20500 kg. Acumulado antes de T-0188: 19370 L.
        var antes = new CargaViaje(19_370, 19_370 * 1032L, 20_000, 20_500_000, 1032);

        Assert.True(19_370 + 610 <= 20_000);        // lo único que validaba la v1
        Assert.False(antes.Cabe(610, 610 * 1032L)); // lo que valida el corte nuevo
        Assert.Equal(494, antes.RestanteLitros);    // la tablet mostraba 630 L
        Assert.Equal(19_864, 20_500_000 / 1032);    // litros reales que admite la carga útil
    }
}
