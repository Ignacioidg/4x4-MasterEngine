namespace MasterEngine4x4.Aplicacion.Excepciones;

public class ExcepcionSeguridad : Exception
{
    public int CodigoHttp { get; }

    public ExcepcionSeguridad(string mensaje, int codigoHttp = 401) : base(mensaje)
    {
        CodigoHttp = codigoHttp;
    }
}
