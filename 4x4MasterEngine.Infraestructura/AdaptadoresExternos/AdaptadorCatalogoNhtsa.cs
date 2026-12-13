using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Aplicacion.ModelosDatos;

namespace MasterEngine4x4.Infraestructura.AdaptadoresExternos;

/// <summary>
/// PATRÓN ADAPTER (GoF Estructural) + CACHÉ EN MEMORIA THREAD-SAFE:
/// Adapta los contratos JSON de la API gubernamental estadounidense NHTSA vPIC
/// al contrato interno IServicioCatalogoVehiculos con caché concurrente de modelos y versiones.
/// </summary>
public class AdaptadorCatalogoNhtsa : IServicioCatalogoVehiculos
{
    private readonly HttpClient _clienteHttp;
    private const string UrlBase = "https://vpic.nhtsa.dot.gov/api/";

    private static readonly ConcurrentDictionary<string, List<ModeloVehiculoDto>> _cacheModelos = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, List<string>> _cacheVersiones = new(StringComparer.OrdinalIgnoreCase);

    private static readonly List<MarcaVehiculoDto> MarcasCuradas4x4 = new()
    {
        new() { MakeId = 448, MakeName = "Toyota" },
        new() { MakeId = 483, MakeName = "Jeep" },
        new() { MakeId = 460, MakeName = "Ford" },
        new() { MakeId = 467, MakeName = "Chevrolet" },
        new() { MakeId = 496, MakeName = "RAM" },
        new() { MakeId = 478, MakeName = "Nissan" },
        new() { MakeId = 444, MakeName = "Land Rover" },
        new() { MakeId = 481, MakeName = "Mitsubishi" },
        new() { MakeId = 480, MakeName = "Suzuki" },
        new() { MakeId = 482, MakeName = "Volkswagen" },
        new() { MakeId = 472, MakeName = "GMC" },
        new() { MakeId = 468, MakeName = "Dodge" },
        new() { MakeId = 542, MakeName = "Isuzu" },
        new() { MakeId = 449, MakeName = "Mercedes-Benz" },
        new() { MakeId = 523, MakeName = "Subaru" }
    };

    public AdaptadorCatalogoNhtsa(HttpClient clienteHttp)
    {
        _clienteHttp = clienteHttp;
        _clienteHttp.BaseAddress = new Uri(UrlBase);
        _clienteHttp.Timeout = TimeSpan.FromSeconds(10);
    }

    public List<int> ObtenerAniosDisponibles()
    {
        int anioActual = DateTime.UtcNow.Year + 1;
        var anios = new List<int>();
        for (int y = anioActual; y >= 1990; y--)
        {
            anios.Add(y);
        }
        return anios;
    }

    public Task<List<MarcaVehiculoDto>> ObtenerMarcasAsync()
    {
        return Task.FromResult(MarcasCuradas4x4.OrderBy(m => m.MakeName).ToList());
    }

    public async Task<List<ModeloVehiculoDto>> ObtenerModelosAsync(int anio, string marca)
    {
        string claveCache = $"{anio}:{marca.Trim()}";
        if (_cacheModelos.TryGetValue(claveCache, out var modelosEnCache))
        {
            return modelosEnCache;
        }

        try
        {
            string ruta = $"vehicles/GetModelsForMakeYear/make/{Uri.EscapeDataString(marca)}/modelyear/{anio}?format=json";
            var respuesta = await _clienteHttp.GetFromJsonAsync<RespuestaModelosNhtsa>(ruta);

            if (respuesta?.Results == null || respuesta.Results.Count == 0)
                return new List<ModeloVehiculoDto>();

            var modelos = respuesta.Results
                .Where(r => !string.IsNullOrWhiteSpace(r.ModelName))
                .Select(r => new ModeloVehiculoDto
                {
                    ModelId = r.ModelId,
                    ModelName = r.ModelName.Trim(),
                    MakeName = r.MakeName.Trim()
                })
                .GroupBy(m => m.ModelName, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(m => m.ModelName)
                .ToList();

            if (modelos.Count > 0)
                _cacheModelos[claveCache] = modelos;

            return modelos;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[NHTSA API Error] Error consultando modelos para {marca} ({anio}): {ex.Message}");
            return new List<ModeloVehiculoDto>();
        }
    }

    public async Task<List<string>> ObtenerVersionesAsync(int anio, string marca, string modelo)
    {
        string claveCache = $"{anio}:{marca.Trim()}:{modelo.Trim()}";
        if (_cacheVersiones.TryGetValue(claveCache, out var versionesEnCache))
        {
            return versionesEnCache;
        }

        var versionesPorDefecto = new List<string>
        {
            "Base / Standard",
            "XL / Work Truck",
            "XLT / SR5 / Mid-Level",
            "Limited / Premium / Sahara",
            "Off-Road / Trail / Rubicon / Raptor",
            "Custom / Especial"
        };

        try
        {
            string ruta = $"vehicles/GetCanadianVehicleSpecifications/?year={anio}&make={Uri.EscapeDataString(marca)}&model={Uri.EscapeDataString(modelo)}&format=json";
            var respuesta = await _clienteHttp.GetFromJsonAsync<RespuestaEspecificacionesNhtsa>(ruta);

            if (respuesta?.Results != null && respuesta.Results.Count > 0)
            {
                var encontradas = respuesta.Results
                    .SelectMany(r => r.Specs ?? Enumerable.Empty<ItemEspecificacionNhtsa>())
                    .Where(s => s.Name == "Model" && !string.IsNullOrWhiteSpace(s.Value))
                    .Select(s => s.Value.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(s => s)
                    .ToList();

                if (encontradas.Count > 0)
                {
                    _cacheVersiones[claveCache] = encontradas;
                    return encontradas;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[NHTSA Specs Error] Error consultando versiones para {marca} {modelo} ({anio}): {ex.Message}");
        }

        _cacheVersiones[claveCache] = versionesPorDefecto;
        return versionesPorDefecto;
    }

    public async Task<ResultadoDecodificarVinDto?> DecodificarVinAsync(string vin)
    {
        if (string.IsNullOrWhiteSpace(vin) || vin.Length < 11)
            return null;

        try
        {
            string ruta = $"vehicles/decodevinvalues/{Uri.EscapeDataString(vin)}?format=json";
            var respuesta = await _clienteHttp.GetFromJsonAsync<RespuestaVinNhtsa>(ruta);

            var primero = respuesta?.Results?.FirstOrDefault();
            if (primero == null)
                return null;

            int.TryParse(primero.ModelYear, out int anio);

            return new ResultadoDecodificarVinDto
            {
                Vin = vin.ToUpperInvariant(),
                Year = anio > 0 ? anio : null,
                Make = primero.Make ?? string.Empty,
                Model = primero.Model ?? string.Empty,
                DriveType = primero.DriveType ?? string.Empty,
                VehicleType = primero.VehicleType ?? string.Empty,
                Trim = primero.Trim ?? string.Empty
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[NHTSA API Error] Error decodificando VIN {vin}: {ex.Message}");
            return null;
        }
    }

    private class RespuestaModelosNhtsa
    {
        [JsonPropertyName("Results")]
        public List<ItemModeloNhtsa>? Results { get; set; }
    }

    private class ItemModeloNhtsa
    {
        [JsonPropertyName("Make_Name")]
        public string MakeName { get; set; } = string.Empty;

        [JsonPropertyName("Model_ID")]
        public int ModelId { get; set; }

        [JsonPropertyName("Model_Name")]
        public string ModelName { get; set; } = string.Empty;
    }

    private class RespuestaVinNhtsa
    {
        [JsonPropertyName("Results")]
        public List<ItemVinNhtsa>? Results { get; set; }
    }

    private class ItemVinNhtsa
    {
        [JsonPropertyName("Make")] public string? Make { get; set; }
        [JsonPropertyName("Model")] public string? Model { get; set; }
        [JsonPropertyName("ModelYear")] public string? ModelYear { get; set; }
        [JsonPropertyName("DriveType")] public string? DriveType { get; set; }
        [JsonPropertyName("VehicleType")] public string? VehicleType { get; set; }
        [JsonPropertyName("Trim")] public string? Trim { get; set; }
    }

    private class RespuestaEspecificacionesNhtsa
    {
        [JsonPropertyName("Results")]
        public List<ResultadoEspecificacionNhtsa>? Results { get; set; }
    }

    private class ResultadoEspecificacionNhtsa
    {
        [JsonPropertyName("Specs")]
        public List<ItemEspecificacionNhtsa>? Specs { get; set; }
    }

    private class ItemEspecificacionNhtsa
    {
        [JsonPropertyName("Name")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("Value")] public string Value { get; set; } = string.Empty;
    }
}
