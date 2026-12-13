using MasterEngine4x4.Aplicacion.ModelosDatos;
using MasterEngine4x4.Dominio.Entidades;
using MasterEngine4x4.Dominio.Enumeraciones;
using MasterEngine4x4.Dominio.Patrones;

namespace MasterEngine4x4.Aplicacion.Contratos;

public interface IMotorReglasCompatibilidad
{
    ResultadoOperacion ValidarCompatibilidadAccesorios(IEnumerable<Accesorio> accesoriosPropuestos);
}

public interface IServicioSeguimientoMantenimiento
{
    double ObtenerCoeficienteSeveridad(TipoSuelo suelo);
    void RegistrarTrayectoYCalcularDesgaste(Vehiculo vehiculo, double kilometros, TipoSuelo suelo);
    void RevertirTrayectoYDesgaste(Vehiculo vehiculo, Trayecto trayecto);
}

public interface IServicioPresupuesto
{
    decimal CalcularPresupuestoTotal(IEnumerable<Accesorio> accesorios);
}

public interface IServicioCatalogoVehiculos
{
    List<int> ObtenerAniosDisponibles();
    Task<List<MarcaVehiculoDto>> ObtenerMarcasAsync();
    Task<List<ModeloVehiculoDto>> ObtenerModelosAsync(int anio, string marca);
    Task<List<string>> ObtenerVersionesAsync(int anio, string marca, string modelo);
    Task<ResultadoDecodificarVinDto?> DecodificarVinAsync(string vin);
}

public interface IServicioTiendaMercadoLibre
{
    Task<ResultadoBusquedaMercadoLibreDto> BuscarRepuestosAsync(string consulta, int limite = 20);
}
