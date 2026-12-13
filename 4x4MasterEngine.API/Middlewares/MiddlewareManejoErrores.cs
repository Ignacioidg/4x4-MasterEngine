using System.Net;
using System.Text.Json;
using MasterEngine4x4.Aplicacion.Excepciones;

namespace MasterEngine4x4.API.Middlewares;

/// <summary>
/// PATRÓN CHAIN OF RESPONSIBILITY (Eslabón 2 - Manejo Centralizado de Excepciones):
/// Captura errores de negocio, seguridad o sistema y devuelve respuestas JSON seguras
/// sin exponer stack traces internos del servidor al atacante.
/// </summary>
public class MiddlewareManejoErrores
{
    private readonly RequestDelegate _siguiente;
    private readonly ILogger<MiddlewareManejoErrores> _logger;

    public MiddlewareManejoErrores(RequestDelegate siguiente, ILogger<MiddlewareManejoErrores> logger)
    {
        _siguiente = siguiente;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext contexto)
    {
        try
        {
            await _siguiente(contexto);
        }
        catch (ExcepcionSeguridad ex)
        {
            _logger.LogWarning(ex, "Excepción de seguridad interceptada.");
            await EscribirRespuestaErrorAsync(contexto, (HttpStatusCode)ex.CodigoHttp, ex.Message);
        }
        catch (ExcepcionReglaNegocio ex)
        {
            _logger.LogWarning(ex, "Regla de negocio violada.");
            await EscribirRespuestaErrorAsync(contexto, HttpStatusCode.BadRequest, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error interno no controlado en el servidor.");
            await EscribirRespuestaErrorAsync(contexto, HttpStatusCode.InternalServerError, "Ocurrió un error interno inesperado en el servidor.");
        }
    }

    private static Task EscribirRespuestaErrorAsync(HttpContext contexto, HttpStatusCode codigoEstado, string mensaje)
    {
        contexto.Response.ContentType = "application/json";
        contexto.Response.StatusCode = (int)codigoEstado;

        var cuerpo = JsonSerializer.Serialize(new
        {
            StatusCode = (int)codigoEstado,
            Message = mensaje
        });

        return contexto.Response.WriteAsync(cuerpo);
    }
}
