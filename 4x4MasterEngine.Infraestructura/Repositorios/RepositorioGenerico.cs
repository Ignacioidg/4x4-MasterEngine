using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Infraestructura.Persistencia;

namespace MasterEngine4x4.Infraestructura.Repositorios;

/// <summary>
/// PATRÓN REPOSITORY (Implementación Genérica):
/// Encapsula el acceso a Entity Framework Core desacoplando las consultas SQL del resto del sistema.
/// </summary>
public class RepositorioGenerico<T> : IRepositorioGenerico<T> where T : class
{
    protected readonly ContextoBaseDatos _contexto;
    protected readonly DbSet<T> _conjunto;

    public RepositorioGenerico(ContextoBaseDatos contexto)
    {
        _contexto = contexto;
        _conjunto = contexto.Set<T>();
    }

    public async Task<T?> ObtenerPorIdAsync(int id) => await _conjunto.FindAsync(id);

    public async Task<IEnumerable<T>> ObtenerTodosAsync() => await _conjunto.AsNoTracking().ToListAsync();

    public async Task<IEnumerable<T>> BuscarAsync(Expression<Func<T, bool>> predicado)
        => await _conjunto.Where(predicado).ToListAsync();

    public async Task AgregarAsync(T entidad) => await _conjunto.AddAsync(entidad);

    public void Actualizar(T entidad) => _conjunto.Update(entidad);

    public void Eliminar(T entidad) => _conjunto.Remove(entidad);

    public async Task<int> GuardarCambiosAsync() => await _contexto.SaveChangesAsync();
}
