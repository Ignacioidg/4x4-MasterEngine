using MasterEngine4x4.Aplicacion.ModelosDatos;
using MasterEngine4x4.Dominio.Patrones;
using MasterEngine4x4.Dominio.Seguridad;

namespace MasterEngine4x4.Aplicacion.Contratos;

public interface IEncriptadorContrasena
{
    string EncriptarContrasena(string contrasenaPlana);
    bool VerificarContrasena(string contrasenaPlana, string hashAlmacenado);
    string CalcularHashSha256(string texto);
}

public interface IValidadorPoliticaContrasena
{
    ResultadoOperacion ValidarFortalezaContrasena(string contrasena);
}

public interface IGeneradorTokenJwt
{
    (string Token, string Jti, DateTime ExpiraEnUtc) GenerarTokenAcceso(Usuario usuario);
    string GenerarTokenRefrescoAleatorio();
    string GenerarCodigoRecuperacionNumerico();
}

public interface IUsuarioActual
{
    int? UsuarioId { get; }
    string NombreUsuario { get; }
    string DireccionIp { get; }
    string? JtiActual { get; }
    DateTime? ExpiracionTokenActualUtc { get; }
}

public interface IServicioAutenticacion
{
    Task<ResultadoOperacion<RespuestaAutenticacionDto>> IniciarSesionAsync(SolicitudInicioSesionDto solicitud, string direccionIp);
    Task<ResultadoOperacion<RespuestaAutenticacionDto>> RegistrarUsuarioAsync(SolicitudRegistroUsuarioDto solicitud, string direccionIp);
    Task<ResultadoOperacion<RespuestaAutenticacionDto>> RenovarTokenAccesoAsync(string refreshTokenPlano, string direccionIp);
    Task<ResultadoOperacion> CerrarSesionAsync(string nombreUsuario, string? jtiActual, DateTime? expiracionTokenUtc, string? refreshTokenPlano, string direccionIp);
    Task<ResultadoOperacion> CambiarContrasenaAsync(string nombreUsuario, SolicitudCambiarContrasenaDto solicitud, string? jtiActual, DateTime? expiracionTokenUtc, string direccionIp);
    Task<ResultadoOperacion<string>> SolicitarCodigoRecuperacionAsync(string usernameOEmail, string direccionIp);
    Task<ResultadoOperacion> ConfirmarRecuperacionContrasenaAsync(ConfirmarRecuperacionClaveDto solicitud, string direccionIp);
    Task<bool> EstaTokenRevocadoAsync(string jti);
}

public interface IServicioGestionSeguridad
{
    Task<List<UsuarioSeguridadDto>> ListarUsuariosConPermisosAsync();
    Task<ResultadoOperacion> CambiarEstadoUsuarioAsync(int usuarioId, bool activo, string adminEjecutor, string direccionIp);
    Task<ResultadoOperacion> DesbloquearUsuarioAsync(int usuarioId, string adminEjecutor, string direccionIp);
    Task<ResultadoOperacion> CambiarGrupoDeUsuarioAsync(int usuarioId, string codigoGrupo, string adminEjecutor, string direccionIp);
    Task<ResultadoOperacion> ResetearContrasenaPorAdminAsync(int usuarioId, string nuevaContrasena, string adminEjecutor, string direccionIp);
    Task<List<GrupoPermisosDto>> ListarGruposYPermisosAsync();
    Task<List<PermisoDto>> ListarCatalogoPermisosAsync();
    Task<ResultadoOperacion> ActualizarPermisosDeGrupoAsync(int grupoId, List<string> codigosPermisos, string adminEjecutor, string direccionIp);
    Task<ResultadoOperacion<GrupoPermisosDto>> CrearGrupoPermisosAsync(CrearGrupoPermisosDto dto, string adminEjecutor, string direccionIp);
    Task<ResultadoOperacion> EliminarGrupoPermisosAsync(int grupoId, string adminEjecutor, string direccionIp);
    Task<ResultadoOperacion> EditarDatosUsuarioAsync(int usuarioId, EditarUsuarioDto dto, string adminEjecutor, string direccionIp);
}

public interface IServicioResguardo
{
    List<BackupInfoDto> ListarBackups();
    Task<ResultadoOperacion<BackupInfoDto>> GenerarBackupAsync(string nombre, string adminEjecutor, string direccionIp);
    Task<ResultadoOperacion> RestaurarBackupAsync(string archivo, string adminEjecutor, string direccionIp);
}
