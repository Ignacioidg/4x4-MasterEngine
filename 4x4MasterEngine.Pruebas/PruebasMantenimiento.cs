using Xunit;
using MasterEngine4x4.Aplicacion.Servicios;
using MasterEngine4x4.Dominio.Entidades;
using MasterEngine4x4.Dominio.Enumeraciones;

namespace MasterEngine4x4.Pruebas;

public class PruebasMantenimiento
{
    private readonly ServicioSeguimientoMantenimiento _servicioMantenimiento;

    public PruebasMantenimiento()
    {
        _servicioMantenimiento = new ServicioSeguimientoMantenimiento();
    }

    [Theory]
    [InlineData(TipoSuelo.Asfalto, 1.0)]
    [InlineData(TipoSuelo.Arena, 1.5)]
    [InlineData(TipoSuelo.Barro, 2.0)]
    [InlineData(TipoSuelo.Piedra, 2.5)]
    public void ObtenerCoeficienteSeveridad_RetornaMultiplicadorCorrecto(TipoSuelo suelo, double esperado)
    {
        var coeficiente = _servicioMantenimiento.ObtenerCoeficienteSeveridad(suelo);
        Assert.Equal(esperado, coeficiente);
    }

    [Fact]
    public void RegistrarTrayectoYCalcularDesgaste_ActualizaOdometroYDesgastePonderado()
    {
        var vehiculo = new Vehiculo
        {
            Id = 1,
            Marca = "Jeep",
            KilometrajeInicial = 1000,
            KilometrajeActual = 1000,
            ComponentesDesgaste = new List<ComponenteDesgaste>
            {
                new() { Nombre = "Neumaticos", VidaUtilKmEquivalentes = 50000, DesgasteAcumulado = 0, KilometrosSeverosAcumulados = 0 }
            }
        };

        _servicioMantenimiento.RegistrarTrayectoYCalcularDesgaste(vehiculo, 100.0, TipoSuelo.Barro);

        var componente = vehiculo.ComponentesDesgaste.First();
        Assert.Equal(1100.0, vehiculo.KilometrajeActual);
        Assert.Equal(200.0, componente.KilometrosSeverosAcumulados);
        Assert.Equal(0.4, componente.DesgasteAcumulado);
        Assert.Single(vehiculo.Trayectos);
    }
}
