using MasterEngine4x4.Dominio.Enumeraciones;

namespace MasterEngine4x4.Aplicacion.ModelosDatos;

public class CrearAccesorioDto
{
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public decimal Precio { get; set; }
    public string Categoria { get; set; } = string.Empty;
}

public class CrearReglaCompatibilidadDto
{
    public int ComponenteOrigenId { get; set; }
    public int ComponenteDestinoId { get; set; }
    public TipoRegla Tipo { get; set; }
}

public class RegistrarTrayectoDto
{
    public double Kilometros { get; set; }
    public TipoSuelo Suelo { get; set; }
}
