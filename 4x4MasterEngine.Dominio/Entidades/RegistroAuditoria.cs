namespace MasterEngine4x4.Dominio.Entidades;

/// <summary>
/// Registro inmutable de trazabilidad y auditoría (Punto T06).
/// Almacena tanto cambios de entidades en SQL Server como eventos de seguridad (Login, Logout, Bloqueos, Cambios de Clave).
/// </summary>
public class RegistroAuditoria
{
    public int Id { get; set; }
    public string NombreEntidad { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string ClavePrimaria { get; set; } = string.Empty;
    public string ValoresAnteriores { get; set; } = string.Empty;
    public string ValoresNuevos { get; set; } = string.Empty;
    public string NombreUsuario { get; set; } = "Sistema";
    public string DireccionIp { get; set; } = "local";
    public DateTime FechaHoraUtc { get; set; } = DateTime.UtcNow;
}
