using System.Text.Json.Serialization;

namespace MasterEngine4x4.Dominio.Seguridad;

/// <summary>
/// PATRÓN COMPOSITE (Hoja / Leaf):
/// Representa un permiso atómico e indivisible del sistema (por ejemplo: "AUDITORIA_VER").
/// </summary>
public class PermisoSimple : ComponentePermiso
{
    public string Modulo { get; set; } = string.Empty;

    [JsonIgnore]
    public ICollection<GrupoPermisos> Grupos { get; set; } = new List<GrupoPermisos>();

    public override bool TienePermiso(string codigoPermiso)
    {
        return string.Equals(Codigo, codigoPermiso, StringComparison.OrdinalIgnoreCase);
    }

    public override IEnumerable<string> ObtenerCodigosPermisosEfectivos()
    {
        yield return Codigo;
    }
}
