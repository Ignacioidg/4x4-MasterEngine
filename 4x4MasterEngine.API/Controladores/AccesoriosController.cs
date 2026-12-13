using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MasterEngine4x4.API.SeguridadWeb;
using MasterEngine4x4.Aplicacion.ModelosDatos;
using MasterEngine4x4.Dominio.Entidades;
using MasterEngine4x4.Dominio.Seguridad;
using MasterEngine4x4.Infraestructura.Persistencia;

namespace MasterEngine4x4.API.Controladores;

[ApiController]
[Authorize]
[Route("api/accesorios")]
public class AccesoriosController : ControllerBase
{
    private readonly ContextoBaseDatos _contexto;

    public AccesoriosController(ContextoBaseDatos contexto)
    {
        _contexto = contexto;
    }

    [HttpGet]
    public async Task<IActionResult> ListarAccesorios()
    {
        var accesorios = await _contexto.Accesorios
            .AsNoTracking()
            .ToListAsync();
        return Ok(accesorios);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> ObtenerAccesorioPorId(int id)
    {
        var accesorio = await _contexto.Accesorios
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);
        if (accesorio == null) return NotFound();
        return Ok(accesorio);
    }

    [HttpPost]
    [RequierePermiso(CatalogoPermisos.CatalogoAdministrar)]
    public async Task<IActionResult> CrearAccesorio([FromBody] CrearAccesorioDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Nombre))
            return BadRequest(new { Message = "El nombre del accesorio es obligatorio." });

        var accesorio = new Accesorio
        {
            Nombre = dto.Nombre.Trim(),
            Descripcion = dto.Descripcion?.Trim() ?? string.Empty,
            Precio = dto.Precio,
            Categoria = string.IsNullOrWhiteSpace(dto.Categoria) ? "General" : dto.Categoria.Trim()
        };

        _contexto.Accesorios.Add(accesorio);
        await _contexto.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerAccesorioPorId), new { id = accesorio.Id }, accesorio);
    }

    [HttpGet("rules")]
    public async Task<IActionResult> ListarReglasCompatibilidad()
    {
        var reglas = await _contexto.ReglasCompatibilidad
            .AsNoTracking()
            .Include(r => r.ComponenteOrigen)
            .Include(r => r.ComponenteDestino)
            .ToListAsync();

        return Ok(reglas.Select(r => new
        {
            r.Id,
            r.ComponenteOrigenId,
            ComponenteOrigenNombre = r.ComponenteOrigen.Nombre,
            r.ComponenteDestinoId,
            ComponenteDestinoNombre = r.ComponenteDestino.Nombre,
            Tipo = r.Tipo.ToString()
        }));
    }

    [HttpPost("rules")]
    [RequierePermiso(CatalogoPermisos.CatalogoAdministrar)]
    public async Task<IActionResult> CrearReglaCompatibilidad([FromBody] CrearReglaCompatibilidadDto dto)
    {
        if (dto.ComponenteOrigenId == dto.ComponenteDestinoId)
            return BadRequest(new { Message = "Un accesorio no puede tener una regla consigo mismo." });

        var origen = await _contexto.Accesorios.FindAsync(dto.ComponenteOrigenId);
        var destino = await _contexto.Accesorios.FindAsync(dto.ComponenteDestinoId);

        if (origen == null || destino == null)
            return BadRequest(new { Message = "El accesorio origen o destino no existe." });

        var regla = new ReglaCompatibilidad
        {
            ComponenteOrigenId = dto.ComponenteOrigenId,
            ComponenteDestinoId = dto.ComponenteDestinoId,
            Tipo = dto.Tipo
        };

        _contexto.ReglasCompatibilidad.Add(regla);
        await _contexto.SaveChangesAsync();

        return Ok(new
        {
            regla.Id,
            regla.ComponenteOrigenId,
            ComponenteOrigenNombre = origen.Nombre,
            regla.ComponenteDestinoId,
            ComponenteDestinoNombre = destino.Nombre,
            Tipo = regla.Tipo.ToString()
        });
    }

    [HttpDelete("rules/{id}")]
    [RequierePermiso(CatalogoPermisos.CatalogoAdministrar)]
    public async Task<IActionResult> EliminarReglaCompatibilidad(int id)
    {
        var regla = await _contexto.ReglasCompatibilidad.FindAsync(id);
        if (regla == null) return NotFound(new { Message = "Regla no encontrada." });

        _contexto.ReglasCompatibilidad.Remove(regla);
        await _contexto.SaveChangesAsync();

        return Ok(new { Message = "Regla eliminada con éxito." });
    }
}
