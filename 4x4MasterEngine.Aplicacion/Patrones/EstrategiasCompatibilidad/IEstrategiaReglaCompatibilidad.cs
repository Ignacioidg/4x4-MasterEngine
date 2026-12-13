using MasterEngine4x4.Dominio.Entidades;
using MasterEngine4x4.Dominio.Enumeraciones;
using MasterEngine4x4.Dominio.Patrones;

namespace MasterEngine4x4.Aplicacion.Patrones.EstrategiasCompatibilidad;

/// <summary>
/// PATRÓN STRATEGY (GoF Comportamiento):
/// Define el contrato para evaluar una regla de compatibilidad mecánica específica.
/// Permite agregar nuevos tipos de reglas (ej. límite de peso, potencia eléctrica) sin modificar el motor.
/// </summary>
public interface IEstrategiaReglaCompatibilidad
{
    TipoRegla TipoSoportado { get; }

    ResultadoOperacion EvaluarRegla(
        Accesorio accesorioEvaluado,
        ReglaCompatibilidad regla,
        HashSet<int> idsAccesoriosPropuestos);
}
