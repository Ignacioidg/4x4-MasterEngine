using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Dominio.Entidades;
using MasterEngine4x4.Dominio.Enumeraciones;

namespace MasterEngine4x4.Aplicacion.Servicios;

public class ServicioSeguimientoMantenimiento : IServicioSeguimientoMantenimiento
{
    public double ObtenerCoeficienteSeveridad(TipoSuelo suelo)
    {
        return suelo switch
        {
            TipoSuelo.Asfalto => 1.0,
            TipoSuelo.Arena => 1.5,
            TipoSuelo.Barro => 2.0,
            TipoSuelo.Piedra => 2.5,
            _ => 1.0
        };
    }

    public void RegistrarTrayectoYCalcularDesgaste(Vehiculo vehiculo, double kilometros, TipoSuelo suelo)
    {
        if (vehiculo == null) throw new ArgumentNullException(nameof(vehiculo));

        double coeficiente = ObtenerCoeficienteSeveridad(suelo);
        double kilometrosEquivalentes = kilometros * coeficiente;

        vehiculo.KilometrajeActual += kilometros;

        foreach (var componente in vehiculo.ComponentesDesgaste)
        {
            componente.AplicarDesgaste(kilometrosEquivalentes);
        }

        vehiculo.Trayectos.Add(new Trayecto
        {
            VehiculoId = vehiculo.Id,
            Kilometros = kilometros,
            Suelo = suelo,
            Fecha = DateTime.UtcNow
        });
    }

    public void RevertirTrayectoYDesgaste(Vehiculo vehiculo, Trayecto trayecto)
    {
        if (vehiculo == null) throw new ArgumentNullException(nameof(vehiculo));
        if (trayecto == null) throw new ArgumentNullException(nameof(trayecto));

        double coeficiente = ObtenerCoeficienteSeveridad(trayecto.Suelo);
        double kilometrosEquivalentes = trayecto.Kilometros * coeficiente;

        vehiculo.KilometrajeActual = Math.Max(vehiculo.KilometrajeInicial, vehiculo.KilometrajeActual - trayecto.Kilometros);

        foreach (var componente in vehiculo.ComponentesDesgaste)
        {
            componente.RevertirDesgaste(kilometrosEquivalentes);
        }
    }
}
