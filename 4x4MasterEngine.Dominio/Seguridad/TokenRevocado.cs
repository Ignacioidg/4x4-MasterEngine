namespace MasterEngine4x4.Dominio.Seguridad;

/// <summary>
/// Lista de revocación de Access Tokens JWT (por su identificador único JTI).
/// Permite invalidar sesiones en el servidor inmediatamente al hacer Logout o cambiar la contraseña.
/// </summary>
public class TokenRevocado
{
    public int Id { get; set; }
    public string Jti { get; set; } = string.Empty;
    public string NombreUsuario { get; set; } = string.Empty;
    public DateTime FechaRevocacionUtc { get; set; } = DateTime.UtcNow;
    public DateTime FechaExpiracionOriginalUtc { get; set; }
    public string Motivo { get; set; } = "Cierre de sesión";
}
