using MasterEngine4x4.Dominio.Enumeraciones;

namespace MasterEngine4x4.Dominio.Entidades;

public class Trayecto
{
    public int Id { get; set; }
    public int VehiculoId { get; set; }
    public double Kilometros { get; set; }
    public TipoSuelo Suelo { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
}
