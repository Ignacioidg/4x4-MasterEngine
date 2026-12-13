using MasterEngine4x4.Aplicacion.ModelosDatos;
using MasterEngine4x4.Dominio.Entidades;

namespace MasterEngine4x4.Aplicacion.Patrones.Fabricas;

/// <summary>
/// PATRÓN FACTORY METHOD (GoF Creacional):
/// Centraliza la creación consistente de un vehículo 4x4 garantizando que siempre nazca
/// con sus componentes críticos de monitoreo de desgaste inicializados correctamente.
/// </summary>
public static class FabricaVehiculo4x4
{
    public static Vehiculo CrearVehiculoConMonitoreoBase(CrearVehiculoDto dto)
    {
        return new Vehiculo
        {
            Marca = dto.Marca.Trim(),
            Modelo = dto.Modelo.Trim(),
            Anio = dto.Anio,
            Patente = dto.Patente.Trim().ToUpperInvariant(),
            TrimId = dto.TrimId.Trim(),
            KilometrajeInicial = dto.KilometrajeInicial,
            KilometrajeActual = dto.KilometrajeInicial,
            ComponentesDesgaste = CrearComponentesDesgastePorDefecto()
        };
    }

    public static List<ComponenteDesgaste> CrearComponentesDesgastePorDefecto()
    {
        return new List<ComponenteDesgaste>
        {
            new()
            {
                Nombre = "Suspension y Amortiguadores",
                VidaUtilKmEquivalentes = 80000,
                DesgasteAcumulado = 0,
                KilometrosSeverosAcumulados = 0
            },
            new()
            {
                Nombre = "Neumaticos Todoterreno",
                VidaUtilKmEquivalentes = 60000,
                DesgasteAcumulado = 0,
                KilometrosSeverosAcumulados = 0
            },
            new()
            {
                Nombre = "Pastillas y Discos de Freno",
                VidaUtilKmEquivalentes = 40000,
                DesgasteAcumulado = 0,
                KilometrosSeverosAcumulados = 0
            }
        };
    }
}
