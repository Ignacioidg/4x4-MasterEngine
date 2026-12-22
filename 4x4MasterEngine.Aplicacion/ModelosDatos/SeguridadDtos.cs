namespace MasterEngine4x4.Aplicacion.ModelosDatos;

public class UsuarioSeguridadDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public bool EstaBloqueado { get; set; }
    public int IntentosFallidos { get; set; }
    public DateTime? BloqueadoHastaUtc { get; set; }
    public DateTime FechaCreacionUtc { get; set; }
    public DateTime? UltimoAccesoUtc { get; set; }
    public int VehiclesCount { get; set; }
    public int ActionsCount { get; set; }
    public string Status { get; set; } = "ACTIVO";
    public List<string> Grupos { get; set; } = new();
    public List<string> PermisosEfectivos { get; set; } = new();
}

public class CambiarEstadoUsuarioDto
{
    public bool Activo { get; set; }
}

public class CambiarGrupoUsuarioDto
{
    public string CodigoGrupo { get; set; } = string.Empty;
}

public class ResetearContrasenaAdminDto
{
    public string NuevaContrasena { get; set; } = string.Empty;
}

public class PermisoDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Modulo { get; set; } = string.Empty;
}

public class GrupoPermisosDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public bool EsRolSistema { get; set; }
    public List<string> PermisosDirectos { get; set; } = new();
    public List<string> SubgruposHeredados { get; set; } = new();
    public List<string> PermisosEfectivos { get; set; } = new();
}

public class ActualizarPermisosGrupoDto
{
    public List<string> CodigosPermisos { get; set; } = new();
}

public class CrearGrupoPermisosDto
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string? CodigoSubgrupoHeredado { get; set; }
    public List<string> CodigosPermisos { get; set; } = new();
}

public class EditarUsuarioDto
{
    public string NombreUsuario { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class BackupInfoDto
{
    public string Archivo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public DateTime FechaCreacionUtc { get; set; }
    public long TamanoBytes { get; set; }
}

public class CrearBackupDto
{
    public string Nombre { get; set; } = string.Empty;
}

public class RestaurarBackupDto
{
    public string Archivo { get; set; } = string.Empty;
}
