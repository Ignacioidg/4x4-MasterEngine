using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MasterEngine4x4.API.SeguridadWeb;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Dominio.Seguridad;
using MasterEngine4x4.Infraestructura.Persistencia;

namespace MasterEngine4x4.API.Controladores;

[ApiController]
[Authorize]
[Route("api/audit")]
[Route("api/auditoria")]
public class AuditoriaController : ControllerBase
{
    private readonly ContextoBaseDatos _contexto;
    private readonly IServicioGestionSeguridad _servicioSeguridad;

    public AuditoriaController(
        ContextoBaseDatos contexto,
        IServicioGestionSeguridad servicioSeguridad)
    {
        _contexto = contexto;
        _servicioSeguridad = servicioSeguridad;
    }

    [HttpGet]
    [RequierePermiso(CatalogoPermisos.AuditoriaVer)]
    public async Task<IActionResult> ObtenerRegistrosAuditoria()
    {
        var registros = await _contexto.RegistrosAuditoria
            .AsNoTracking()
            .OrderByDescending(l => l.FechaHoraUtc)
            .Take(150)
            .Select(l => new
            {
                l.Id,
                EntityName = l.NombreEntidad,
                Action = l.Accion,
                PrimaryKey = l.ClavePrimaria,
                OldValues = l.ValoresAnteriores,
                NewValues = l.ValoresNuevos,
                Username = l.NombreUsuario,
                IpAddress = l.DireccionIp,
                Timestamp = l.FechaHoraUtc
            })
            .ToListAsync();

        return Ok(registros);
    }

    [HttpGet("users")]
    [RequierePermiso(CatalogoPermisos.AuditoriaVer)]
    public async Task<IActionResult> ObtenerResumenUsuarios()
    {
        var usuarios = await _servicioSeguridad.ListarUsuariosConPermisosAsync();
        return Ok(usuarios);
    }
}
