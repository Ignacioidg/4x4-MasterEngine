using System.Text.Json.Serialization;

namespace MasterEngine4x4.Dominio.Seguridad;

/// <summary>
/// Entidad central de identidad y seguridad del usuario.
/// Incluye protección contra fuerza bruta (intentos fallidos y bloqueo temporal),
/// estado de activación (baja lógica) y vínculo con Grupos de Permisos (Patrón Composite).
/// </summary>
public class Usuario
{
    public const int MaximoIntentosFallidos = 5;
    public const int MinutosBloqueoCuenta = 15;

    public int Id { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    [JsonIgnore]
    public string HashContrasena { get; set; } = string.Empty;

    /// <summary>
    /// Nombre del rol principal visible en la interfaz (ej. "Administrador" o "Usuario").
    /// </summary>
    public string RolPrincipal { get; set; } = "Usuario";

    public bool Activo { get; set; } = true;
    public int IntentosFallidos { get; set; } = 0;
    public DateTime? BloqueadoHastaUtc { get; set; }
    public DateTime FechaCreacionUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UltimoAccesoUtc { get; set; }
    public DateTime? UltimoCambioContrasenaUtc { get; set; }

    public ICollection<GrupoPermisos> GruposPermisos { get; set; } = new List<GrupoPermisos>();

    [JsonIgnore]
    public ICollection<TokenRefresco> TokensRefresco { get; set; } = new List<TokenRefresco>();

    public bool EstaBloqueado(DateTime ahoraUtc)
    {
        return BloqueadoHastaUtc.HasValue && BloqueadoHastaUtc.Value > ahoraUtc;
    }

    public bool RegistrarIntentoFallido(DateTime ahoraUtc)
    {
        IntentosFallidos++;
        if (IntentosFallidos >= MaximoIntentosFallidos)
        {
            BloqueadoHastaUtc = ahoraUtc.AddMinutes(MinutosBloqueoCuenta);
            return true; // Indica que la cuenta acaba de bloquearse
        }
        return false;
    }

    public void RegistrarAccesoExitoso(DateTime ahoraUtc)
    {
        IntentosFallidos = 0;
        BloqueadoHastaUtc = null;
        UltimoAccesoUtc = ahoraUtc;
    }

    public void DesbloquearCuenta()
    {
        IntentosFallidos = 0;
        BloqueadoHastaUtc = null;
    }

    public bool TienePermiso(string codigoPermiso)
    {
        return GruposPermisos.Any(grupo => grupo.TienePermiso(codigoPermiso));
    }

    public List<string> ObtenerPermisosEfectivos()
    {
        return GruposPermisos
            .SelectMany(g => g.ObtenerCodigosPermisosEfectivos())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => p)
            .ToList();
    }
}
