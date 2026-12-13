using System.Text.Json.Serialization;

namespace MasterEngine4x4.Dominio.Entidades;

public class Accesorio
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public decimal Precio { get; set; }
    public string Categoria { get; set; } = string.Empty;

    [JsonIgnore]
    public ICollection<ReglaCompatibilidad> ReglasComoOrigen { get; set; } = new List<ReglaCompatibilidad>();

    [JsonIgnore]
    public ICollection<ReglaCompatibilidad> ReglasComoDestino { get; set; } = new List<ReglaCompatibilidad>();

    [JsonIgnore]
    public ICollection<ConfiguracionBuild> ConfiguracionesBuild { get; set; } = new List<ConfiguracionBuild>();
}
