using Microsoft.AspNetCore.Mvc;
using MasterEngine4x4.Aplicacion.Contratos;

namespace MasterEngine4x4.API.Controladores;

[ApiController]
[Route("api/catalog")]
[Route("api/catalogo")]
public class CatalogoExternoController : ControllerBase
{
    private readonly IServicioCatalogoVehiculos _servicioCatalogo;

    public CatalogoExternoController(IServicioCatalogoVehiculos servicioCatalogo)
    {
        _servicioCatalogo = servicioCatalogo;
    }

    [HttpGet("years")]
    public IActionResult ObtenerAnios()
    {
        return Ok(_servicioCatalogo.ObtenerAniosDisponibles());
    }

    [HttpGet("makes")]
    public async Task<IActionResult> ObtenerMarcas()
    {
        return Ok(await _servicioCatalogo.ObtenerMarcasAsync());
    }

    [HttpGet("models")]
    public async Task<IActionResult> ObtenerModelos([FromQuery] int year, [FromQuery] string make)
    {
        if (year < 1950 || string.IsNullOrWhiteSpace(make))
            return BadRequest(new { Message = "El año y la marca son requeridos." });

        return Ok(await _servicioCatalogo.ObtenerModelosAsync(year, make));
    }

    [HttpGet("trims")]
    public async Task<IActionResult> ObtenerVersiones([FromQuery] int year, [FromQuery] string make, [FromQuery] string model)
    {
        if (year < 1950 || string.IsNullOrWhiteSpace(make) || string.IsNullOrWhiteSpace(model))
            return BadRequest(new { Message = "El año, la marca y el modelo son requeridos." });

        return Ok(await _servicioCatalogo.ObtenerVersionesAsync(year, make, model));
    }

    [HttpGet("decode-vin/{vin}")]
    public async Task<IActionResult> DecodificarChasisVin(string vin)
    {
        if (string.IsNullOrWhiteSpace(vin))
            return BadRequest(new { Message = "El número de chasis (VIN) es requerido." });

        var resultado = await _servicioCatalogo.DecodificarVinAsync(vin);
        if (resultado == null)
            return NotFound(new { Message = "No se pudo decodificar el VIN proporcionado en NHTSA." });

        return Ok(resultado);
    }
}
