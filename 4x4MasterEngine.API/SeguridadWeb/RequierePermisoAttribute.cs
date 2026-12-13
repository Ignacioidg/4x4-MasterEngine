using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MasterEngine4x4.Infraestructura.Seguridad;

namespace MasterEngine4x4.API.SeguridadWeb;

/// <summary>
/// Atributo declarativo de autorización granular basado en los permisos efectivos
/// del Patrón Composite incluidos en el token JWT del usuario autenticado.
/// Ejemplo de uso: [RequierePermiso(CatalogoPermisos.AuditoriaVer)]
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class RequierePermisoAttribute : Attribute, IAuthorizationFilter
{
    private readonly string _codigoPermiso;

    public RequierePermisoAttribute(string codigoPermiso)
    {
        _codigoPermiso = codigoPermiso;
    }

    public void OnAuthorization(AuthorizationFilterContext contexto)
    {
        var usuarioHttp = contexto.HttpContext.User;
        if (usuarioHttp?.Identity == null || !usuarioHttp.Identity.IsAuthenticated)
        {
            contexto.Result = new UnauthorizedObjectResult(new
            {
                Message = "Debe iniciar sesión para acceder a este recurso."
            });
            return;
        }

        bool tienePermiso = usuarioHttp.Claims.Any(c =>
            c.Type == GeneradorTokenJwt.TipoClaimPermiso &&
            c.Value.Equals(_codigoPermiso, StringComparison.OrdinalIgnoreCase));

        if (!tienePermiso)
        {
            contexto.Result = new ObjectResult(new
            {
                Message = $"Acceso denegado. Se requiere el permiso '{_codigoPermiso}' para ejecutar esta acción."
            })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}
