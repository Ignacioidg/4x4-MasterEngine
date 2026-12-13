namespace MasterEngine4x4.API.Middlewares;

/// <summary>
/// PATRÓN CHAIN OF RESPONSIBILITY (Eslabón 1 - Cabeceras de Seguridad OWASP):
/// Protege todas las respuestas HTTP contra Clickjacking, MIME Sniffing y filtración de cabeceras del servidor.
/// </summary>
public class MiddlewareCabecerasSeguridad
{
    private readonly RequestDelegate _siguiente;

    public MiddlewareCabecerasSeguridad(RequestDelegate siguiente)
    {
        _siguiente = siguiente;
    }

    public async Task InvokeAsync(HttpContext contexto)
    {
        contexto.Response.OnStarting(() =>
        {
            var cabeceras = contexto.Response.Headers;

            // Impide que el navegador adivine el tipo MIME (previene ataques XSS vía archivos)
            cabeceras["X-Content-Type-Options"] = "nosniff";

            // Impide incrustar la aplicación dentro de un <iframe> malicioso (anti Clickjacking)
            cabeceras["X-Frame-Options"] = "DENY";

            // Controla la información de origen enviada al navegar hacia enlaces externos (ej. Mercado Libre)
            cabeceras["Referrer-Policy"] = "strict-origin-when-cross-origin";

            // Deshabilita permisos sensibles innecesarios del navegador (cámara, micrófono, geolocalización)
            cabeceras["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

            // Evita almacenamiento en caché de respuestas sensibles de la API
            if (contexto.Request.Path.StartsWithSegments("/api"))
            {
                cabeceras["Cache-Control"] = "no-store, no-cache, must-revalidate";
                cabeceras["Pragma"] = "no-cache";
            }

            cabeceras.Remove("Server");
            cabeceras.Remove("X-Powered-By");

            return Task.CompletedTask;
        });

        await _siguiente(contexto);
    }
}
