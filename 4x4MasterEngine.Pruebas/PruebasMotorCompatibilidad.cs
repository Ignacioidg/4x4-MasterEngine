using Xunit;
using MasterEngine4x4.Aplicacion.Servicios;
using MasterEngine4x4.Dominio.Entidades;
using MasterEngine4x4.Dominio.Enumeraciones;

namespace MasterEngine4x4.Pruebas;

public class PruebasMotorCompatibilidad
{
    private readonly MotorReglasCompatibilidad _motor;

    public PruebasMotorCompatibilidad()
    {
        _motor = new MotorReglasCompatibilidad();
    }

    [Fact]
    public void ValidarCompatibilidadAccesorios_CuandoFaltaRequisito_RetornaFallo()
    {
        var neum37 = new Accesorio { Id = 1, Nombre = "Neumatico 37", Categoria = "Neumatico" };
        var susp4 = new Accesorio { Id = 2, Nombre = "Suspension 4", Categoria = "Suspension" };

        var regla = new ReglaCompatibilidad
        {
            Id = 1,
            ComponenteOrigenId = neum37.Id,
            ComponenteOrigen = neum37,
            ComponenteDestinoId = susp4.Id,
            ComponenteDestino = susp4,
            Tipo = TipoRegla.Requisito
        };

        neum37.ReglasComoOrigen.Add(regla);
        susp4.ReglasComoDestino.Add(regla);

        var resultado = _motor.ValidarCompatibilidadAccesorios(new[] { neum37 });

        Assert.False(resultado.EsExitoso);
        Assert.Contains("requiere", resultado.MensajeError);
    }

    [Fact]
    public void ValidarCompatibilidadAccesorios_CuandoHayIncompatibilidad_RetornaFallo()
    {
        var neum37 = new Accesorio { Id = 1, Nombre = "Neumatico 37", Categoria = "Neumatico" };
        var susp2 = new Accesorio { Id = 4, Nombre = "Suspension 2", Categoria = "Suspension" };

        var regla = new ReglaCompatibilidad
        {
            Id = 2,
            ComponenteOrigenId = neum37.Id,
            ComponenteOrigen = neum37,
            ComponenteDestinoId = susp2.Id,
            ComponenteDestino = susp2,
            Tipo = TipoRegla.Incompatibilidad
        };

        neum37.ReglasComoOrigen.Add(regla);
        susp2.ReglasComoDestino.Add(regla);

        var resultado = _motor.ValidarCompatibilidadAccesorios(new[] { neum37, susp2 });

        Assert.False(resultado.EsExitoso);
        Assert.Contains("no es compatible", resultado.MensajeError);
    }

    [Fact]
    public void ValidarCompatibilidadAccesorios_CuandoConfiguracionEsValida_RetornaExito()
    {
        var neum37 = new Accesorio { Id = 1, Nombre = "Neumatico 37", Categoria = "Neumatico" };
        var susp4 = new Accesorio { Id = 2, Nombre = "Suspension 4", Categoria = "Suspension" };

        var regla = new ReglaCompatibilidad
        {
            Id = 1,
            ComponenteOrigenId = neum37.Id,
            ComponenteOrigen = neum37,
            ComponenteDestinoId = susp4.Id,
            ComponenteDestino = susp4,
            Tipo = TipoRegla.Requisito
        };

        neum37.ReglasComoOrigen.Add(regla);
        susp4.ReglasComoDestino.Add(regla);

        var resultado = _motor.ValidarCompatibilidadAccesorios(new[] { neum37, susp4 });

        Assert.True(resultado.EsExitoso);
        Assert.Empty(resultado.MensajeError);
    }
}
