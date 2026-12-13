using MasterEngine4x4.Dominio.Enumeraciones;

namespace MasterEngine4x4.Dominio.Entidades;

public class ReglaCompatibilidad
{
    public int Id { get; set; }

    public int ComponenteOrigenId { get; set; }
    public Accesorio ComponenteOrigen { get; set; } = null!;

    public int ComponenteDestinoId { get; set; }
    public Accesorio ComponenteDestino { get; set; } = null!;

    public TipoRegla Tipo { get; set; }
}
