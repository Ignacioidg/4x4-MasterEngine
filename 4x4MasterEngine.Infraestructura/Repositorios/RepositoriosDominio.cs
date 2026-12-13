using Microsoft.EntityFrameworkCore;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Dominio.Entidades;
using MasterEngine4x4.Infraestructura.Persistencia;

namespace MasterEngine4x4.Infraestructura.Repositorios;

public class RepositorioVehiculos : RepositorioGenerico<Vehiculo>, IRepositorioVehiculos
{
    public RepositorioVehiculos(ContextoBaseDatos contexto) : base(contexto) { }

    public async Task<Vehiculo?> ObtenerConDetallesCompletosAsync(int id)
    {
        return await _contexto.Vehiculos
            .AsNoTracking()
            .Include(v => v.AccesoriosEquipados)
            .Include(v => v.ComponentesDesgaste)
            .Include(v => v.Trayectos)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<IEnumerable<Vehiculo>> ObtenerTodosConAccesoriosAsync()
    {
        return await _contexto.Vehiculos
            .AsNoTracking()
            .Include(v => v.AccesoriosEquipados)
            .ToListAsync();
    }
}

public class RepositorioAccesorios : RepositorioGenerico<Accesorio>, IRepositorioAccesorios
{
    public RepositorioAccesorios(ContextoBaseDatos contexto) : base(contexto) { }

    public async Task<IEnumerable<Accesorio>> ObtenerConReglasPorIdsAsync(IEnumerable<int> ids)
    {
        var listaIds = ids.ToList();
        return await _contexto.Accesorios
            .Include(a => a.ReglasComoOrigen)
                .ThenInclude(r => r.ComponenteDestino)
            .Include(a => a.ReglasComoDestino)
                .ThenInclude(r => r.ComponenteOrigen)
            .Where(a => listaIds.Contains(a.Id))
            .ToListAsync();
    }
}

public class RepositorioReglasCompatibilidad : RepositorioGenerico<ReglaCompatibilidad>, IRepositorioReglasCompatibilidad
{
    public RepositorioReglasCompatibilidad(ContextoBaseDatos contexto) : base(contexto) { }

    public async Task<IEnumerable<ReglaCompatibilidad>> ObtenerTodasConAccesoriosAsync()
    {
        return await _contexto.ReglasCompatibilidad
            .AsNoTracking()
            .Include(r => r.ComponenteOrigen)
            .Include(r => r.ComponenteDestino)
            .ToListAsync();
    }
}
