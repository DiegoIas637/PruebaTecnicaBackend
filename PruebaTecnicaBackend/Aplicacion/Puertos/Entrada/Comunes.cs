namespace PruebaTecnicaBackend.Aplicacion.Puertos.Entrada;

public sealed record UsuarioSesion(string Nombre, string Rol, string Ruta);

public static class Roles
{
    public const string Recolector = "RECOLECTOR";
    public const string CoordinadorAcopio = "COORDINADOR_ACOPIO";
}

public sealed record ErrorCampo(string Campo, string Mensaje);
