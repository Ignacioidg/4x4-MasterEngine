namespace MasterEngine4x4.Dominio.Seguridad;

/// <summary>
/// PATRÓN COMPOSITE (Componente Base - GoF Estructural):
/// Define la interfaz común para permisos individuales (hojas) y grupos/roles de permisos (compuestos).
/// Permite evaluar permisos de forma uniforme y recursiva sin importar la profundidad de la jerarquía.
/// </summary>
public abstract class ComponentePermiso
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>
    /// Verifica si este componente (o alguno de sus hijos en el árbol) otorga el permiso indicado.
    /// </summary>
    public abstract bool TienePermiso(string codigoPermiso);

    /// <summary>
    /// Devuelve todos los códigos de permisos efectivos contenidos en este nodo o subárbol.
    /// </summary>
    public abstract IEnumerable<string> ObtenerCodigosPermisosEfectivos();
}
