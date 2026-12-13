using MasterEngine4x4.Dominio.Entidades;

namespace MasterEngine4x4.Aplicacion.Contratos;

public interface IRepositorioVehiculos : IRepositorioGenerico<Vehiculo>
{
    Task<Vehiculo?> ObtenerConDetallesCompletosAsync(int id);
    Task<IEnumerable<Vehiculo>> ObtenerTodosConAccesoriosAsync();
}

public interface IRepositorioAccesorios : IRepositorioGenerico<Accesorio>
{
    Task<IEnumerable<Accesorio>> ObtenerConReglasPorIdsAsync(IEnumerable<int> ids);
}

public interface IRepositorioReglasCompatibilidad : IRepositorioGenerico<ReglaCompatibilidad>
{
    Task<IEnumerable<ReglaCompatibilidad>> ObtenerTodasConAccesoriosAsync();
}
