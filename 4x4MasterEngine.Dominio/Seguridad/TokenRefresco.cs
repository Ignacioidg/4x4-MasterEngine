namespace MasterEngine4x4.Dominio.Seguridad;

/// <summary>
/// Refresh Token persistido de forma segura (se almacena solo su hash SHA-256, nunca en texto plano).
/// Soporta rotación de tokens y revocación inmediata ante cierre de sesión o cambio de clave.
/// </summary>
public class TokenRefresco
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public string HashToken { get; set; } = string.Empty;
    public DateTime FechaCreacionUtc { get; set; } = DateTime.UtcNow;
    public DateTime FechaExpiracionUtc { get; set; }
    public DateTime? FechaRevocacionUtc { get; set; }
    public string? ReemplazadoPorHash { get; set; }
    public string DireccionIpCreacion { get; set; } = "local";

    public bool EstaActivo(DateTime ahoraUtc) => FechaRevocacionUtc == null && FechaExpiracionUtc > ahoraUtc;
}
