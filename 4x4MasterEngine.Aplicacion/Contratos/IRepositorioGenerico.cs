using System.Linq.Expressions;

namespace MasterEngine4x4.Aplicacion.Contratos;

/// <summary>
/// PATRÓN REPOSITORY (Contrato Genérico):
/// Define las operaciones estándar de lectura y escritura sobre cualquier entidad persistente.
/// </summary>
public interface IRepositorioGenerico<T> where T : class
{
    Task<T?> ObtenerPorIdAsync(int id);
    Task<IEnumerable<T>> ObtenerTodosAsync();
    Task<IEnumerable<T>> BuscarAsync(Expression<Func<T, bool>> predicado);
    Task AgregarAsync(T entidad);
    void Actualizar(T entidad);
    void Eliminar(T entidad);
    Task<int> GuardarCambiosAsync();
}
