using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Aplicacion.Patrones.EstrategiasCompatibilidad;
using MasterEngine4x4.Dominio.Entidades;
using MasterEngine4x4.Dominio.Enumeraciones;
using MasterEngine4x4.Dominio.Patrones;

namespace MasterEngine4x4.Aplicacion.Servicios;

/// <summary>
/// Contexto del Patrón Strategy:
/// Orquesta la validación mecánica delegando cada tipo de regla a su estrategia concreta
/// (EstrategiaRequisito / EstrategiaIncompatibilidad) y retorna un ResultadoOperacion.
/// </summary>
public class MotorReglasCompatibilidad : IMotorReglasCompatibilidad
{
    private readonly Dictionary<TipoRegla, IEstrategiaReglaCompatibilidad> _estrategias;

    public MotorReglasCompatibilidad(IEnumerable<IEstrategiaReglaCompatibilidad>? estrategias = null)
    {
        var lista = estrategias?.ToList();
        if (lista == null || lista.Count == 0)
        {
            lista = new List<IEstrategiaReglaCompatibilidad>
            {
                new EstrategiaRequisito(),
                new EstrategiaIncompatibilidad()
            };
        }

        _estrategias = lista.ToDictionary(e => e.TipoSoportado);
    }

    public ResultadoOperacion ValidarCompatibilidadAccesorios(IEnumerable<Accesorio> accesoriosPropuestos)
    {
        var conjuntoPropuesto = accesoriosPropuestos.ToList();
        var idsPropuestos = conjuntoPropuesto.Select(a => a.Id).ToHashSet();

        foreach (var accesorio in conjuntoPropuesto)
        {
            var reglasAsociadas = Enumerable.Empty<ReglaCompatibilidad>();

            if (accesorio.ReglasComoOrigen != null)
                reglasAsociadas = reglasAsociadas.Concat(accesorio.ReglasComoOrigen);

            if (accesorio.ReglasComoDestino != null)
                reglasAsociadas = reglasAsociadas.Concat(accesorio.ReglasComoDestino);

            foreach (var regla in reglasAsociadas)
            {
                if (_estrategias.TryGetValue(regla.Tipo, out var estrategia))
                {
                    var resultado = estrategia.EvaluarRegla(accesorio, regla, idsPropuestos);
                    if (!resultado.EsExitoso)
                    {
                        return resultado;
                    }
                }
            }
        }

        return ResultadoOperacion.Exito();
    }
}
