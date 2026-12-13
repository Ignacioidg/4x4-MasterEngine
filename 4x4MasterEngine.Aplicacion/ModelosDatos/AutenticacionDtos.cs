namespace MasterEngine4x4.Aplicacion.ModelosDatos;

public class SolicitudInicioSesionDto
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class SolicitudRegistroUsuarioDto
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class RespuestaAutenticacionDto
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiraEnUtc { get; set; }
    public List<string> Permisos { get; set; } = new();
}

public class SolicitudRenovarTokenDto
{
    public string RefreshToken { get; set; } = string.Empty;
}

public class SolicitudCerrarSesionDto
{
    public string? RefreshToken { get; set; }
}

public class SolicitudCambiarContrasenaDto
{
    public string ContrasenaActual { get; set; } = string.Empty;
    public string ContrasenaNueva { get; set; } = string.Empty;
}

public class SolicitudRecuperacionClaveDto
{
    public string UsernameOEmail { get; set; } = string.Empty;
}

public class ConfirmarRecuperacionClaveDto
{
    public string UsernameOEmail { get; set; } = string.Empty;
    public string CodigoRecuperacion { get; set; } = string.Empty;
    public string ContrasenaNueva { get; set; } = string.Empty;
}
