using System.Security.Cryptography;
using System.Text;
using MasterEngine4x4.Aplicacion.Contratos;

namespace MasterEngine4x4.Infraestructura.Seguridad;

/// <summary>
/// Encriptador criptográfico de contraseñas nivel producción (Estándar OWASP / NIST SP 800-132):
/// - Algoritmo: PBKDF2-HMAC-SHA256 con 100.000 iteraciones (frena ataques de fuerza bruta por GPU).
/// - Salt criptográfico aleatorio único de 128 bits por contraseña (inmune a Rainbow Tables).
/// - Formato versionado autodescriptivo: v1$PBKDF2-SHA256$100000$&lt;saltBase64&gt;$&lt;hashBase64&gt;.
/// - Verificación en tiempo constante (CryptographicOperations.FixedTimeEquals) contra Timing Attacks.
/// </summary>
public class EncriptadorContrasenaPbkdf2 : IEncriptadorContrasena
{
    private const string VersionActual = "v1";
    private const string Algoritmo = "PBKDF2-SHA256";
    private const int TamanoSaltBytes = 16;   // 128 bits
    private const int TamanoClaveBytes = 32;  // 256 bits
    private const int Iteraciones = 100_000;

    public string EncriptarContrasena(string contrasenaPlana)
    {
        if (string.IsNullOrEmpty(contrasenaPlana))
            throw new ArgumentException("La contraseña no puede estar vacía.", nameof(contrasenaPlana));

        byte[] salt = RandomNumberGenerator.GetBytes(TamanoSaltBytes);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            contrasenaPlana,
            salt,
            Iteraciones,
            HashAlgorithmName.SHA256,
            TamanoClaveBytes);

        return $"{VersionActual}${Algoritmo}${Iteraciones}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public bool VerificarContrasena(string contrasenaPlana, string hashAlmacenado)
    {
        if (string.IsNullOrEmpty(contrasenaPlana) || string.IsNullOrWhiteSpace(hashAlmacenado))
            return false;

        var partes = hashAlmacenado.Split('$');
        if (partes.Length != 5 || partes[0] != VersionActual || partes[1] != Algoritmo)
            return false;

        if (!int.TryParse(partes[2], out int iteracionesAlmacenadas) || iteracionesAlmacenadas <= 0)
            return false;

        try
        {
            byte[] salt = Convert.FromBase64String(partes[3]);
            byte[] hashEsperado = Convert.FromBase64String(partes[4]);

            byte[] hashCalculado = Rfc2898DeriveBytes.Pbkdf2(
                contrasenaPlana,
                salt,
                iteracionesAlmacenadas,
                HashAlgorithmName.SHA256,
                hashEsperado.Length);

            // Comparación en tiempo constante para evitar Timing Attacks
            return CryptographicOperations.FixedTimeEquals(hashCalculado, hashEsperado);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public string CalcularHashSha256(string texto)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(texto);
        byte[] hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }
}
