using MasterEngine4x4.Dominio.Entidades;
using MasterEngine4x4.Dominio.Enumeraciones;
using MasterEngine4x4.Dominio.Patrones;

namespace MasterEngine4x4.Aplicacion.Patrones.EstrategiasCompatibilidad;

/// <summary>
/// Estrategia concreta para reglas de tipo INCOMPATIBILIDAD (evaluación bidireccional):
/// Bloquea la combinación física cuando dos accesorios mutuamente excluyentes coinciden en la build.
/// </summary>
public class EstrategiaIncompatibilidad : IEstrategiaReglaCompatibilidad
{
    public TipoRegla TipoSoportado => TipoRegla.Incompatibilidad;

    public ResultadoOperacion EvaluarRegla(
        Accesorio accesorioEvaluado,
        ReglaCompatibilidad regla,
        HashSet<int> idsAccesoriosPropuestos)
    {
        if (regla.ComponenteOrigenId == accesorioEvaluado.Id && idsAccesoriosPropuestos.Contains(regla.ComponenteDestinoId))
        {
            var nombreDestino = regla.ComponenteDestino?.Nombre ?? $"Accesorio ID {regla.ComponenteDestinoId}";
            return ResultadoOperacion.Fallo($"El accesorio '{accesorioEvaluado.Nombre}' no es compatible con '{nombreDestino}'.");
        }

        if (regla.ComponenteDestinoId == accesorioEvaluado.Id && idsAccesoriosPropuestos.Contains(regla.ComponenteOrigenId))
        {
            var nombreOrigen = regla.ComponenteOrigen?.Nombre ?? $"Accesorio ID {regla.ComponenteOrigenId}";
            return ResultadoOperacion.Fallo($"El accesorio '{nombreOrigen}' no es compatible con '{accesorioEvaluado.Nombre}'.");
        }

        return ResultadoOperacion.Exito();
    }
}
