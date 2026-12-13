using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MasterEngine4x4.API.SeguridadWeb;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Aplicacion.ModelosDatos;
using MasterEngine4x4.Dominio.Seguridad;
using MasterEngine4x4.Infraestructura.Persistencia;

namespace MasterEngine4x4.API.Controladores;

[ApiController]
[Authorize]
[Route("api/maintenance")]
[Route("api/mantenimiento")]
public class MantenimientoController : ControllerBase
{
    private readonly ContextoBaseDatos _contexto;
    private readonly IServicioSeguimientoMantenimiento _servicioMantenimiento;
    private readonly IUsuarioActual _usuarioActual;

    public MantenimientoController(
        ContextoBaseDatos contexto,
        IServicioSeguimientoMantenimiento servicioMantenimiento,
        IUsuarioActual usuarioActual)
    {
        _contexto = contexto;
        _servicioMantenimiento = servicioMantenimiento;
        _usuarioActual = usuarioActual;
    }

    private bool PuedeAccederAVehiculo(Dominio.Entidades.Vehiculo vehiculo) =>
        User.IsInRole("Administrador") ||
        User.HasClaim("permiso", CatalogoPermisos.SeguridadGestionarUsuarios) ||
        vehiculo.UsuarioId == null ||
        vehiculo.UsuarioId == _usuarioActual.UsuarioId;

    [HttpPost("vehicles/{vehicleId}/trayecto")]
    [RequierePermiso(CatalogoPermisos.MantenimientoRegistrar)]
    public async Task<IActionResult> RegistrarTrayecto(int vehicleId, [FromBody] RegistrarTrayectoDto dto)
    {
        if (dto.Kilometros <= 0)
            return BadRequest(new { Message = "El kilometraje del trayecto debe ser mayor a 0." });

        var vehiculo = await _contexto.Vehiculos
            .Include(v => v.ComponentesDesgaste)
            .Include(v => v.Trayectos)
            .FirstOrDefaultAsync(v => v.Id == vehicleId);

        if (vehiculo == null) return NotFound(new { Message = "Vehículo no encontrado." });
        if (!PuedeAccederAVehiculo(vehiculo)) return Forbid();

        _servicioMantenimiento.RegistrarTrayectoYCalcularDesgaste(vehiculo, dto.Kilometros, dto.Suelo);
        await _contexto.SaveChangesAsync();

        return Ok(vehiculo);
    }

    [HttpDelete("vehicles/{vehicleId}/trayectos/{trayectoId}")]
    [RequierePermiso(CatalogoPermisos.MantenimientoRegistrar)]
    public async Task<IActionResult> EliminarTrayecto(int vehicleId, int trayectoId)
    {
        var vehiculo = await _contexto.Vehiculos
            .Include(v => v.ComponentesDesgaste)
            .Include(v => v.Trayectos)
            .FirstOrDefaultAsync(v => v.Id == vehicleId);

        if (vehiculo == null) return NotFound(new { Message = "Vehículo no encontrado." });
        if (!PuedeAccederAVehiculo(vehiculo)) return Forbid();

        var trayecto = vehiculo.Trayectos.FirstOrDefault(t => t.Id == trayectoId);
        if (trayecto == null) return NotFound(new { Message = "Trayecto no encontrado." });

        _servicioMantenimiento.RevertirTrayectoYDesgaste(vehiculo, trayecto);
        _contexto.Trayectos.Remove(trayecto);
        await _contexto.SaveChangesAsync();

        return Ok(vehiculo);
    }

    [HttpPost("vehicles/{vehicleId}/components/{componentId}/reset")]
    [RequierePermiso(CatalogoPermisos.MantenimientoRegistrar)]
    public async Task<IActionResult> ReiniciarDesgastePorService(int vehicleId, int componentId)
    {
        var vehiculo = await _contexto.Vehiculos
            .Include(v => v.ComponentesDesgaste)
            .FirstOrDefaultAsync(v => v.Id == vehicleId);

        if (vehiculo == null) return NotFound(new { Message = "Vehículo no encontrado." });
        if (!PuedeAccederAVehiculo(vehiculo)) return Forbid();

        var componente = vehiculo.ComponentesDesgaste.FirstOrDefault(c => c.Id == componentId);
        if (componente == null) return NotFound(new { Message = "Componente no encontrado." });

        componente.ReiniciarPorService();
        await _contexto.SaveChangesAsync();

        return Ok(new { Message = $"Service registrado para '{componente.Nombre}'. Desgaste reiniciado a 0%.", Vehiculo = vehiculo });
    }

    [HttpGet("vehicles/{vehicleId}/wear")]
    [RequierePermiso(CatalogoPermisos.GarajeVer)]
    public async Task<IActionResult> ObtenerEstadoDesgaste(int vehicleId)
    {
        var vehiculo = await _contexto.Vehiculos
            .AsNoTracking()
            .Include(v => v.ComponentesDesgaste)
            .FirstOrDefaultAsync(v => v.Id == vehicleId);

        if (vehiculo == null) return NotFound(new { Message = "Vehículo no encontrado." });
        if (!PuedeAccederAVehiculo(vehiculo)) return Forbid();

        return Ok(vehiculo.ComponentesDesgaste.Select(c => new
        {
            c.Id,
            c.Nombre,
            c.KilometrosSeverosAcumulados,
            c.VidaUtilKmEquivalentes,
            DesgastePorcentaje = c.DesgasteAcumulado,
            RequiereReemplazo = c.RequiereReemplazo()
        }));
    }
}
