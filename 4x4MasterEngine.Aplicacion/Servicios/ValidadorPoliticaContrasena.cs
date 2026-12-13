using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Dominio.Patrones;

namespace MasterEngine4x4.Aplicacion.Servicios;

/// <summary>
/// Política de contraseñas seguras alineada a recomendaciones OWASP / NIST:
/// Exige longitud mínima de 8 caracteres, mayúscula, minúscula, dígito y carácter especial.
/// </summary>
public class ValidadorPoliticaContrasena : IValidadorPoliticaContrasena
{
    public const int LongitudMinima = 8;

    public ResultadoOperacion ValidarFortalezaContrasena(string contrasena)
    {
        if (string.IsNullOrWhiteSpace(contrasena) || contrasena.Length < LongitudMinima)
            return ResultadoOperacion.Fallo($"La contraseña debe tener al menos {LongitudMinima} caracteres.");

        if (!contrasena.Any(char.IsUpper))
            return ResultadoOperacion.Fallo("La contraseña debe incluir al menos una letra mayúscula.");

        if (!contrasena.Any(char.IsLower))
            return ResultadoOperacion.Fallo("La contraseña debe incluir al menos una letra minúscula.");

        if (!contrasena.Any(char.IsDigit))
            return ResultadoOperacion.Fallo("La contraseña debe incluir al menos un número.");

        if (!contrasena.Any(c => !char.IsLetterOrDigit(c)))
            return ResultadoOperacion.Fallo("La contraseña debe incluir al menos un símbolo especial (ej: !@#$%*).");

        return ResultadoOperacion.Exito();
    }
}
