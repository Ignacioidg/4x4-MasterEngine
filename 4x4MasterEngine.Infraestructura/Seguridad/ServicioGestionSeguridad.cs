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
/// Servicio Administrativo de Seguridad (Puntos T02 y T03):
/// Gestiona cuentas de usuario (activar/desactivar, desbloquear, cambiar rol, resetear contraseña)
/// y permite administrar dinámicamente el árbol de Roles y Permisos del Patrón Composite.
/// </summary>
public class ServicioGestionSeguridad : IServicioGestionSeguridad
{
    private readonly ContextoBaseDatos _contexto;
    private readonly IEncriptadorContrasena _encriptador;
    private readonly IValidadorPoliticaContrasena _validadorContrasena;

    public ServicioGestionSeguridad(
        ContextoBaseDatos contexto,
        IEncriptadorContrasena encriptador,
        IValidadorPoliticaContrasena validadorContrasena)
    {
        _contexto = contexto;
        _encriptador = encriptador;
        _validadorContrasena = validadorContrasena;
    }

    public async Task<List<UsuarioSeguridadDto>> ListarUsuariosConPermisosAsync()
    {
        var ahoraUtc = DateTime.UtcNow;
        var usuarios = await _contexto.Usuarios
            .AsNoTracking()
            .Include(u => u.GruposPermisos)
                .ThenInclude(g => g.PermisosSimples)
            .Include(u => u.GruposPermisos)
                .ThenInclude(g => g.Subgrupos)
                    .ThenInclude(sub => sub.PermisosSimples)
            .OrderBy(u => u.Id)
            .ToListAsync();

        var vehiculosPorUsuario = await _contexto.Vehiculos
            .AsNoTracking()
            .Where(v => v.UsuarioId != null)
            .GroupBy(v => v.UsuarioId!.Value)
            .Select(g => new { UsuarioId = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(x => x.UsuarioId, x => x.Cantidad);
        var conteoEventos = await _contexto.RegistrosAuditoria
            .AsNoTracking()
            .GroupBy(l => l.NombreUsuario)
            .Select(g => new { NombreUsuario = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(x => x.NombreUsuario, x => x.Cantidad, StringComparer.OrdinalIgnoreCase);

        return usuarios.Select(u =>
        {
            bool bloqueado = u.EstaBloqueado(ahoraUtc);
            string estadoTexto = !u.Activo ? "INACTIVO" : bloqueado ? "BLOQUEADO" : "ACTIVO";

            return new UsuarioSeguridadDto
            {
                Id = u.Id,
                Username = u.NombreUsuario,
                Email = u.Email,
                Role = u.RolPrincipal,
                Activo = u.Activo,
                EstaBloqueado = bloqueado,
                IntentosFallidos = u.IntentosFallidos,
                BloqueadoHastaUtc = u.BloqueadoHastaUtc,
                FechaCreacionUtc = u.FechaCreacionUtc,
                UltimoAccesoUtc = u.UltimoAccesoUtc,
                VehiclesCount = vehiculosPorUsuario.TryGetValue(u.Id, out var vc) ? vc : 0,
                ActionsCount = conteoEventos.TryGetValue(u.NombreUsuario, out var c) ? c : 0,
                Status = estadoTexto,
                Grupos = u.GruposPermisos.Select(g => g.Nombre).ToList(),
                PermisosEfectivos = u.ObtenerPermisosEfectivos()
            };
        }).ToList();
    }

    public async Task<ResultadoOperacion> CambiarEstadoUsuarioAsync(int usuarioId, bool activo, string adminEjecutor, string direccionIp)
    {
        var usuario = await _contexto.Usuarios.FindAsync(usuarioId);
        if (usuario == null)
            return ResultadoOperacion.Fallo("Usuario no encontrado.");

        if (usuario.NombreUsuario.Equals(adminEjecutor, StringComparison.OrdinalIgnoreCase) && !activo)
            return ResultadoOperacion.Fallo("No puede desactivar su propia cuenta de administrador.");

        bool estadoAnterior = usuario.Activo;
        usuario.Activo = activo;

        if (!activo)
        {
            var tokensActivos = await _contexto.TokensRefresco
                .Where(t => t.UsuarioId == usuario.Id && t.FechaRevocacionUtc == null)
                .ToListAsync();
            foreach (var t in tokensActivos) t.FechaRevocacionUtc = DateTime.UtcNow;
        }

        _contexto.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            NombreEntidad = "Seguridad",
            Accion = activo ? "ACTIVAR_USUARIO" : "DESACTIVAR_USUARIO",
            ClavePrimaria = usuario.NombreUsuario,
            ValoresAnteriores = JsonSerializer.Serialize(new { Activo = estadoAnterior }),
            ValoresNuevos = JsonSerializer.Serialize(new { Activo = activo }),
            NombreUsuario = adminEjecutor,
            DireccionIp = direccionIp,
            FechaHoraUtc = DateTime.UtcNow
        });

        await _contexto.SaveChangesAsync();
        return ResultadoOperacion.Exito();
    }

    public async Task<ResultadoOperacion> DesbloquearUsuarioAsync(int usuarioId, string adminEjecutor, string direccionIp)
    {
        var usuario = await _contexto.Usuarios.FindAsync(usuarioId);
        if (usuario == null)
            return ResultadoOperacion.Fallo("Usuario no encontrado.");

        usuario.DesbloquearCuenta();

        _contexto.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            NombreEntidad = "Seguridad",
            Accion = "DESBLOQUEAR_CUENTA",
            ClavePrimaria = usuario.NombreUsuario,
            ValoresNuevos = JsonSerializer.Serialize(new { IntentosFallidos = 0, Bloqueado = false }),
            NombreUsuario = adminEjecutor,
            DireccionIp = direccionIp,
            FechaHoraUtc = DateTime.UtcNow
        });

        await _contexto.SaveChangesAsync();
        return ResultadoOperacion.Exito();
    }

    public async Task<ResultadoOperacion> CambiarGrupoDeUsuarioAsync(int usuarioId, string codigoGrupo, string adminEjecutor, string direccionIp)
    {
        var usuario = await _contexto.Usuarios
            .Include(u => u.GruposPermisos)
            .FirstOrDefaultAsync(u => u.Id == usuarioId);

        if (usuario == null)
            return ResultadoOperacion.Fallo("Usuario no encontrado.");

        var nuevoGrupo = await _contexto.GruposPermisos
            .FirstOrDefaultAsync(g => g.Codigo == codigoGrupo || g.Nombre == codigoGrupo);

        if (nuevoGrupo == null)
            return ResultadoOperacion.Fallo($"El grupo de permisos '{codigoGrupo}' no existe.");

        if (usuario.NombreUsuario.Equals(adminEjecutor, StringComparison.OrdinalIgnoreCase) && nuevoGrupo.Codigo != "ROL_ADMINISTRADOR")
            return ResultadoOperacion.Fallo("No puede quitarse a sí mismo el rol de Administrador.");

        var rolAnterior = usuario.RolPrincipal;
        usuario.GruposPermisos.Clear();
        usuario.GruposPermisos.Add(nuevoGrupo);
        usuario.RolPrincipal = nuevoGrupo.Nombre;

        _contexto.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            NombreEntidad = "Seguridad",
            Accion = "CAMBIO_ROL_GRUPO",
            ClavePrimaria = usuario.NombreUsuario,
            ValoresAnteriores = JsonSerializer.Serialize(new { Rol = rolAnterior }),
            ValoresNuevos = JsonSerializer.Serialize(new { Rol = nuevoGrupo.Nombre, CodigoGrupo = nuevoGrupo.Codigo }),
            NombreUsuario = adminEjecutor,
            DireccionIp = direccionIp,
            FechaHoraUtc = DateTime.UtcNow
        });

        await _contexto.SaveChangesAsync();
        return ResultadoOperacion.Exito();
    }

    public async Task<ResultadoOperacion> ResetearContrasenaPorAdminAsync(int usuarioId, string nuevaContrasena, string adminEjecutor, string direccionIp)
    {
        var usuario = await _contexto.Usuarios.FindAsync(usuarioId);
        if (usuario == null)
            return ResultadoOperacion.Fallo("Usuario no encontrado.");

        var validacion = _validadorContrasena.ValidarFortalezaContrasena(nuevaContrasena);
        if (!validacion.EsExitoso)
            return validacion;

        usuario.HashContrasena = _encriptador.EncriptarContrasena(nuevaContrasena);
        usuario.DesbloquearCuenta();
        usuario.UltimoCambioContrasenaUtc = DateTime.UtcNow;

        var tokensActivos = await _contexto.TokensRefresco
            .Where(t => t.UsuarioId == usuario.Id && t.FechaRevocacionUtc == null)
            .ToListAsync();
        foreach (var t in tokensActivos) t.FechaRevocacionUtc = DateTime.UtcNow;

        _contexto.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            NombreEntidad = "Seguridad",
            Accion = "RESETEO_CONTRASENA_ADMIN",
            ClavePrimaria = usuario.NombreUsuario,
            ValoresNuevos = JsonSerializer.Serialize(new { ReseteadaPor = adminEjecutor, SesionesRevocadas = tokensActivos.Count }),
            NombreUsuario = adminEjecutor,
            DireccionIp = direccionIp,
            FechaHoraUtc = DateTime.UtcNow
        });

        await _contexto.SaveChangesAsync();
        return ResultadoOperacion.Exito();
    }

    public async Task<List<GrupoPermisosDto>> ListarGruposYPermisosAsync()
    {
        var grupos = await _contexto.GruposPermisos
            .AsNoTracking()
            .Include(g => g.PermisosSimples)
            .Include(g => g.Subgrupos)
                .ThenInclude(sub => sub.PermisosSimples)
            .OrderBy(g => g.Id)
            .ToListAsync();

        return grupos.Select(g => new GrupoPermisosDto
        {
            Id = g.Id,
            Codigo = g.Codigo,
            Nombre = g.Nombre,
            Descripcion = g.Descripcion,
            EsRolSistema = g.EsRolSistema,
            PermisosDirectos = g.PermisosSimples.Select(p => p.Codigo).OrderBy(c => c).ToList(),
            SubgruposHeredados = g.Subgrupos.Select(s => s.Nombre).OrderBy(n => n).ToList(),
            PermisosEfectivos = g.ObtenerCodigosPermisosEfectivos().ToList()
        }).ToList();
    }

    public async Task<List<PermisoDto>> ListarCatalogoPermisosAsync()
    {
        return await _contexto.PermisosSimples
            .AsNoTracking()
            .OrderBy(p => p.Modulo)
            .ThenBy(p => p.Codigo)
            .Select(p => new PermisoDto
            {
                Id = p.Id,
                Codigo = p.Codigo,
                Nombre = p.Nombre,
                Modulo = p.Modulo
            })
            .ToListAsync();
    }

    public async Task<ResultadoOperacion> ActualizarPermisosDeGrupoAsync(
        int grupoId,
        List<string> codigosPermisos,
        string adminEjecutor,
        string direccionIp)
    {
        var grupo = await _contexto.GruposPermisos
            .Include(g => g.PermisosSimples)
            .FirstOrDefaultAsync(g => g.Id == grupoId);

        if (grupo == null)
            return ResultadoOperacion.Fallo("Grupo de permisos no encontrado.");

        var codigosNormalizados = codigosPermisos
            .Select(c => c.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        // Protección: el grupo Administrador nunca puede quedarse sin gestión de permisos ni usuarios
        if (grupo.Codigo == "ROL_ADMINISTRADOR")
        {
            if (!codigosNormalizados.Contains("SEGURIDAD_GESTIONAR_PERMISOS"))
                codigosNormalizados.Add("SEGURIDAD_GESTIONAR_PERMISOS");
            if (!codigosNormalizados.Contains("SEGURIDAD_GESTIONAR_USUARIOS"))
                codigosNormalizados.Add("SEGURIDAD_GESTIONAR_USUARIOS");
        }

        var permisosEncontrados = await _contexto.PermisosSimples
            .Where(p => codigosNormalizados.Contains(p.Codigo))
            .ToListAsync();

        var anteriores = grupo.PermisosSimples.Select(p => p.Codigo).OrderBy(c => c).ToList();
        grupo.PermisosSimples.Clear();
        foreach (var permiso in permisosEncontrados)
        {
            grupo.PermisosSimples.Add(permiso);
        }

        _contexto.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            NombreEntidad = "GrupoPermisos",
            Accion = "ACTUALIZAR_PERMISOS_COMPOSITE",
            ClavePrimaria = grupo.Codigo,
            ValoresAnteriores = JsonSerializer.Serialize(anteriores),
            ValoresNuevos = JsonSerializer.Serialize(permisosEncontrados.Select(p => p.Codigo).OrderBy(c => c)),
            NombreUsuario = adminEjecutor,
            DireccionIp = direccionIp,
            FechaHoraUtc = DateTime.UtcNow
        });

        await _contexto.SaveChangesAsync();
        return ResultadoOperacion.Exito();
    }

    public async Task<ResultadoOperacion<GrupoPermisosDto>> CrearGrupoPermisosAsync(
        CrearGrupoPermisosDto dto,
        string adminEjecutor,
        string direccionIp)
    {
        if (string.IsNullOrWhiteSpace(dto.Codigo) || string.IsNullOrWhiteSpace(dto.Nombre))
            return ResultadoOperacion<GrupoPermisosDto>.Fallo("El código y nombre del grupo son obligatorios.");

        var codigo = dto.Codigo.Trim().ToUpperInvariant().Replace(' ', '_');
        if (await _contexto.GruposPermisos.AnyAsync(g => g.Codigo == codigo))
            return ResultadoOperacion<GrupoPermisosDto>.Fallo($"Ya existe un grupo con el código '{codigo}'.");

        var nuevoGrupo = new GrupoPermisos
        {
            Codigo = codigo,
            Nombre = dto.Nombre.Trim(),
            Descripcion = string.IsNullOrWhiteSpace(dto.Descripcion)
                ? $"Perfil personalizado ({dto.Nombre.Trim()})"
                : dto.Descripcion.Trim(),
            EsRolSistema = false
        };

        var codigosPermisos = (dto.CodigosPermisos ?? new List<string>())
            .Select(c => c.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        if (codigosPermisos.Any())
        {
            var permisos = await _contexto.PermisosSimples
                .Where(p => codigosPermisos.Contains(p.Codigo))
                .ToListAsync();
            foreach (var p in permisos)
                nuevoGrupo.AgregarPermiso(p);
        }

        if (!string.IsNullOrWhiteSpace(dto.CodigoSubgrupoHeredado))
        {
            var codigoSub = dto.CodigoSubgrupoHeredado.Trim().ToUpperInvariant();
            var subgrupo = await _contexto.GruposPermisos
                .Include(g => g.PermisosSimples)
                .FirstOrDefaultAsync(g => g.Codigo == codigoSub);
            if (subgrupo != null)
                nuevoGrupo.AgregarSubgrupo(subgrupo);
        }

        _contexto.GruposPermisos.Add(nuevoGrupo);
        _contexto.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            NombreEntidad = "GrupoPermisos",
            Accion = "CREAR_GRUPO_COMPOSITE",
            ClavePrimaria = nuevoGrupo.Codigo,
            ValoresNuevos = JsonSerializer.Serialize(new
            {
                nuevoGrupo.Codigo,
                nuevoGrupo.Nombre,
                SubgrupoHeredado = dto.CodigoSubgrupoHeredado,
                Permisos = codigosPermisos
            }),
            NombreUsuario = adminEjecutor,
            DireccionIp = direccionIp,
            FechaHoraUtc = DateTime.UtcNow
        });

        await _contexto.SaveChangesAsync();

        var resultadoDto = new GrupoPermisosDto
        {
            Id = nuevoGrupo.Id,
            Codigo = nuevoGrupo.Codigo,
            Nombre = nuevoGrupo.Nombre,
            Descripcion = nuevoGrupo.Descripcion,
            EsRolSistema = nuevoGrupo.EsRolSistema,
            PermisosDirectos = nuevoGrupo.PermisosSimples.Select(p => p.Codigo).OrderBy(c => c).ToList(),
            SubgruposHeredados = nuevoGrupo.Subgrupos.Select(s => s.Nombre).OrderBy(n => n).ToList(),
            PermisosEfectivos = nuevoGrupo.ObtenerCodigosPermisosEfectivos().ToList()
        };

        return ResultadoOperacion<GrupoPermisosDto>.Exito(resultadoDto);
    }

    public async Task<ResultadoOperacion> EliminarGrupoPermisosAsync(
        int grupoId,
        string adminEjecutor,
        string direccionIp)
    {
        var grupo = await _contexto.GruposPermisos
            .Include(g => g.Usuarios)
            .Include(g => g.GruposPadres)
            .FirstOrDefaultAsync(g => g.Id == grupoId);

        if (grupo == null)
            return ResultadoOperacion.Fallo("Grupo de permisos no encontrado.");

        if (grupo.EsRolSistema)
            return ResultadoOperacion.Fallo("No se pueden eliminar los roles base del sistema.");

        if (grupo.Usuarios.Any())
            return ResultadoOperacion.Fallo("Reasigne los usuarios asignados a este grupo antes de eliminarlo.");

        grupo.GruposPadres.Clear();
        _contexto.GruposPermisos.Remove(grupo);

        _contexto.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            NombreEntidad = "GrupoPermisos",
            Accion = "ELIMINAR_GRUPO_COMPOSITE",
            ClavePrimaria = grupo.Codigo,
            ValoresAnteriores = JsonSerializer.Serialize(new { grupo.Codigo, grupo.Nombre }),
            NombreUsuario = adminEjecutor,
            DireccionIp = direccionIp,
            FechaHoraUtc = DateTime.UtcNow
        });

        await _contexto.SaveChangesAsync();
        return ResultadoOperacion.Exito();
    }

    public async Task<ResultadoOperacion> EditarDatosUsuarioAsync(
        int usuarioId,
        EditarUsuarioDto dto,
        string adminEjecutor,
        string direccionIp)
    {
        if (string.IsNullOrWhiteSpace(dto.NombreUsuario) || string.IsNullOrWhiteSpace(dto.Email))
            return ResultadoOperacion.Fallo("El nombre de usuario y el email son obligatorios.");

        var nombreNuevo = dto.NombreUsuario.Trim();
        var emailNuevo = dto.Email.Trim().ToLowerInvariant();

        var usuario = await _contexto.Usuarios.FindAsync(usuarioId);
        if (usuario == null)
            return ResultadoOperacion.Fallo("Usuario no encontrado.");

        bool duplicado = await _contexto.Usuarios.AnyAsync(u =>
            u.Id != usuarioId &&
            (u.NombreUsuario.ToLower() == nombreNuevo.ToLower() || u.Email.ToLower() == emailNuevo));

        if (duplicado)
            return ResultadoOperacion.Fallo("Ya existe otro usuario con ese nombre o correo electrónico.");

        usuario.NombreUsuario = nombreNuevo;
        usuario.Email = emailNuevo;

        await _contexto.SaveChangesAsync();
        return ResultadoOperacion.Exito();
    }
}
