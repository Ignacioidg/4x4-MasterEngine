namespace MasterEngine4x4.Aplicacion.ModelosDatos;

public class CrearVehiculoDto
{
    public string Marca { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;
    public int Anio { get; set; }
    public string Patente { get; set; } = string.Empty;
    public double KilometrajeInicial { get; set; }
    public string TrimId { get; set; } = string.Empty;
}

public class ActualizarVehiculoDto
{
    public string? Patente { get; set; }
    public string? TrimId { get; set; }
    public double? KilometrajeActual { get; set; }
    public string? Marca { get; set; }
    public string? Modelo { get; set; }
    public int? Anio { get; set; }
}

public class GuardarBuildDto
{
    public string Nombre { get; set; } = string.Empty;
}
