using MasterEngine4x4.Dominio.Entidades;
using MasterEngine4x4.Dominio.Enumeraciones;
using MasterEngine4x4.Dominio.Patrones;

namespace MasterEngine4x4.Aplicacion.Patrones.EstrategiasCompatibilidad;

/// <summary>
/// Estrategia concreta para reglas de tipo REQUISITO:
/// Verifica que si el accesorio origen está equipado, su componente destino obligatorio también lo esté.
/// </summary>
public class EstrategiaRequisito : IEstrategiaReglaCompatibilidad
{
    public TipoRegla TipoSoportado => TipoRegla.Requisito;

    public ResultadoOperacion EvaluarRegla(
        Accesorio accesorioEvaluado,
        ReglaCompatibilidad regla,
        HashSet<int> idsAccesoriosPropuestos)
    {
        if (regla.ComponenteOrigenId == accesorioEvaluado.Id && !idsAccesoriosPropuestos.Contains(regla.ComponenteDestinoId))
        {
            var nombreDestino = regla.ComponenteDestino?.Nombre ?? $"Accesorio ID {regla.ComponenteDestinoId}";
            return ResultadoOperacion.Fallo($"El accesorio '{accesorioEvaluado.Nombre}' requiere que esté instalado '{nombreDestino}'.");
        }

        return ResultadoOperacion.Exito();
    }
}
