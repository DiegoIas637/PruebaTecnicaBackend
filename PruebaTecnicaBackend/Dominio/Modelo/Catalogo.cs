namespace PruebaTecnicaBackend.Dominio.Modelo;

public sealed record Tanque(string Codigo, string Ruta, string Finca, string Cedula, TablaAforo Aforo)
{
    public string CedulaEnmascarada =>
        "XXXX" + (Cedula.Length <= 4 ? Cedula : Cedula[^4..]);
}

public sealed record Carrotanque(string Placa, int CapacidadLitros, int CargaUtilKg)
{
    public long CargaUtilGramos => (long)CargaUtilKg * 1000;
}
