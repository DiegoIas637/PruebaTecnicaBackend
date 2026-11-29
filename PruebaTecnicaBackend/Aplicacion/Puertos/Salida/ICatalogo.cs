using PruebaTecnicaBackend.Dominio.Modelo;

namespace PruebaTecnicaBackend.Aplicacion.Puertos.Salida;

public interface ICatalogo
{
    TipoLeche ObtenerTipoLeche(string codigo);

    Tanque? BuscarTanque(string ruta, string codigo);
}
