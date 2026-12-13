namespace MasterEngine4x4.Aplicacion.ModelosDatos;

public class MarcaVehiculoDto
{
    public int MakeId { get; set; }
    public string MakeName { get; set; } = string.Empty;
}

public class ModeloVehiculoDto
{
    public int ModelId { get; set; }
    public string ModelName { get; set; } = string.Empty;
    public string MakeName { get; set; } = string.Empty;
}

public class ResultadoDecodificarVinDto
{
    public string Vin { get; set; } = string.Empty;
    public int? Year { get; set; }
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string DriveType { get; set; } = string.Empty;
    public string VehicleType { get; set; } = string.Empty;
    public string Trim { get; set; } = string.Empty;
}

public class PublicacionMercadoLibreDto
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string CurrencyId { get; set; } = "ARS";
    public string Thumbnail { get; set; } = string.Empty;
    public string Permalink { get; set; } = string.Empty;
    public string Condition { get; set; } = string.Empty;
    public bool FreeShipping { get; set; }
    public string? SellerNickname { get; set; }
}

public class ResultadoBusquedaMercadoLibreDto
{
    public string Query { get; set; } = string.Empty;
    public int Total { get; set; }
    public List<PublicacionMercadoLibreDto> Results { get; set; } = new();
    public string? ErrorMessage { get; set; }
}
