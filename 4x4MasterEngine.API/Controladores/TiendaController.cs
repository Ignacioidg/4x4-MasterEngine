using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MasterEngine4x4.API.SeguridadWeb;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Dominio.Seguridad;

namespace MasterEngine4x4.API.Controladores;

[ApiController]
[Authorize]
[Route("api/store")]
[Route("api/tienda")]
public class TiendaController : ControllerBase
{
    private readonly IServicioTiendaMercadoLibre _servicioTienda;

    public TiendaController(IServicioTiendaMercadoLibre servicioTienda)
    {
        _servicioTienda = servicioTienda;
    }

    [HttpGet("search")]
    [RequierePermiso(CatalogoPermisos.TiendaConsultar)]
    public async Task<IActionResult> BuscarRepuestosEnTienda([FromQuery] string q, [FromQuery] int limit = 20)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest(new { Message = "El término de búsqueda es requerido." });

        var resultado = await _servicioTienda.BuscarRepuestosAsync(q, limit);
        return Ok(resultado);
    }
}
