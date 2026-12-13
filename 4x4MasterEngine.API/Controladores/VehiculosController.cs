using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MasterEngine4x4.API.SeguridadWeb;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Aplicacion.ModelosDatos;
using MasterEngine4x4.Aplicacion.Patrones.Fabricas;
using MasterEngine4x4.Dominio.Entidades;
using MasterEngine4x4.Dominio.Seguridad;
using MasterEngine4x4.Infraestructura.Persistencia;

namespace MasterEngine4x4.API.Controladores;

[ApiController]
[Authorize]
[Route("api/vehiculos")]
public class VehiculosController : ControllerBase
{
    private readonly ContextoBaseDatos _contexto;
    private readonly IMotorReglasCompatibilidad _motorCompatibilidad;
    private readonly IServicioPresupuesto _servicioPresupuesto;
    private readonly IUsuarioActual _usuarioActual;

    public VehiculosController(
        ContextoBaseDatos contexto,
        IMotorReglasCompatibilidad motorCompatibilidad,
        IServicioPresupuesto servicioPresupuesto,
        IUsuarioActual usuarioActual)
    {
        _contexto = contexto;
        _motorCompatibilidad = motorCompatibilidad;
        _servicioPresupuesto = servicioPresupuesto;
        _usuarioActual = usuarioActual;
    }

    private bool EsAdministrador() =>
        User.IsInRole("Administrador") ||
        User.HasClaim("permiso", CatalogoPermisos.SeguridadGestionarUsuarios);

    private bool PuedeAccederAVehiculo(Vehiculo vehiculo) =>
        EsAdministrador() || vehiculo.UsuarioId == null || vehiculo.UsuarioId == _usuarioActual.UsuarioId;

    [HttpGet]
    [RequierePermiso(CatalogoPermisos.GarajeVer)]
    public async Task<IActionResult> ListarVehiculos()
    {
        var consulta = _contexto.Vehiculos
            .AsNoTracking()
            .Include(v => v.AccesoriosEquipados)
            .AsQueryable();

        if (!EsAdministrador())
        {
            var uid = _usuarioActual.UsuarioId;
            consulta = consulta.Where(v => v.UsuarioId == null || v.UsuarioId == uid);
        }

        var vehiculos = await consulta.ToListAsync();
        return Ok(vehiculos);
    }

    [HttpGet("{id}")]
    [RequierePermiso(CatalogoPermisos.GarajeVer)]
    public async Task<IActionResult> ObtenerVehiculoPorId(int id)
    {
        var vehiculo = await _contexto.Vehiculos
            .AsNoTracking()
            .Include(v => v.AccesoriosEquipados)
            .Include(v => v.ComponentesDesgaste)
            .Include(v => v.Trayectos)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vehiculo == null) return NotFound();
        if (!PuedeAccederAVehiculo(vehiculo)) return Forbid();
        return Ok(vehiculo);
    }

    [HttpPost]
    [RequierePermiso(CatalogoPermisos.GarajeGestionar)]
    public async Task<IActionResult> CrearVehiculo([FromBody] CrearVehiculoDto dto)
    {
        // Uso del Patrón Factory Method para inicializar el vehículo + sus 3 componentes de desgaste
        var vehiculo = FabricaVehiculo4x4.CrearVehiculoConMonitoreoBase(dto);
        vehiculo.UsuarioId = _usuarioActual.UsuarioId;

        _contexto.Vehiculos.Add(vehiculo);
        await _contexto.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerVehiculoPorId), new { id = vehiculo.Id }, vehiculo);
    }

    [HttpPut("{id}")]
    [RequierePermiso(CatalogoPermisos.GarajeGestionar)]
    public async Task<IActionResult> ActualizarVehiculo(int id, [FromBody] ActualizarVehiculoDto dto)
    {
        var vehiculo = await _contexto.Vehiculos.FindAsync(id);
        if (vehiculo == null)
            return NotFound(new { Message = "Vehículo no encontrado." });
        if (!PuedeAccederAVehiculo(vehiculo))
            return Forbid();

        if (!string.IsNullOrWhiteSpace(dto.Patente))
            vehiculo.Patente = dto.Patente.Trim().ToUpperInvariant();

        if (!string.IsNullOrWhiteSpace(dto.TrimId))
            vehiculo.TrimId = dto.TrimId.Trim();

        if (dto.KilometrajeActual.HasValue && dto.KilometrajeActual.Value >= 0)
            vehiculo.KilometrajeActual = dto.KilometrajeActual.Value;

        if (!string.IsNullOrWhiteSpace(dto.Marca))
            vehiculo.Marca = dto.Marca.Trim();

        if (!string.IsNullOrWhiteSpace(dto.Modelo))
            vehiculo.Modelo = dto.Modelo.Trim();

        if (dto.Anio.HasValue && dto.Anio.Value > 1900)
            vehiculo.Anio = dto.Anio.Value;

        await _contexto.SaveChangesAsync();
        return Ok(vehiculo);
    }

    [HttpDelete("{id}")]
    [RequierePermiso(CatalogoPermisos.GarajeGestionar)]
    public async Task<IActionResult> EliminarVehiculo(int id)
    {
        var vehiculo = await _contexto.Vehiculos
            .Include(v => v.ComponentesDesgaste)
            .Include(v => v.Trayectos)
            .Include(v => v.Builds)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vehiculo == null)
            return NotFound(new { Message = "Vehículo no encontrado." });
        if (!PuedeAccederAVehiculo(vehiculo))
            return Forbid();

        _contexto.Vehiculos.Remove(vehiculo);
        await _contexto.SaveChangesAsync();

        return Ok(new { Message = "Vehículo y registros asociados eliminados con éxito." });
    }

    [HttpPost("{id}/accessories/{accessoryId}")]
    [RequierePermiso(CatalogoPermisos.WorkbenchUsar)]
    public async Task<IActionResult> EquiparAccesorio(int id, int accessoryId)
    {
        var vehiculo = await _contexto.Vehiculos
            .Include(v => v.AccesoriosEquipados)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vehiculo == null) return NotFound(new { Message = "Vehículo no encontrado." });
        if (!PuedeAccederAVehiculo(vehiculo)) return Forbid();

        var accesorio = await _contexto.Accesorios.FindAsync(accessoryId);
        if (accesorio == null) return NotFound(new { Message = "Accesorio no encontrado." });

        if (vehiculo.AccesoriosEquipados.Any(a => a.Id == accessoryId))
            return BadRequest(new { Message = "El vehículo ya tiene equipado este accesorio." });

        var propuestosIds = vehiculo.AccesoriosEquipados.Select(a => a.Id).Append(accesorio.Id).ToList();
        var accesoriosConReglas = await ObtenerAccesoriosConReglasAsync(propuestosIds);

        var validacion = _motorCompatibilidad.ValidarCompatibilidadAccesorios(accesoriosConReglas);
        if (!validacion.EsExitoso)
            return BadRequest(new { Message = validacion.MensajeError });

        vehiculo.AccesoriosEquipados.Add(accesorio);
        await _contexto.SaveChangesAsync();

        return Ok(vehiculo);
    }

    [HttpDelete("{id}/accessories/{accessoryId}")]
    [RequierePermiso(CatalogoPermisos.WorkbenchUsar)]
    public async Task<IActionResult> DesequiparAccesorio(int id, int accessoryId)
    {
        var vehiculo = await _contexto.Vehiculos
            .Include(v => v.AccesoriosEquipados)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vehiculo == null) return NotFound(new { Message = "Vehículo no encontrado." });
        if (!PuedeAccederAVehiculo(vehiculo)) return Forbid();

        var accesorio = vehiculo.AccesoriosEquipados.FirstOrDefault(a => a.Id == accessoryId);
        if (accesorio == null) return BadRequest(new { Message = "El vehículo no tiene equipado este accesorio." });

        var restantesIds = vehiculo.AccesoriosEquipados.Where(a => a.Id != accessoryId).Select(a => a.Id).ToList();
        if (restantesIds.Any())
        {
            var restantesConReglas = await ObtenerAccesoriosConReglasAsync(restantesIds);
            var validacion = _motorCompatibilidad.ValidarCompatibilidadAccesorios(restantesConReglas);
            if (!validacion.EsExitoso)
                return BadRequest(new { Message = validacion.MensajeError });
        }

        vehiculo.AccesoriosEquipados.Remove(accesorio);
        await _contexto.SaveChangesAsync();

        return Ok(vehiculo);
    }

    [HttpGet("{id}/budget")]
    [RequierePermiso(CatalogoPermisos.WorkbenchUsar)]
    public async Task<IActionResult> ObtenerPresupuesto(int id)
    {
        var vehiculo = await _contexto.Vehiculos
            .Include(v => v.AccesoriosEquipados)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vehiculo == null) return NotFound();

        var total = _servicioPresupuesto.CalcularPresupuestoTotal(vehiculo.AccesoriosEquipados);
        return Ok(new
        {
            VehiculoId = vehiculo.Id,
            Vehiculo = $"{vehiculo.Marca} {vehiculo.Modelo}",
            CostoTotalAccesorios = total
        });
    }

    [HttpPost("{id}/builds")]
    [RequierePermiso(CatalogoPermisos.WorkbenchGuardarBuild)]
    public async Task<IActionResult> GuardarConfiguracion(int id, [FromBody] GuardarBuildDto dto)
    {
        var vehiculo = await _contexto.Vehiculos
            .Include(v => v.AccesoriosEquipados)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vehiculo == null) return NotFound(new { Message = "Vehículo no encontrado." });
        if (!PuedeAccederAVehiculo(vehiculo)) return Forbid();

        if (string.IsNullOrWhiteSpace(dto.Nombre))
            return BadRequest(new { Message = "El nombre de la build es obligatorio." });

        var configuracion = new ConfiguracionBuild
        {
            Nombre = dto.Nombre.Trim(),
            VehiculoId = vehiculo.Id,
            Accesorios = vehiculo.AccesoriosEquipados.ToList()
        };

        _contexto.ConfiguracionesBuild.Add(configuracion);
        await _contexto.SaveChangesAsync();

        return Ok(new { Message = "Build guardada con éxito.", BuildId = configuracion.Id });
    }

    [HttpGet("builds/all")]
    [RequierePermiso(CatalogoPermisos.WorkbenchUsar)]
    public async Task<IActionResult> ListarTodasLasConfiguraciones()
    {
        var consulta = _contexto.ConfiguracionesBuild
            .AsNoTracking()
            .Include(b => b.Accesorios)
            .Include(b => b.Vehiculo)
            .AsQueryable();

        if (!EsAdministrador())
        {
            var uid = _usuarioActual.UsuarioId;
            consulta = consulta.Where(b => b.Vehiculo == null || b.Vehiculo.UsuarioId == null || b.Vehiculo.UsuarioId == uid);
        }

        var builds = await consulta
            .Select(b => new
            {
                b.Id,
                b.Nombre,
                b.VehiculoId,
                Vehiculo = b.Vehiculo != null ? $"{b.Vehiculo.Marca} {b.Vehiculo.Modelo}" : "Desconocido",
                CantidadAccesorios = b.Accesorios.Count,
                Accesorios = b.Accesorios.Select(a => new
                {
                    a.Id,
                    a.Nombre,
                    a.Categoria,
                    a.Descripcion,
                    a.Precio
                }).ToList()
            })
            .ToListAsync();

        return Ok(builds);
    }

    [HttpGet("{id}/builds")]
    [RequierePermiso(CatalogoPermisos.WorkbenchUsar)]
    public async Task<IActionResult> ListarConfiguracionesDeVehiculo(int id)
    {
        var vehiculo = await _contexto.Vehiculos.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
        if (vehiculo != null && !PuedeAccederAVehiculo(vehiculo)) return Forbid();

        var builds = await _contexto.ConfiguracionesBuild
            .AsNoTracking()
            .Include(b => b.Accesorios)
            .Include(b => b.Vehiculo)
            .Where(b => b.VehiculoId == id)
            .Select(b => new
            {
                b.Id,
                b.Nombre,
                b.VehiculoId,
                Vehiculo = b.Vehiculo != null ? $"{b.Vehiculo.Marca} {b.Vehiculo.Modelo}" : "Desconocido",
                CantidadAccesorios = b.Accesorios.Count,
                Accesorios = b.Accesorios.Select(a => new
                {
                    a.Id,
                    a.Nombre,
                    a.Categoria,
                    a.Descripcion,
                    a.Precio
                }).ToList()
            })
            .ToListAsync();

        return Ok(builds);
    }

    [HttpPut("{id}/builds/{buildId}")]
    [RequierePermiso(CatalogoPermisos.WorkbenchGuardarBuild)]
    public async Task<IActionResult> RenombrarConfiguracion(int id, int buildId, [FromBody] GuardarBuildDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Nombre))
            return BadRequest(new { Message = "El nombre de la build no puede estar vacío." });

        var build = await _contexto.ConfiguracionesBuild.Include(b => b.Vehiculo).FirstOrDefaultAsync(b => b.Id == buildId && b.VehiculoId == id);
        if (build == null) return NotFound(new { Message = "Build no encontrada." });
        if (build.Vehiculo != null && !PuedeAccederAVehiculo(build.Vehiculo)) return Forbid();

        build.Nombre = dto.Nombre.Trim();
        await _contexto.SaveChangesAsync();

        return Ok(new { Message = "Build renombrada con éxito.", BuildId = build.Id, Nombre = build.Nombre });
    }

    [HttpDelete("{id}/builds/{buildId}")]
    [RequierePermiso(CatalogoPermisos.WorkbenchGuardarBuild)]
    public async Task<IActionResult> EliminarConfiguracion(int id, int buildId)
    {
        var build = await _contexto.ConfiguracionesBuild.Include(b => b.Vehiculo).FirstOrDefaultAsync(b => b.Id == buildId && b.VehiculoId == id);
        if (build == null) return NotFound(new { Message = "Build no encontrada." });
        if (build.Vehiculo != null && !PuedeAccederAVehiculo(build.Vehiculo)) return Forbid();

        _contexto.ConfiguracionesBuild.Remove(build);
        await _contexto.SaveChangesAsync();

        return Ok(new { Message = "Build eliminada con éxito." });
    }

    [HttpPost("{id}/builds/{buildId}/load")]
    [RequierePermiso(CatalogoPermisos.WorkbenchUsar)]
    public async Task<IActionResult> CargarConfiguracion(int id, int buildId)
    {
        var vehiculo = await _contexto.Vehiculos
            .Include(v => v.AccesoriosEquipados)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vehiculo == null) return NotFound(new { Message = "Vehículo no encontrado." });
        if (!PuedeAccederAVehiculo(vehiculo)) return Forbid();

        var build = await _contexto.ConfiguracionesBuild
            .Include(b => b.Accesorios)
            .FirstOrDefaultAsync(b => b.Id == buildId && b.VehiculoId == id);

        if (build == null) return NotFound(new { Message = "Build no encontrada." });

        if (build.Accesorios.Any())
        {
            var accesoriosConReglas = await ObtenerAccesoriosConReglasAsync(build.Accesorios.Select(a => a.Id));
            var validacion = _motorCompatibilidad.ValidarCompatibilidadAccesorios(accesoriosConReglas);
            if (!validacion.EsExitoso)
                return BadRequest(new { Message = "La build contiene configuraciones que ya no son válidas: " + validacion.MensajeError });
        }

        vehiculo.AccesoriosEquipados.Clear();
        foreach (var accesorio in build.Accesorios)
        {
            vehiculo.AccesoriosEquipados.Add(accesorio);
        }

        await _contexto.SaveChangesAsync();
        return Ok(new { Message = "Build cargada exitosamente.", Vehiculo = vehiculo });
    }

    private async Task<List<Accesorio>> ObtenerAccesoriosConReglasAsync(IEnumerable<int> ids)
    {
        var listaIds = ids.ToList();
        return await _contexto.Accesorios
            .Include(a => a.ReglasComoOrigen)
                .ThenInclude(r => r.ComponenteDestino)
            .Include(a => a.ReglasComoDestino)
                .ThenInclude(r => r.ComponenteOrigen)
            .Where(a => listaIds.Contains(a.Id))
            .ToListAsync();
    }
}
