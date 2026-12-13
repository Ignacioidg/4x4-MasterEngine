using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Dominio.Entidades;

namespace MasterEngine4x4.Aplicacion.Servicios;

public class ServicioPresupuesto : IServicioPresupuesto
{
    public decimal CalcularPresupuestoTotal(IEnumerable<Accesorio> accesorios)
    {
        return accesorios?.Sum(a => a.Precio) ?? 0m;
    }
}
