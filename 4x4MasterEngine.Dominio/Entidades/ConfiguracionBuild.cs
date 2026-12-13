using System.Text.Json.Serialization;

namespace MasterEngine4x4.Dominio.Entidades;

public class ConfiguracionBuild
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int VehiculoId { get; set; }

    [JsonIgnore]
    public Vehiculo Vehiculo { get; set; } = null!;

    public ICollection<Accesorio> Accesorios { get; set; } = new List<Accesorio>();
}
