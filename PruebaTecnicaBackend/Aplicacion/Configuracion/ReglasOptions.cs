namespace PruebaTecnicaBackend.Aplicacion.Configuracion;

public sealed class ReglasOptions
{
    public const string Seccion = "Reglas";

    public int VigenciaMedicionMinutos { get; set; } = 20;

    public int ToleranciaRelojSegundos { get; set; } = 0;

    public int TamanoMaximoPagina { get; set; } = 50;

    public decimal TemperaturaMinimaC { get; set; } = -5.0m;

    public decimal TemperaturaMaximaC { get; set; } = 40.0m;
}
