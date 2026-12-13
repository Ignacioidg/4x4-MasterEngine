using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Dominio.Seguridad;

namespace MasterEngine4x4.Infraestructura.Seguridad;

/// <summary>
/// Emisor de JSON Web Tokens (JWT RFC 7519) firmados con HMAC-SHA256 y tokens criptográficos seguros.
/// Inserta en el token el JTI único (para revocación individual al cerrar sesión) y todos los
/// permisos efectivos del usuario resueltos mediante el Patrón Composite.
/// </summary>
public class GeneradorTokenJwt : IGeneradorTokenJwt
{
    public const string TipoClaimPermiso = "permiso";
    private readonly IConfiguration _configuracion;

    public GeneradorTokenJwt(IConfiguration configuracion)
    {
        _configuracion = configuracion;
    }

    public (string Token, string Jti, DateTime ExpiraEnUtc) GenerarTokenAcceso(Usuario usuario)
    {
        var claveSecreta = _configuracion["Jwt:Key"] ?? "4x4MasterEngine_SuperClaveSecreta_JWT_256Bits_2026!#";
        var emisor = _configuracion["Jwt:Issuer"] ?? "4ME-API";
        var audiencia = _configuracion["Jwt:Audience"] ?? "4ME-Client";
        var minutosExpiracion = double.TryParse(_configuracion["Jwt:ExpiryInMinutes"], out var mins) ? mins : 30;

        var claveSimetrica = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(claveSecreta));
        var credenciales = new SigningCredentials(claveSimetrica, SecurityAlgorithms.HmacSha256);

        var jti = Guid.NewGuid().ToString("N");
        var ahoraUtc = DateTime.UtcNow;
        var expiraEnUtc = ahoraUtc.AddMinutes(minutosExpiracion);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.NombreUsuario),
            new(JwtRegisteredClaimNames.Jti, jti),
            new(JwtRegisteredClaimNames.Iat, new DateTimeOffset(ahoraUtc).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new(ClaimTypes.Name, usuario.NombreUsuario),
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Email, usuario.Email),
            new(ClaimTypes.Role, usuario.RolPrincipal)
        };

        // Inyectar todos los permisos efectivos resueltos por el árbol Composite
        foreach (var codigoPermiso in usuario.ObtenerPermisosEfectivos())
        {
            claims.Add(new Claim(TipoClaimPermiso, codigoPermiso));
        }

        var descriptorToken = new JwtSecurityToken(
            issuer: emisor,
            audience: audiencia,
            claims: claims,
            notBefore: ahoraUtc,
            expires: expiraEnUtc,
            signingCredentials: credenciales
        );

        var tokenSerializado = new JwtSecurityTokenHandler().WriteToken(descriptorToken);
        return (tokenSerializado, jti, expiraEnUtc);
    }

    public string GenerarTokenRefrescoAleatorio()
    {
        // 32 bytes (256 bits) de entropía criptográfica real
        byte[] bytesAleatorios = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytesAleatorios);
    }

    public string GenerarCodigoRecuperacionNumerico()
    {
        // Código criptográfico seguro de 6 dígitos (100000 - 999999)
        return RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
    }
}
