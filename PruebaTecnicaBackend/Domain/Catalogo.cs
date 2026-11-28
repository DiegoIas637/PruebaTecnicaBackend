namespace PruebaTecnicaBackend.Domain;

public sealed record Tanque(string Codigo, string Ruta, string Finca, string Cedula, TablaAforo Aforo)
{
    /// <summary>"XXXX" + últimos 4 dígitos. La cédula completa nunca sale del catálogo.</summary>
    public string CedulaEnmascarada =>
        "XXXX" + (Cedula.Length <= 4 ? Cedula : Cedula[^4..]);
}

public sealed record Carrotanque(string Placa, int CapacidadLitros, int CargaUtilKg)
{
    public long CargaUtilGramos => (long)CargaUtilKg * 1000;
}
