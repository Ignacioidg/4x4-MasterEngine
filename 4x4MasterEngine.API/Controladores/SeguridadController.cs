using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MasterEngine4x4.API.SeguridadWeb;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Aplicacion.ModelosDatos;
using MasterEngine4x4.Dominio.Seguridad;

namespace MasterEngine4x4.API.Controladores;

[ApiController]
[Authorize]
[Route("api/seguridad")]
public class SeguridadController : ControllerBase
{
    private readonly IServicioGestionSeguridad _servicioSeguridad;
    private readonly IServicioResguardo _servicioResguardo;
    private readonly IUsuarioActual _usuarioActual;

    public SeguridadController(
        IServicioGestionSeguridad servicioSeguridad,
        IServicioResguardo servicioResguardo,
        IUsuarioActual usuarioActual)
    {
        _servicioSeguridad = servicioSeguridad;
        _servicioResguardo = servicioResguardo;
        _usuarioActual = usuarioActual;
    }

    [HttpGet("usuarios")]
    [RequierePermiso(CatalogoPermisos.SeguridadGestionarUsuarios)]
    public async Task<IActionResult> ListarUsuarios()
    {
        var usuarios = await _servicioSeguridad.ListarUsuariosConPermisosAsync();
        return Ok(usuarios);
    }

    [HttpPut("usuarios/{usuarioId}/estado")]
    [RequierePermiso(CatalogoPermisos.SeguridadGestionarUsuarios)]
    public async Task<IActionResult> CambiarEstadoUsuario(int usuarioId, [FromBody] CambiarEstadoUsuarioDto dto)
    {
        var resultado = await _servicioSeguridad.CambiarEstadoUsuarioAsync(
            usuarioId, dto.Activo, _usuarioActual.NombreUsuario, _usuarioActual.DireccionIp);

        if (!resultado.EsExitoso)
            return BadRequest(new { Message = resultado.MensajeError });

        return Ok(new { Message = dto.Activo ? "Usuario activado con éxito." : "Usuario desactivado y sesiones revocadas." });
    }

    [HttpPost("usuarios/{usuarioId}/desbloquear")]
    [RequierePermiso(CatalogoPermisos.SeguridadGestionarUsuarios)]
    public async Task<IActionResult> DesbloquearUsuario(int usuarioId)
    {
        var resultado = await _servicioSeguridad.DesbloquearUsuarioAsync(
            usuarioId, _usuarioActual.NombreUsuario, _usuarioActual.DireccionIp);

        if (!resultado.EsExitoso)
            return BadRequest(new { Message = resultado.MensajeError });

        return Ok(new { Message = "Cuenta desbloqueada correctamente." });
    }

    [HttpPut("usuarios/{usuarioId}/grupo")]
    [RequierePermiso(CatalogoPermisos.SeguridadGestionarUsuarios)]
    public async Task<IActionResult> CambiarGrupoUsuario(int usuarioId, [FromBody] CambiarGrupoUsuarioDto dto)
    {
        var resultado = await _servicioSeguridad.CambiarGrupoDeUsuarioAsync(
            usuarioId, dto.CodigoGrupo, _usuarioActual.NombreUsuario, _usuarioActual.DireccionIp);

        if (!resultado.EsExitoso)
            return BadRequest(new { Message = resultado.MensajeError });

        return Ok(new { Message = "Rol / Grupo de permisos actualizado con éxito." });
    }

    [HttpPost("usuarios/{usuarioId}/resetear-contrasena")]
    [RequierePermiso(CatalogoPermisos.SeguridadGestionarUsuarios)]
    public async Task<IActionResult> ResetearContrasenaUsuario(int usuarioId, [FromBody] ResetearContrasenaAdminDto dto)
    {
        var resultado = await _servicioSeguridad.ResetearContrasenaPorAdminAsync(
            usuarioId, dto.NuevaContrasena, _usuarioActual.NombreUsuario, _usuarioActual.DireccionIp);

        if (!resultado.EsExitoso)
            return BadRequest(new { Message = resultado.MensajeError });

        return Ok(new { Message = "Contraseña reseteada y sesiones previas revocadas." });
    }

    [HttpGet("grupos")]
    [RequierePermiso(CatalogoPermisos.SeguridadGestionarPermisos)]
    public async Task<IActionResult> ListarGruposYPermisos()
    {
        var grupos = await _servicioSeguridad.ListarGruposYPermisosAsync();
        return Ok(grupos);
    }

    [HttpGet("permisos")]
    [RequierePermiso(CatalogoPermisos.SeguridadGestionarPermisos)]
    public async Task<IActionResult> ListarCatalogoPermisos()
    {
        var permisos = await _servicioSeguridad.ListarCatalogoPermisosAsync();
        return Ok(permisos);
    }

    [HttpPut("grupos/{grupoId}/permisos")]
    [RequierePermiso(CatalogoPermisos.SeguridadGestionarPermisos)]
    public async Task<IActionResult> ActualizarPermisosDeGrupo(int grupoId, [FromBody] ActualizarPermisosGrupoDto dto)
    {
        var resultado = await _servicioSeguridad.ActualizarPermisosDeGrupoAsync(
            grupoId, dto.CodigosPermisos, _usuarioActual.NombreUsuario, _usuarioActual.DireccionIp);

        if (!resultado.EsExitoso)
            return BadRequest(new { Message = resultado.MensajeError });

        return Ok(new { Message = "Permisos del grupo Composite actualizados correctamente." });
    }

    [HttpPost("grupos")]
    [RequierePermiso(CatalogoPermisos.SeguridadGestionarPermisos)]
    public async Task<IActionResult> CrearGrupoPermisos([FromBody] CrearGrupoPermisosDto dto)
    {
        var resultado = await _servicioSeguridad.CrearGrupoPermisosAsync(
            dto, _usuarioActual.NombreUsuario, _usuarioActual.DireccionIp);

        if (!resultado.EsExitoso)
            return BadRequest(new { Message = resultado.MensajeError });

        return Ok(resultado.Datos);
    }

    [HttpDelete("grupos/{grupoId}")]
    [RequierePermiso(CatalogoPermisos.SeguridadGestionarPermisos)]
    public async Task<IActionResult> EliminarGrupoPermisos(int grupoId)
    {
        var resultado = await _servicioSeguridad.EliminarGrupoPermisosAsync(
            grupoId, _usuarioActual.NombreUsuario, _usuarioActual.DireccionIp);

        if (!resultado.EsExitoso)
            return BadRequest(new { Message = resultado.MensajeError });

        return Ok(new { Message = "Grupo de permisos eliminado correctamente." });
    }

    [HttpPut("usuarios/{usuarioId}")]
    [RequierePermiso(CatalogoPermisos.SeguridadGestionarUsuarios)]
    public async Task<IActionResult> EditarDatosUsuario(int usuarioId, [FromBody] EditarUsuarioDto dto)
    {
        var resultado = await _servicioSeguridad.EditarDatosUsuarioAsync(
            usuarioId, dto, _usuarioActual.NombreUsuario, _usuarioActual.DireccionIp);

        if (!resultado.EsExitoso)
            return BadRequest(new { Message = resultado.MensajeError });

        return Ok(new { Message = "Datos del usuario actualizados correctamente." });
    }

    [HttpGet("backups")]
    [RequierePermiso(CatalogoPermisos.SeguridadGestionarUsuarios)]
    public IActionResult ListarBackups()
    {
        return Ok(_servicioResguardo.ListarBackups());
    }

    [HttpPost("backups")]
    [RequierePermiso(CatalogoPermisos.SeguridadGestionarUsuarios)]
    public async Task<IActionResult> GenerarBackup([FromBody] CrearBackupDto dto)
    {
        var resultado = await _servicioResguardo.GenerarBackupAsync(
            dto.Nombre, _usuarioActual.NombreUsuario, _usuarioActual.DireccionIp);

        if (!resultado.EsExitoso)
            return BadRequest(new { Message = resultado.MensajeError });

        return Ok(resultado.Datos);
    }

    [HttpPost("backups/restaurar")]
    [RequierePermiso(CatalogoPermisos.SeguridadGestionarUsuarios)]
    public async Task<IActionResult> RestaurarBackup([FromBody] RestaurarBackupDto dto)
    {
        var resultado = await _servicioResguardo.RestaurarBackupAsync(
            dto.Archivo, _usuarioActual.NombreUsuario, _usuarioActual.DireccionIp);

        if (!resultado.EsExitoso)
            return BadRequest(new { Message = resultado.MensajeError });

        return Ok(new { Message = "Sistema restaurado exitosamente desde el backup seleccionado." });
    }
}
