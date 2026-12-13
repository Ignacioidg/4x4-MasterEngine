using Microsoft.EntityFrameworkCore;
using Xunit;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Aplicacion.Servicios;
using MasterEngine4x4.Dominio.Seguridad;
using MasterEngine4x4.Infraestructura.Persistencia;
using MasterEngine4x4.Infraestructura.Seguridad;

namespace MasterEngine4x4.Pruebas;

public class PruebasSeguridad
{
    [Fact]
    public void EncriptarContrasena_ConPbkdf2_GeneraSaltAleatorioYVerificaCorrectamente()
    {
        var encriptador = new EncriptadorContrasenaPbkdf2();

        var hash1 = encriptador.EncriptarContrasena("Admin123!");
        var hash2 = encriptador.EncriptarContrasena("Admin123!");

        Assert.StartsWith("v1$PBKDF2-SHA256$100000$", hash1);
        Assert.NotEqual(hash1, hash2); // Misma contraseña produce distinto hash por el Salt aleatorio
        Assert.True(encriptador.VerificarContrasena("Admin123!", hash1));
        Assert.True(encriptador.VerificarContrasena("Admin123!", hash2));
        Assert.False(encriptador.VerificarContrasena("ClaveIncorrecta1!", hash1));
    }

    [Theory]
    [InlineData("corta1!", false)]        // Menos de 8 caracteres
    [InlineData("sinmayuscula1!", false)] // Falta mayúscula
    [InlineData("SINMINUSCULA1!", false)] // Falta minúscula
    [InlineData("SinNumero!", false)]     // Falta dígito
    [InlineData("SinSimbolo123", false)]  // Falta símbolo especial
    [InlineData("Segura2026!", true)]     // Cumple política OWASP
    public void ValidarFortalezaContrasena_EvaluaReglasOwaspCorrectamente(string contrasena, bool debeSerValida)
    {
        var validador = new ValidadorPoliticaContrasena();

        var resultado = validador.ValidarFortalezaContrasena(contrasena);

        Assert.Equal(debeSerValida, resultado.EsExitoso);
    }

    [Fact]
    public void PatronCompositePermisos_ResuelveHerenciaRecursivaYPrevieneCiclos()
    {
        var permGaraje = new PermisoSimple { Codigo = CatalogoPermisos.GarajeVer, Nombre = "Ver Garaje" };
        var permAuditoria = new PermisoSimple { Codigo = CatalogoPermisos.AuditoriaVer, Nombre = "Ver Auditoría" };

        var grupoUsuario = new GrupoPermisos { Codigo = "ROL_USUARIO", Nombre = "Usuario" };
        grupoUsuario.AgregarPermiso(permGaraje);

        var grupoAdmin = new GrupoPermisos { Codigo = "ROL_ADMINISTRADOR", Nombre = "Administrador" };
        grupoAdmin.AgregarSubgrupo(grupoUsuario);
        grupoAdmin.AgregarPermiso(permAuditoria);

        // Simulamos un ciclo malicioso (Usuario apunta a Admin) para verificar protección anti-loop infinito
        grupoUsuario.AgregarSubgrupo(grupoAdmin);

        var usuario = new Usuario { NombreUsuario = "admin" };
        usuario.GruposPermisos.Add(grupoAdmin);

        Assert.True(usuario.TienePermiso(CatalogoPermisos.GarajeVer));     // Heredado del subgrupo
        Assert.True(usuario.TienePermiso(CatalogoPermisos.AuditoriaVer));  // Directo del grupo Admin
        Assert.False(usuario.TienePermiso(CatalogoPermisos.TiendaConsultar));
        Assert.Equal(2, usuario.ObtenerPermisosEfectivos().Count);
    }

    [Fact]
    public void ProteccionFuerzaBruta_BloqueaCuentaTrasCincoIntentosFallidosYPermiteDesbloqueo()
    {
        var usuario = new Usuario { NombreUsuario = "piloto4x4" };
        var ahora = DateTime.UtcNow;

        for (int i = 1; i < Usuario.MaximoIntentosFallidos; i++)
        {
            bool bloqueado = usuario.RegistrarIntentoFallido(ahora);
            Assert.False(bloqueado);
            Assert.False(usuario.EstaBloqueado(ahora));
        }

        // Quinto intento fallido bloquea la cuenta
        bool seBloqueo = usuario.RegistrarIntentoFallido(ahora);
        Assert.True(seBloqueo);
        Assert.True(usuario.EstaBloqueado(ahora));
        Assert.NotNull(usuario.BloqueadoHastaUtc);

        // El administrador desbloquea la cuenta
        usuario.DesbloquearCuenta();
        Assert.False(usuario.EstaBloqueado(ahora));
        Assert.Equal(0, usuario.IntentosFallidos);
    }

    [Fact]
    public void ModeloEfCore_ContextoBaseDatos_CompilaSinErroresDeClavesNiRelaciones()
    {
        var opciones = new DbContextOptionsBuilder<ContextoBaseDatos>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=TestModelValidation")
            .Options;

        using var contexto = new ContextoBaseDatos(opciones, new UsuarioActualPrueba());
        var modelo = contexto.Model;
        var tablaJerarquia = modelo.FindEntityType("GruposPermisosJerarquia");

        Assert.NotNull(tablaJerarquia);
        Assert.NotNull(tablaJerarquia.FindPrimaryKey());
    }

    [Fact]
    public void GrupoPermisosPersonalizado_HeredaPermisosDeSubgrupoYSeMarcaNoDeSistema()
    {
        var permGaraje = new PermisoSimple { Codigo = CatalogoPermisos.GarajeVer, Nombre = "Ver Garaje" };
        var permService = new PermisoSimple { Codigo = CatalogoPermisos.MantenimientoRegistrar, Nombre = "Registrar Service" };

        var grupoBase = new GrupoPermisos { Codigo = "ROL_USUARIO", Nombre = "Usuario", EsRolSistema = true };
        grupoBase.AgregarPermiso(permGaraje);

        var grupoMecanico = new GrupoPermisos { Codigo = "ROL_MECANICO", Nombre = "Mecánico", EsRolSistema = false };
        grupoMecanico.AgregarSubgrupo(grupoBase);
        grupoMecanico.AgregarPermiso(permService);

        Assert.False(grupoMecanico.EsRolSistema);
        Assert.True(grupoMecanico.TienePermiso(CatalogoPermisos.GarajeVer));
        Assert.True(grupoMecanico.TienePermiso(CatalogoPermisos.MantenimientoRegistrar));
    }

    private class UsuarioActualPrueba : IUsuarioActual
    {
        public int? UsuarioId => 1;
        public string NombreUsuario => "test";
        public string DireccionIp => "127.0.0.1";
        public string? JtiActual => null;
        public DateTime? ExpiracionTokenActualUtc => null;
    }
}
