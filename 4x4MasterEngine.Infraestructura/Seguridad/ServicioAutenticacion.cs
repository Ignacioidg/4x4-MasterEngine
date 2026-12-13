using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Aplicacion.ModelosDatos;
using MasterEngine4x4.Dominio.Entidades;
using MasterEngine4x4.Dominio.Patrones;
using MasterEngine4x4.Dominio.Seguridad;
using MasterEngine4x4.Infraestructura.Persistencia;

namespace MasterEngine4x4.Infraestructura.Seguridad;

/// <summary>
/// Servicio central de Autenticación y Ciclo de Vida de Sesiones:
/// - Inicio de sesión con bloqueo anti fuerza bruta (5 intentos -> 15 min bloqueo).
/// - Registro seguro (asigna siempre el rol Usuario; impide escalada de privilegios).
/// - Refresh Tokens hasheados con rotación automática y detección de reutilización (robo de token).
/// - Cierre de sesión real en servidor (lista de revocación JWT por JTI).
/// - Cambio de clave y recuperación con código temporal de 6 dígitos.
/// - Auditoría de seguridad completa con dirección IP.
/// </summary>
public class ServicioAutenticacion : IServicioAutenticacion
{
    private const int DiasValidezRefreshToken = 7;
    private const int MinutosValidezCodigoRecuperacion = 15;

    private readonly ContextoBaseDatos _contexto;
    private readonly IEncriptadorContrasena _encriptador;
    private readonly IValidadorPoliticaContrasena _validadorContrasena;
    private readonly IGeneradorTokenJwt _generadorJwt;

    public ServicioAutenticacion(
        ContextoBaseDatos contexto,
        IEncriptadorContrasena encriptador,
        IValidadorPoliticaContrasena validadorContrasena,
        IGeneradorTokenJwt generadorJwt)
    {
        _contexto = contexto;
        _encriptador = encriptador;
        _validadorContrasena = validadorContrasena;
        _generadorJwt = generadorJwt;
    }

    public async Task<ResultadoOperacion<RespuestaAutenticacionDto>> IniciarSesionAsync(
        SolicitudInicioSesionDto solicitud,
        string direccionIp)
    {
        if (string.IsNullOrWhiteSpace(solicitud.Username) || string.IsNullOrWhiteSpace(solicitud.Password))
            return ResultadoOperacion<RespuestaAutenticacionDto>.Fallo("Debe ingresar usuario y contraseña.");

        var identificador = solicitud.Username.Trim().ToLowerInvariant();
        var ahoraUtc = DateTime.UtcNow;

        var usuario = await CargarUsuarioConJerarquiaPermisosAsync(
            u => u.NombreUsuario.ToLower() == identificador || u.Email.ToLower() == identificador);

        if (usuario == null)
        {
            await RegistrarEventoSeguridadAsync("LOGIN_FALLIDO", identificador, direccionIp, new { Motivo = "Usuario inexistente" });
            return ResultadoOperacion<RespuestaAutenticacionDto>.Fallo("Credenciales incorrectas.");
        }

        if (!usuario.Activo)
        {
            await RegistrarEventoSeguridadAsync("LOGIN_RECHAZADO_INACTIVO", usuario.NombreUsuario, direccionIp, new { Motivo = "Cuenta desactivada por administrador" });
            return ResultadoOperacion<RespuestaAutenticacionDto>.Fallo("Esta cuenta se encuentra desactivada. Contacte al administrador.");
        }

        if (usuario.EstaBloqueado(ahoraUtc))
        {
            var minutosRestantes = Math.Max(1, (int)Math.Ceiling((usuario.BloqueadoHastaUtc!.Value - ahoraUtc).TotalMinutes));
            await RegistrarEventoSeguridadAsync("LOGIN_BLOQUEADO", usuario.NombreUsuario, direccionIp, new { MinutosRestantes = minutosRestantes });
            return ResultadoOperacion<RespuestaAutenticacionDto>.Fallo(
                $"Cuenta bloqueada temporalmente por seguridad tras múltiples intentos fallidos. Reintente en {minutosRestantes} minuto(s).");
        }

        if (!_encriptador.VerificarContrasena(solicitud.Password, usuario.HashContrasena))
        {
            bool seBloqueoAhora = usuario.RegistrarIntentoFallido(ahoraUtc);
            await _contexto.SaveChangesAsync();

            if (seBloqueoAhora)
            {
                await RegistrarEventoSeguridadAsync("CUENTA_BLOQUEADA", usuario.NombreUsuario, direccionIp,
                    new { IntentosFallidos = usuario.IntentosFallidos, BloqueadoHastaUtc = usuario.BloqueadoHastaUtc });
                return ResultadoOperacion<RespuestaAutenticacionDto>.Fallo(
                    $"Cuenta bloqueada por {Usuario.MinutosBloqueoCuenta} minutos tras alcanzar {Usuario.MaximoIntentosFallidos} intentos fallidos.");
            }

            int intentosRestantes = Usuario.MaximoIntentosFallidos - usuario.IntentosFallidos;
            await RegistrarEventoSeguridadAsync("LOGIN_FALLIDO", usuario.NombreUsuario, direccionIp,
                new { IntentosFallidos = usuario.IntentosFallidos, IntentosRestantes = intentosRestantes });
            return ResultadoOperacion<RespuestaAutenticacionDto>.Fallo(
                $"Credenciales incorrectas. Restan {intentosRestantes} intento(s) antes del bloqueo temporal.");
        }

        // Autenticación exitosa
        usuario.RegistrarAccesoExitoso(ahoraUtc);
        var respuesta = await EmitirParTokensYGuardarAsync(usuario, direccionIp);

        await RegistrarEventoSeguridadAsync("LOGIN_EXITOSO", usuario.NombreUsuario, direccionIp,
            new { Rol = usuario.RolPrincipal, PermisosOtorgados = respuesta.Permisos.Count });

        return ResultadoOperacion<RespuestaAutenticacionDto>.Exito(respuesta);
    }

    public async Task<ResultadoOperacion<RespuestaAutenticacionDto>> RegistrarUsuarioAsync(
        SolicitudRegistroUsuarioDto solicitud,
        string direccionIp)
    {
        var nombreLimpio = solicitud.Username?.Trim() ?? string.Empty;
        if (nombreLimpio.Length < 3 || nombreLimpio.Length > 40)
            return ResultadoOperacion<RespuestaAutenticacionDto>.Fallo("El nombre de usuario debe tener entre 3 y 40 caracteres.");

        var emailLimpio = string.IsNullOrWhiteSpace(solicitud.Email)
            ? $"{nombreLimpio.ToLowerInvariant()}@4me.io"
            : solicitud.Email.Trim().ToLowerInvariant();

        // Validar fortaleza de contraseña (Política OWASP)
        var validacionClave = _validadorContrasena.ValidarFortalezaContrasena(solicitud.Password);
        if (!validacionClave.EsExitoso)
            return ResultadoOperacion<RespuestaAutenticacionDto>.Fallo(validacionClave.MensajeError);

        bool existeUsuario = await _contexto.Usuarios.AnyAsync(u =>
            u.NombreUsuario.ToLower() == nombreLimpio.ToLower() || u.Email.ToLower() == emailLimpio);

        if (existeUsuario)
            return ResultadoOperacion<RespuestaAutenticacionDto>.Fallo("Ya existe una cuenta con ese nombre de usuario o email.");

        // SEGURIDAD CRÍTICA: El registro público SIEMPRE asigna ROL_USUARIO (nunca confía en roles enviados por el cliente)
        var grupoUsuarioBase = await _contexto.GruposPermisos
            .Include(g => g.PermisosSimples)
            .Include(g => g.Subgrupos).ThenInclude(s => s.PermisosSimples)
            .FirstOrDefaultAsync(g => g.Codigo == "ROL_USUARIO");

        var nuevoUsuario = new Usuario
        {
            NombreUsuario = nombreLimpio,
            Email = emailLimpio,
            HashContrasena = _encriptador.EncriptarContrasena(solicitud.Password),
            RolPrincipal = "Usuario",
            Activo = true,
            FechaCreacionUtc = DateTime.UtcNow,
            UltimoAccesoUtc = DateTime.UtcNow
        };

        if (grupoUsuarioBase != null)
        {
            nuevoUsuario.GruposPermisos.Add(grupoUsuarioBase);
        }

        _contexto.Usuarios.Add(nuevoUsuario);
        await _contexto.SaveChangesAsync();

        var respuesta = await EmitirParTokensYGuardarAsync(nuevoUsuario, direccionIp);
        await RegistrarEventoSeguridadAsync("REGISTRO_USUARIO", nuevoUsuario.NombreUsuario, direccionIp,
            new { Email = nuevoUsuario.Email, RolAsignado = nuevoUsuario.RolPrincipal });

        return ResultadoOperacion<RespuestaAutenticacionDto>.Exito(respuesta);
    }

    public async Task<ResultadoOperacion<RespuestaAutenticacionDto>> RenovarTokenAccesoAsync(
        string refreshTokenPlano,
        string direccionIp)
    {
        if (string.IsNullOrWhiteSpace(refreshTokenPlano))
            return ResultadoOperacion<RespuestaAutenticacionDto>.Fallo("El token de refresco es obligatorio.");

        var hashBuscado = _encriptador.CalcularHashSha256(refreshTokenPlano);
        var ahoraUtc = DateTime.UtcNow;

        var tokenAlmacenado = await _contexto.TokensRefresco
            .FirstOrDefaultAsync(t => t.HashToken == hashBuscado);

        if (tokenAlmacenado == null)
            return ResultadoOperacion<RespuestaAutenticacionDto>.Fallo("Sesión inválida. Inicie sesión nuevamente.");

        var usuario = await CargarUsuarioConJerarquiaPermisosAsync(u => u.Id == tokenAlmacenado.UsuarioId);
        if (usuario == null || !usuario.Activo || usuario.EstaBloqueado(ahoraUtc))
            return ResultadoOperacion<RespuestaAutenticacionDto>.Fallo("La cuenta no se encuentra habilitada para renovar sesión.");

        // DETECCIÓN DE ROBO / REUTILIZACIÓN DE REFRESH TOKEN (Estándar OAuth 2.0 / Google)
        if (tokenAlmacenado.FechaRevocacionUtc != null)
        {
            await RevocarTodosLosTokensRefrescoDelUsuarioAsync(usuario.Id);
            await RegistrarEventoSeguridadAsync("ALERTA_REUTILIZACION_TOKEN", usuario.NombreUsuario, direccionIp,
                new { Severidad = "ALTA", Accion = "Todas las sesiones del usuario fueron cerradas por seguridad" });
            return ResultadoOperacion<RespuestaAutenticacionDto>.Fallo(
                "Se detectó reutilización de un token revocado. Todas sus sesiones fueron cerradas por seguridad.");
        }

        if (tokenAlmacenado.FechaExpiracionUtc <= ahoraUtc)
            return ResultadoOperacion<RespuestaAutenticacionDto>.Fallo("La sesión expiró. Por favor inicie sesión nuevamente.");

        // Rotación de Refresh Token: el anterior se marca como revocado y se reemplaza por uno nuevo
        var nuevoRefreshPlano = _generadorJwt.GenerarTokenRefrescoAleatorio();
        var nuevoRefreshHash = _encriptador.CalcularHashSha256(nuevoRefreshPlano);

        tokenAlmacenado.FechaRevocacionUtc = ahoraUtc;
        tokenAlmacenado.ReemplazadoPorHash = nuevoRefreshHash;

        _contexto.TokensRefresco.Add(new TokenRefresco
        {
            UsuarioId = usuario.Id,
            HashToken = nuevoRefreshHash,
            FechaCreacionUtc = ahoraUtc,
            FechaExpiracionUtc = ahoraUtc.AddDays(DiasValidezRefreshToken),
            DireccionIpCreacion = direccionIp
        });

        await _contexto.SaveChangesAsync();

        var (accessToken, _, expiraEnUtc) = _generadorJwt.GenerarTokenAcceso(usuario);

        return ResultadoOperacion<RespuestaAutenticacionDto>.Exito(new RespuestaAutenticacionDto
        {
            Username = usuario.NombreUsuario,
            Email = usuario.Email,
            Role = usuario.RolPrincipal,
            Token = accessToken,
            RefreshToken = nuevoRefreshPlano,
            ExpiraEnUtc = expiraEnUtc,
            Permisos = usuario.ObtenerPermisosEfectivos()
        });
    }

    public async Task<ResultadoOperacion> CerrarSesionAsync(
        string nombreUsuario,
        string? jtiActual,
        DateTime? expiracionTokenUtc,
        string? refreshTokenPlano,
        string direccionIp)
    {
        var ahoraUtc = DateTime.UtcNow;

        // 1. Revocar el Access Token JWT actual en la lista negra del servidor
        if (!string.IsNullOrWhiteSpace(jtiActual))
        {
            bool yaRevocado = await _contexto.TokensRevocados.AnyAsync(t => t.Jti == jtiActual);
            if (!yaRevocado)
            {
                _contexto.TokensRevocados.Add(new TokenRevocado
                {
                    Jti = jtiActual,
                    NombreUsuario = nombreUsuario,
                    FechaRevocacionUtc = ahoraUtc,
                    FechaExpiracionOriginalUtc = expiracionTokenUtc ?? ahoraUtc.AddHours(2),
                    Motivo = "Cierre de sesión voluntario (Logout)"
                });
            }
        }

        // 2. Revocar el Refresh Token asociado si fue enviado
        if (!string.IsNullOrWhiteSpace(refreshTokenPlano))
        {
            var hashRefresh = _encriptador.CalcularHashSha256(refreshTokenPlano);
            var tokenRefresh = await _contexto.TokensRefresco.FirstOrDefaultAsync(t => t.HashToken == hashRefresh);
            if (tokenRefresh != null && tokenRefresh.FechaRevocacionUtc == null)
            {
                tokenRefresh.FechaRevocacionUtc = ahoraUtc;
            }
        }

        await _contexto.SaveChangesAsync();
        await RegistrarEventoSeguridadAsync("LOGOUT", nombreUsuario, direccionIp, new { TokenJwtRevocado = !string.IsNullOrWhiteSpace(jtiActual) });

        return ResultadoOperacion.Exito();
    }

    public async Task<ResultadoOperacion> CambiarContrasenaAsync(
        string nombreUsuario,
        SolicitudCambiarContrasenaDto solicitud,
        string? jtiActual,
        DateTime? expiracionTokenUtc,
        string direccionIp)
    {
        var usuario = await _contexto.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario);
        if (usuario == null)
            return ResultadoOperacion.Fallo("Usuario no encontrado.");

        if (!_encriptador.VerificarContrasena(solicitud.ContrasenaActual, usuario.HashContrasena))
        {
            await RegistrarEventoSeguridadAsync("CAMBIO_CONTRASENA_FALLIDO", usuario.NombreUsuario, direccionIp, new { Motivo = "Contraseña actual incorrecta" });
            return ResultadoOperacion.Fallo("La contraseña actual es incorrecta.");
        }

        if (solicitud.ContrasenaActual == solicitud.ContrasenaNueva)
            return ResultadoOperacion.Fallo("La nueva contraseña debe ser diferente a la actual.");

        var validacion = _validadorContrasena.ValidarFortalezaContrasena(solicitud.ContrasenaNueva);
        if (!validacion.EsExitoso)
            return validacion;

        usuario.HashContrasena = _encriptador.EncriptarContrasena(solicitud.ContrasenaNueva);
        usuario.UltimoCambioContrasenaUtc = DateTime.UtcNow;

        // Por seguridad, revocar todos los Refresh Tokens activos al cambiar clave
        await RevocarTodosLosTokensRefrescoDelUsuarioAsync(usuario.Id);

        if (!string.IsNullOrWhiteSpace(jtiActual))
        {
            bool yaRevocado = await _contexto.TokensRevocados.AnyAsync(t => t.Jti == jtiActual);
            if (!yaRevocado)
            {
                _contexto.TokensRevocados.Add(new TokenRevocado
                {
                    Jti = jtiActual,
                    NombreUsuario = usuario.NombreUsuario,
                    FechaRevocacionUtc = DateTime.UtcNow,
                    FechaExpiracionOriginalUtc = expiracionTokenUtc ?? DateTime.UtcNow.AddHours(2),
                    Motivo = "Cambio de contraseña"
                });
            }
        }

        await _contexto.SaveChangesAsync();
        await RegistrarEventoSeguridadAsync("CAMBIO_CONTRASENA", usuario.NombreUsuario, direccionIp, new { SesionesPreviasRevocadas = true });

        return ResultadoOperacion.Exito();
    }

    public async Task<ResultadoOperacion<string>> SolicitarCodigoRecuperacionAsync(string usernameOEmail, string direccionIp)
    {
        if (string.IsNullOrWhiteSpace(usernameOEmail))
            return ResultadoOperacion<string>.Fallo("Ingrese su usuario o correo electrónico.");

        var clave = usernameOEmail.Trim().ToLowerInvariant();
        var usuario = await _contexto.Usuarios.FirstOrDefaultAsync(u =>
            u.NombreUsuario.ToLower() == clave || u.Email.ToLower() == clave);

        if (usuario == null || !usuario.Activo)
            return ResultadoOperacion<string>.Fallo("No se encontró una cuenta activa asociada a esos datos.");

        // Invalidar códigos previos sin usar
        var codigosPrevios = await _contexto.CodigosRecuperacionClave
            .Where(c => c.UsuarioId == usuario.Id && !c.Utilizado)
            .ToListAsync();
        foreach (var prev in codigosPrevios) prev.Utilizado = true;

        var codigoPlano = _generadorJwt.GenerarCodigoRecuperacionNumerico();
        _contexto.CodigosRecuperacionClave.Add(new CodigoRecuperacionClave
        {
            UsuarioId = usuario.Id,
            HashCodigo = _encriptador.CalcularHashSha256(codigoPlano),
            FechaCreacionUtc = DateTime.UtcNow,
            FechaExpiracionUtc = DateTime.UtcNow.AddMinutes(MinutosValidezCodigoRecuperacion),
            Utilizado = false
        });

        await _contexto.SaveChangesAsync();
        await RegistrarEventoSeguridadAsync("SOLICITUD_RECUPERACION_CLAVE", usuario.NombreUsuario, direccionIp,
            new { ValidezMinutos = MinutosValidezCodigoRecuperacion });

        // En entorno académico sin servidor SMTP se devuelve el código para demostración en vivo
        return ResultadoOperacion<string>.Exito(codigoPlano);
    }

    public async Task<ResultadoOperacion> ConfirmarRecuperacionContrasenaAsync(ConfirmarRecuperacionClaveDto solicitud, string direccionIp)
    {
        var clave = solicitud.UsernameOEmail?.Trim().ToLowerInvariant() ?? string.Empty;
        var usuario = await _contexto.Usuarios.FirstOrDefaultAsync(u =>
            u.NombreUsuario.ToLower() == clave || u.Email.ToLower() == clave);

        if (usuario == null)
            return ResultadoOperacion.Fallo("Datos de recuperación inválidos.");

        var validacion = _validadorContrasena.ValidarFortalezaContrasena(solicitud.ContrasenaNueva);
        if (!validacion.EsExitoso)
            return validacion;

        var hashCodigo = _encriptador.CalcularHashSha256(solicitud.CodigoRecuperacion.Trim());
        var ahoraUtc = DateTime.UtcNow;

        var registroCodigo = await _contexto.CodigosRecuperacionClave
            .OrderByDescending(c => c.FechaCreacionUtc)
            .FirstOrDefaultAsync(c => c.UsuarioId == usuario.Id && c.HashCodigo == hashCodigo);

        if (registroCodigo == null || !registroCodigo.EsValido(ahoraUtc))
            return ResultadoOperacion.Fallo("El código de recuperación es inválido o ha expirado.");

        registroCodigo.Utilizado = true;
        usuario.HashContrasena = _encriptador.EncriptarContrasena(solicitud.ContrasenaNueva);
        usuario.DesbloquearCuenta();
        usuario.UltimoCambioContrasenaUtc = ahoraUtc;

        await RevocarTodosLosTokensRefrescoDelUsuarioAsync(usuario.Id);
        await _contexto.SaveChangesAsync();

        await RegistrarEventoSeguridadAsync("RECUPERACION_CLAVE_EXITOSA", usuario.NombreUsuario, direccionIp, new { CuentaDesbloqueada = true });
        return ResultadoOperacion.Exito();
    }

    public async Task<bool> EstaTokenRevocadoAsync(string jti)
    {
        if (string.IsNullOrWhiteSpace(jti)) return false;
        return await _contexto.TokensRevocados.AsNoTracking().AnyAsync(t => t.Jti == jti);
    }

    private async Task<RespuestaAutenticacionDto> EmitirParTokensYGuardarAsync(Usuario usuario, string direccionIp)
    {
        var (accessToken, _, expiraEnUtc) = _generadorJwt.GenerarTokenAcceso(usuario);
        var refreshTokenPlano = _generadorJwt.GenerarTokenRefrescoAleatorio();

        _contexto.TokensRefresco.Add(new TokenRefresco
        {
            UsuarioId = usuario.Id,
            HashToken = _encriptador.CalcularHashSha256(refreshTokenPlano),
            FechaCreacionUtc = DateTime.UtcNow,
            FechaExpiracionUtc = DateTime.UtcNow.AddDays(DiasValidezRefreshToken),
            DireccionIpCreacion = direccionIp
        });

        await _contexto.SaveChangesAsync();

        return new RespuestaAutenticacionDto
        {
            Username = usuario.NombreUsuario,
            Email = usuario.Email,
            Role = usuario.RolPrincipal,
            Token = accessToken,
            RefreshToken = refreshTokenPlano,
            ExpiraEnUtc = expiraEnUtc,
            Permisos = usuario.ObtenerPermisosEfectivos()
        };
    }

    private async Task RevocarTodosLosTokensRefrescoDelUsuarioAsync(int usuarioId)
    {
        var ahoraUtc = DateTime.UtcNow;
        var tokensActivos = await _contexto.TokensRefresco
            .Where(t => t.UsuarioId == usuarioId && t.FechaRevocacionUtc == null)
            .ToListAsync();

        foreach (var token in tokensActivos)
        {
            token.FechaRevocacionUtc = ahoraUtc;
        }
    }

    private async Task<Usuario?> CargarUsuarioConJerarquiaPermisosAsync(System.Linq.Expressions.Expression<Func<Usuario, bool>> filtro)
    {
        return await _contexto.Usuarios
            .Include(u => u.GruposPermisos)
                .ThenInclude(g => g.PermisosSimples)
            .Include(u => u.GruposPermisos)
                .ThenInclude(g => g.Subgrupos)
                    .ThenInclude(sub => sub.PermisosSimples)
            .FirstOrDefaultAsync(filtro);
    }

    private async Task RegistrarEventoSeguridadAsync(string accion, string nombreUsuario, string direccionIp, object detalle)
    {
        _contexto.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            NombreEntidad = "Seguridad",
            Accion = accion,
            ClavePrimaria = nombreUsuario,
            ValoresAnteriores = string.Empty,
            ValoresNuevos = JsonSerializer.Serialize(detalle),
            NombreUsuario = nombreUsuario,
            DireccionIp = direccionIp,
            FechaHoraUtc = DateTime.UtcNow
        });
        await _contexto.SaveChangesAsync();
    }
}
