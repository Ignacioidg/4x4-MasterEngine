namespace MasterEngine4x4.Dominio.Seguridad;

/// <summary>
/// Código temporal de un solo uso para recuperación segura de contraseña (T02).
/// Expira en 15 minutos y se almacena hasheado.
/// </summary>
public class CodigoRecuperacionClave
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public string HashCodigo { get; set; } = string.Empty;
    public DateTime FechaCreacionUtc { get; set; } = DateTime.UtcNow;
    public DateTime FechaExpiracionUtc { get; set; }
    public bool Utilizado { get; set; } = false;

    public bool EsValido(DateTime ahoraUtc) => !Utilizado && FechaExpiracionUtc > ahoraUtc;
}
