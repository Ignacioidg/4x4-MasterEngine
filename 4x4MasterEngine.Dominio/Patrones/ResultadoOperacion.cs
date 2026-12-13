namespace MasterEngine4x4.Dominio.Patrones;

/// <summary>
/// Patrón Result + Factory Method:
/// Representa el resultado de una operación o validación de negocio sin usar excepciones para control de flujo.
/// </summary>
public class ResultadoOperacion
{
    public bool EsExitoso { get; }
    public string MensajeError { get; }

    protected ResultadoOperacion(bool esExitoso, string mensajeError)
    {
        EsExitoso = esExitoso;
        MensajeError = mensajeError;
    }

    public static ResultadoOperacion Exito() => new(true, string.Empty);

    public static ResultadoOperacion Fallo(string mensajeError) => new(false, mensajeError);
}

/// <summary>
/// Versión genérica del ResultadoOperacion que además transporta un valor de retorno cuando la operación es exitosa.
/// </summary>
public class ResultadoOperacion<T> : ResultadoOperacion
{
    public T? Datos { get; }

    private ResultadoOperacion(bool esExitoso, T? datos, string mensajeError)
        : base(esExitoso, mensajeError)
    {
        Datos = datos;
    }

    public static ResultadoOperacion<T> Exito(T datos) => new(true, datos, string.Empty);

    public new static ResultadoOperacion<T> Fallo(string mensajeError) => new(false, default, mensajeError);
}
