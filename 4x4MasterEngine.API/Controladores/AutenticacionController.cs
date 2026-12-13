using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MasterEngine4x4.API.SeguridadWeb;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Aplicacion.ModelosDatos;
using MasterEngine4x4.Infraestructura.Seguridad;

namespace MasterEngine4x4.API.Controladores;

[ApiController]
[Route("api/auth")]
[Route("api/autenticacion")]
public class AutenticacionController : ControllerBase
{
    private readonly IServicioAutenticacion _servicioAutenticacion;
    private readonly IUsuarioActual _usuarioActual;

    public AutenticacionController(
        IServicioAutenticacion servicioAutenticacion,
        IUsuarioActual usuarioActual)
    {
        _servicioAutenticacion = servicioAutenticacion;
        _usuarioActual = usuarioActual;
    }

    [HttpPost("login")]
    [EnableRateLimiting("politica_autenticacion")]
    public async Task<IActionResult> IniciarSesion([FromBody] SolicitudInicioSesionDto solicitud)
    {
        var resultado = await _servicioAutenticacion.IniciarSesionAsync(solicitud, _usuarioActual.DireccionIp);
        if (!resultado.EsExitoso)
            return Unauthorized(new { Message = resultado.MensajeError });

        return Ok(resultado.Datos);
    }

    [HttpPost("register")]
    [EnableRateLimiting("politica_autenticacion")]
    public async Task<IActionResult> RegistrarUsuario([FromBody] SolicitudRegistroUsuarioDto solicitud)
    {
        var resultado = await _servicioAutenticacion.RegistrarUsuarioAsync(solicitud, _usuarioActual.DireccionIp);
        if (!resultado.EsExitoso)
            return BadRequest(new { Message = resultado.MensajeError });

        return Ok(resultado.Datos);
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> RenovarToken([FromBody] SolicitudRenovarTokenDto solicitud)
    {
        var resultado = await _servicioAutenticacion.RenovarTokenAccesoAsync(solicitud.RefreshToken, _usuarioActual.DireccionIp);
        if (!resultado.EsExitoso)
            return Unauthorized(new { Message = resultado.MensajeError });

        return Ok(resultado.Datos);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> CerrarSesion([FromBody] SolicitudCerrarSesionDto? solicitud)
    {
        await _servicioAutenticacion.CerrarSesionAsync(
            _usuarioActual.NombreUsuario,
            _usuarioActual.JtiActual,
            _usuarioActual.ExpiracionTokenActualUtc,
            solicitud?.RefreshToken,
            _usuarioActual.DireccionIp);

        return Ok(new { Message = "Sesión cerrada y token revocado en el servidor." });
    }

    [Authorize]
    [HttpPost("cambiar-contrasena")]
    public async Task<IActionResult> CambiarContrasena([FromBody] SolicitudCambiarContrasenaDto solicitud)
    {
        var resultado = await _servicioAutenticacion.CambiarContrasenaAsync(
            _usuarioActual.NombreUsuario,
            solicitud,
            _usuarioActual.JtiActual,
            _usuarioActual.ExpiracionTokenActualUtc,
            _usuarioActual.DireccionIp);

        if (!resultado.EsExitoso)
            return BadRequest(new { Message = resultado.MensajeError });

        return Ok(new { Message = "Contraseña actualizada con éxito. Por seguridad, inicie sesión nuevamente." });
    }

    [HttpPost("solicitar-recuperacion")]
    [EnableRateLimiting("politica_autenticacion")]
    public async Task<IActionResult> SolicitarRecuperacionContrasena([FromBody] SolicitudRecuperacionClaveDto solicitud)
    {
        var resultado = await _servicioAutenticacion.SolicitarCodigoRecuperacionAsync(
            solicitud.UsernameOEmail,
            _usuarioActual.DireccionIp);

        if (!resultado.EsExitoso)
            return BadRequest(new { Message = resultado.MensajeError });

        return Ok(new
        {
            Message = "Código de recuperación generado (válido por 15 minutos).",
            CodigoDemo = resultado.Datos
        });
    }

    [HttpPost("confirmar-recuperacion")]
    [EnableRateLimiting("politica_autenticacion")]
    public async Task<IActionResult> ConfirmarRecuperacionContrasena([FromBody] ConfirmarRecuperacionClaveDto solicitud)
    {
        var resultado = await _servicioAutenticacion.ConfirmarRecuperacionContrasenaAsync(solicitud, _usuarioActual.DireccionIp);
        if (!resultado.EsExitoso)
            return BadRequest(new { Message = resultado.MensajeError });

        return Ok(new { Message = "Contraseña restablecida con éxito. Ya puede iniciar sesión." });
    }

    [Authorize]
    [HttpGet("mi-perfil")]
    public IActionResult ObtenerMiPerfil()
    {
        var permisos = User.Claims
            .Where(c => c.Type == GeneradorTokenJwt.TipoClaimPermiso)
            .Select(c => c.Value)
            .Distinct()
            .OrderBy(p => p)
            .ToList();

        return Ok(new
        {
            Username = _usuarioActual.NombreUsuario,
            Permisos = permisos
        });
    }
}
