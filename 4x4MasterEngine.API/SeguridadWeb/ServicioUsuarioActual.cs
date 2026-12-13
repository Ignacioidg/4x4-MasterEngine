using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MasterEngine4x4.Aplicacion.Contratos;

namespace MasterEngine4x4.API.SeguridadWeb;

/// <summary>
/// Extrae la identidad, dirección IP, identificador JTI y fecha de expiración del usuario
/// a partir del contexto HTTP actual de ASP.NET Core.
/// </summary>
public class ServicioUsuarioActual : IUsuarioActual
{
    private readonly IHttpContextAccessor _accesoHttp;

    public ServicioUsuarioActual(IHttpContextAccessor accesoHttp)
    {
        _accesoHttp = accesoHttp;
    }

    public int? UsuarioId
    {
        get
        {
            var idClaim = _accesoHttp.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(idClaim, out int id) ? id : null;
        }
    }

    public string NombreUsuario =>
        _accesoHttp.HttpContext?.User?.Identity?.Name
        ?? _accesoHttp.HttpContext?.User?.FindFirstValue(JwtRegisteredClaimNames.Sub)
        ?? _accesoHttp.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? "Sistema";

    public string DireccionIp =>
        _accesoHttp.HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? "local";

    public string? JtiActual =>
        _accesoHttp.HttpContext?.User?.FindFirstValue(JwtRegisteredClaimNames.Jti);

    public DateTime? ExpiracionTokenActualUtc
    {
        get
        {
            var expClaim = _accesoHttp.HttpContext?.User?.FindFirstValue(JwtRegisteredClaimNames.Exp);
            if (long.TryParse(expClaim, out var unixSeconds))
            {
                return DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime;
            }
            return null;
        }
    }
}
