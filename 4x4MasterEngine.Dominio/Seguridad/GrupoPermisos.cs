using System.Text.Json.Serialization;

namespace MasterEngine4x4.Dominio.Seguridad;

/// <summary>
/// PATRÓN COMPOSITE (Compuesto / Composite):
/// Representa un Rol o Grupo de Permisos que agrupa tanto Permisos Simples como otros Subgrupos anidados.
/// Ejemplo real en 4ME: El grupo "Administrador" hereda el subgrupo "Usuario" + los permisos administrativos.
/// </summary>
public class GrupoPermisos : ComponentePermiso
{
    public bool EsRolSistema { get; set; } = true;

    /// <summary>
    /// Hojas: permisos atómicos asignados directamente a este grupo.
    /// </summary>
    public ICollection<PermisoSimple> PermisosSimples { get; set; } = new List<PermisoSimple>();

    /// <summary>
    /// Compuestos hijos: subgrupos heredados por este grupo (jerarquía recursiva).
    /// </summary>
    public ICollection<GrupoPermisos> Subgrupos { get; set; } = new List<GrupoPermisos>();

    [JsonIgnore]
    public ICollection<GrupoPermisos> GruposPadres { get; set; } = new List<GrupoPermisos>();

    [JsonIgnore]
    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();

    public void AgregarPermiso(PermisoSimple permiso)
    {
        if (!PermisosSimples.Any(p => p.Codigo.Equals(permiso.Codigo, StringComparison.OrdinalIgnoreCase)))
        {
            PermisosSimples.Add(permiso);
        }
    }

    public void AgregarSubgrupo(GrupoPermisos subgrupo)
    {
        if (subgrupo.Codigo.Equals(Codigo, StringComparison.OrdinalIgnoreCase))
            return; // Previene auto-referencia circular

        if (!Subgrupos.Any(g => g.Codigo.Equals(subgrupo.Codigo, StringComparison.OrdinalIgnoreCase)))
        {
            Subgrupos.Add(subgrupo);
        }
    }

    public override bool TienePermiso(string codigoPermiso)
    {
        return TienePermisoRecursivo(codigoPermiso, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
    }

    private bool TienePermisoRecursivo(string codigoPermiso, HashSet<string> gruposVisitados)
    {
        if (!gruposVisitados.Add(Codigo))
            return false; // Protección anti-ciclos

        if (PermisosSimples.Any(p => p.TienePermiso(codigoPermiso)))
            return true;

        return Subgrupos.Any(sub => sub.TienePermisoRecursivo(codigoPermiso, gruposVisitados));
    }

    public override IEnumerable<string> ObtenerCodigosPermisosEfectivos()
    {
        var resultados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        RecolectarPermisosRecursivo(resultados, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        return resultados.OrderBy(c => c);
    }

    private void RecolectarPermisosRecursivo(HashSet<string> acumulador, HashSet<string> gruposVisitados)
    {
        if (!gruposVisitados.Add(Codigo))
            return;

        foreach (var permiso in PermisosSimples)
        {
            foreach (var codigo in permiso.ObtenerCodigosPermisosEfectivos())
            {
                acumulador.Add(codigo);
            }
        }

        foreach (var subgrupo in Subgrupos)
        {
            subgrupo.RecolectarPermisosRecursivo(acumulador, gruposVisitados);
        }
    }
}
