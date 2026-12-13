namespace MasterEngine4x4.Dominio.Seguridad;

/// <summary>
/// Catálogo centralizado de todos los permisos atómicos del sistema 4x4 MasterEngine.
/// Evita cadenas mágicas dispersas por el código y facilita la auditoría y defensa oral.
/// </summary>
public static class CatalogoPermisos
{
    public const string GarajeVer = "GARAJE_VER";
    public const string GarajeGestionar = "GARAJE_GESTIONAR";
    public const string WorkbenchUsar = "WORKBENCH_USAR";
    public const string WorkbenchGuardarBuild = "WORKBENCH_GUARDAR_BUILD";
    public const string MantenimientoRegistrar = "MANTENIMIENTO_REGISTRAR";
    public const string TiendaConsultar = "TIENDA_CONSULTAR";
    public const string CatalogoAdministrar = "CATALOGO_ADMINISTRAR";
    public const string AuditoriaVer = "AUDITORIA_VER";
    public const string SeguridadGestionarUsuarios = "SEGURIDAD_GESTIONAR_USUARIOS";
    public const string SeguridadGestionarPermisos = "SEGURIDAD_GESTIONAR_PERMISOS";

    public static readonly IReadOnlyList<(string Codigo, string Nombre, string Modulo)> Todos = new[]
    {
        (GarajeVer, "Ver vehículos del garaje", "Garaje"),
        (GarajeGestionar, "Crear, editar y eliminar vehículos", "Garaje"),
        (WorkbenchUsar, "Equipar y validar accesorios en Workbench", "Workbench"),
        (WorkbenchGuardarBuild, "Guardar, cargar y eliminar builds", "Workbench"),
        (MantenimientoRegistrar, "Registrar trayectos y services mecánicos", "Mantenimiento"),
        (TiendaConsultar, "Buscar repuestos en Tienda Oficial", "Tienda"),
        (CatalogoAdministrar, "Administrar catálogo de piezas y reglas (CU08)", "Administración"),
        (AuditoriaVer, "Consultar bitácora de auditoría y trazabilidad (T06)", "Auditoría"),
        (SeguridadGestionarUsuarios, "Gestionar usuarios, bloqueos y reseteo de claves (T02)", "Seguridad"),
        (SeguridadGestionarPermisos, "Administrar roles y grupos de permisos Composite (T03)", "Seguridad")
    };
}
