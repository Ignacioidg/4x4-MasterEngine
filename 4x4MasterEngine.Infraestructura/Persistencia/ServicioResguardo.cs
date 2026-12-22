using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Aplicacion.ModelosDatos;
using MasterEngine4x4.Dominio.Entidades;
using MasterEngine4x4.Dominio.Enumeraciones;
using MasterEngine4x4.Dominio.Patrones;
using MasterEngine4x4.Dominio.Seguridad;

namespace MasterEngine4x4.Infraestructura.Persistencia;

/// <summary>
/// Servicio de Resguardo y Restauración completa del sistema (Punto T07):
/// Exporta e importa todas las entidades de Seguridad (Usuarios, Grupos Composite, Permisos)
/// y Negocio (Vehículos, Accesorios, Reglas, Builds, Trayectos, Desgaste y Auditoría) en formato JSON.
/// </summary>
public class ServicioResguardo : IServicioResguardo
{
    private readonly ContextoBaseDatos _contexto;
    private readonly string _carpetaBackups;

    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        WriteIndented = true
    };

    public ServicioResguardo(ContextoBaseDatos contexto)
    {
        _contexto = contexto;
        _carpetaBackups = Path.Combine(Directory.GetCurrentDirectory(), "Backups");
        Directory.CreateDirectory(_carpetaBackups);
    }

    public List<BackupInfoDto> ListarBackups()
    {
        if (!Directory.Exists(_carpetaBackups))
            return new List<BackupInfoDto>();

        var resultado = new List<BackupInfoDto>();
        foreach (var ruta in Directory.GetFiles(_carpetaBackups, "*.json"))
        {
            var info = new FileInfo(ruta);
            string nombreMostrar = Path.GetFileNameWithoutExtension(ruta);
            DateTime fecha = info.CreationTimeUtc;

            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(ruta));
                if (doc.RootElement.TryGetProperty("Nombre", out var propNombre) && propNombre.ValueKind == JsonValueKind.String)
                    nombreMostrar = propNombre.GetString() ?? nombreMostrar;
                if (doc.RootElement.TryGetProperty("FechaCreacionUtc", out var propFecha) && propFecha.TryGetDateTime(out var dt))
                    fecha = dt;
            }
            catch
            {
                // Si el archivo no tiene cabecera JSON estándar, se usa el nombre de archivo
            }

            resultado.Add(new BackupInfoDto
            {
                Archivo = info.Name,
                Nombre = nombreMostrar,
                FechaCreacionUtc = fecha,
                TamanoBytes = info.Length
            });
        }

        return resultado.OrderByDescending(b => b.FechaCreacionUtc).ToList();
    }

    public async Task<ResultadoOperacion<BackupInfoDto>> GenerarBackupAsync(string nombre, string adminEjecutor, string direccionIp)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            return ResultadoOperacion<BackupInfoDto>.Fallo("Debe ingresar un nombre para el backup.");

        var nombreLimpio = nombre.Trim();
        var ahoraUtc = DateTime.UtcNow;

        var permisos = await _contexto.PermisosSimples.AsNoTracking().ToListAsync();
        var grupos = await _contexto.GruposPermisos
            .AsNoTracking()
            .Include(g => g.PermisosSimples)
            .Include(g => g.Subgrupos)
            .ToListAsync();
        var usuarios = await _contexto.Usuarios
            .AsNoTracking()
            .Include(u => u.GruposPermisos)
            .ToListAsync();
        var accesorios = await _contexto.Accesorios.AsNoTracking().ToListAsync();
        var reglas = await _contexto.ReglasCompatibilidad.AsNoTracking().ToListAsync();
        var vehiculos = await _contexto.Vehiculos
            .AsNoTracking()
            .Include(v => v.AccesoriosEquipados)
            .Include(v => v.ComponentesDesgaste)
            .Include(v => v.Trayectos)
            .ToListAsync();
        var builds = await _contexto.ConfiguracionesBuild
            .AsNoTracking()
            .Include(b => b.Accesorios)
            .ToListAsync();
        var auditoria = await _contexto.RegistrosAuditoria.AsNoTracking().ToListAsync();

        var snapshot = new SnapshotSistema
        {
            Nombre = nombreLimpio,
            FechaCreacionUtc = ahoraUtc,
            PermisosSimples = permisos.Select(p => new PermisoBackup
            {
                Id = p.Id,
                Codigo = p.Codigo,
                Nombre = p.Nombre,
                Descripcion = p.Descripcion,
                Modulo = p.Modulo
            }).ToList(),
            GruposPermisos = grupos.Select(g => new GrupoBackup
            {
                Id = g.Id,
                Codigo = g.Codigo,
                Nombre = g.Nombre,
                Descripcion = g.Descripcion,
                EsRolSistema = g.EsRolSistema,
                PermisosIds = g.PermisosSimples.Select(p => p.Id).ToList(),
                SubgruposIds = g.Subgrupos.Select(s => s.Id).ToList()
            }).ToList(),
            Usuarios = usuarios.Select(u => new UsuarioBackup
            {
                Id = u.Id,
                NombreUsuario = u.NombreUsuario,
                Email = u.Email,
                HashContrasena = u.HashContrasena,
                RolPrincipal = u.RolPrincipal,
                Activo = u.Activo,
                IntentosFallidos = u.IntentosFallidos,
                BloqueadoHastaUtc = u.BloqueadoHastaUtc,
                FechaCreacionUtc = u.FechaCreacionUtc,
                UltimoAccesoUtc = u.UltimoAccesoUtc,
                UltimoCambioContrasenaUtc = u.UltimoCambioContrasenaUtc,
                GruposIds = u.GruposPermisos.Select(g => g.Id).ToList()
            }).ToList(),
            Accesorios = accesorios.Select(a => new AccesorioBackup
            {
                Id = a.Id,
                Nombre = a.Nombre,
                Descripcion = a.Descripcion,
                Precio = a.Precio,
                Categoria = a.Categoria
            }).ToList(),
            ReglasCompatibilidad = reglas.Select(r => new ReglaBackup
            {
                Id = r.Id,
                ComponenteOrigenId = r.ComponenteOrigenId,
                ComponenteDestinoId = r.ComponenteDestinoId,
                Tipo = (int)r.Tipo
            }).ToList(),
            Vehiculos = vehiculos.Select(v => new VehiculoBackup
            {
                Id = v.Id,
                UsuarioId = v.UsuarioId,
                Marca = v.Marca,
                Modelo = v.Modelo,
                Anio = v.Anio,
                Patente = v.Patente,
                KilometrajeInicial = v.KilometrajeInicial,
                KilometrajeActual = v.KilometrajeActual,
                TrimId = v.TrimId,
                AccesoriosEquipadosIds = v.AccesoriosEquipados.Select(a => a.Id).ToList(),
                ComponentesDesgaste = v.ComponentesDesgaste.Select(c => new ComponenteBackup
                {
                    Id = c.Id,
                    VehiculoId = c.VehiculoId,
                    Nombre = c.Nombre,
                    DesgasteAcumulado = c.DesgasteAcumulado,
                    VidaUtilKmEquivalentes = c.VidaUtilKmEquivalentes,
                    KilometrosSeverosAcumulados = c.KilometrosSeverosAcumulados
                }).ToList(),
                Trayectos = v.Trayectos.Select(t => new TrayectoBackup
                {
                    Id = t.Id,
                    VehiculoId = t.VehiculoId,
                    Kilometros = t.Kilometros,
                    Suelo = (int)t.Suelo,
                    Fecha = t.Fecha
                }).ToList()
            }).ToList(),
            Builds = builds.Select(b => new BuildBackup
            {
                Id = b.Id,
                Nombre = b.Nombre,
                VehiculoId = b.VehiculoId,
                AccesoriosIds = b.Accesorios.Select(a => a.Id).ToList()
            }).ToList(),
            RegistrosAuditoria = auditoria.Select(l => new AuditoriaBackup
            {
                Id = l.Id,
                NombreEntidad = l.NombreEntidad,
                Accion = l.Accion,
                ClavePrimaria = l.ClavePrimaria,
                ValoresAnteriores = l.ValoresAnteriores,
                ValoresNuevos = l.ValoresNuevos,
                NombreUsuario = l.NombreUsuario,
                DireccionIp = l.DireccionIp,
                FechaHoraUtc = l.FechaHoraUtc
            }).ToList()
        };

        string slug = Regex.Replace(nombreLimpio.ToLowerInvariant(), @"[^a-z0-9_-]+", "_").Trim('_');
        if (string.IsNullOrWhiteSpace(slug)) slug = "backup";
        string nombreArchivo = $"{ahoraUtc:yyyyMMdd_HHmmss}_{slug}.json";
        string rutaCompleta = Path.Combine(_carpetaBackups, nombreArchivo);

        string json = JsonSerializer.Serialize(snapshot, OpcionesJson);
        await File.WriteAllTextAsync(rutaCompleta, json);

        _contexto.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            NombreEntidad = "ResguardoT07",
            Accion = "GENERAR_BACKUP",
            ClavePrimaria = nombreArchivo,
            ValoresNuevos = JsonSerializer.Serialize(new { Nombre = nombreLimpio, Archivo = nombreArchivo }),
            NombreUsuario = adminEjecutor,
            DireccionIp = direccionIp,
            FechaHoraUtc = DateTime.UtcNow
        });
        await _contexto.SaveChangesAsync();

        var infoArchivo = new FileInfo(rutaCompleta);
        return ResultadoOperacion<BackupInfoDto>.Exito(new BackupInfoDto
        {
            Archivo = nombreArchivo,
            Nombre = nombreLimpio,
            FechaCreacionUtc = ahoraUtc,
            TamanoBytes = infoArchivo.Length
        });
    }

    public async Task<ResultadoOperacion> RestaurarBackupAsync(string archivo, string adminEjecutor, string direccionIp)
    {
        if (string.IsNullOrWhiteSpace(archivo))
            return ResultadoOperacion.Fallo("Debe seleccionar un backup para restaurar.");

        string nombreSeguro = Path.GetFileName(archivo.Trim());
        string rutaCompleta = Path.Combine(_carpetaBackups, nombreSeguro);
        if (!File.Exists(rutaCompleta))
            return ResultadoOperacion.Fallo("El archivo de backup seleccionado no existe.");

        SnapshotSistema? snapshot;
        try
        {
            string json = await File.ReadAllTextAsync(rutaCompleta);
            snapshot = JsonSerializer.Deserialize<SnapshotSistema>(json);
            if (snapshot == null)
                return ResultadoOperacion.Fallo("El archivo de backup está vacío o corrupto.");
        }
        catch (Exception ex)
        {
            return ResultadoOperacion.Fallo($"No se pudo leer el backup: {ex.Message}");
        }

        _contexto.OmitirAuditoriaTemporal = true;
        _contexto.ChangeTracker.Clear();

        bool esSqlServer = _contexto.Database.IsSqlServer();
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();
        try
        {
            // 1. Vaciar tablas en orden seguro de claves foráneas
            if (esSqlServer)
            {
                await _contexto.Database.ExecuteSqlRawAsync(@"
                    DELETE FROM ConfiguracionesBuildAccesorios;
                    DELETE FROM ConfiguracionesBuild;
                    DELETE FROM VehiculosAccesoriosEquipados;
                    DELETE FROM Trayectos;
                    DELETE FROM ComponentesDesgaste;
                    DELETE FROM Vehiculos;
                    DELETE FROM ReglasCompatibilidad;
                    DELETE FROM Accesorios;
                    DELETE FROM UsuariosGruposPermisos;
                    DELETE FROM GruposPermisosJerarquia;
                    DELETE FROM GruposPermisosSimples;
                    DELETE FROM CodigosRecuperacionClave;
                    DELETE FROM TokensRefresco;
                    DELETE FROM Usuarios;
                    DELETE FROM GruposPermisos;
                    DELETE FROM PermisosSimples;
                    DELETE FROM RegistrosAuditoria;
                ");
            }

            // 2. Restaurar PermisosSimples
            var mapaPermisos = new Dictionary<int, PermisoSimple>();
            await InsertarConIdentidadAsync("PermisosSimples", esSqlServer, async () =>
            {
                foreach (var p in snapshot.PermisosSimples)
                {
                    var ent = new PermisoSimple
                    {
                        Id = p.Id,
                        Codigo = p.Codigo,
                        Nombre = p.Nombre,
                        Descripcion = p.Descripcion,
                        Modulo = p.Modulo
                    };
                    mapaPermisos[p.Id] = ent;
                    _contexto.PermisosSimples.Add(ent);
                }
                await _contexto.SaveChangesAsync();
            });

            // 3. Restaurar GruposPermisos + permisos directos + jerarquía Composite
            var mapaGrupos = new Dictionary<int, GrupoPermisos>();
            await InsertarConIdentidadAsync("GruposPermisos", esSqlServer, async () =>
            {
                foreach (var g in snapshot.GruposPermisos)
                {
                    var ent = new GrupoPermisos
                    {
                        Id = g.Id,
                        Codigo = g.Codigo,
                        Nombre = g.Nombre,
                        Descripcion = g.Descripcion,
                        EsRolSistema = g.EsRolSistema
                    };
                    mapaGrupos[g.Id] = ent;
                    _contexto.GruposPermisos.Add(ent);
                }
                await _contexto.SaveChangesAsync();
            });

            foreach (var g in snapshot.GruposPermisos)
            {
                var ent = mapaGrupos[g.Id];
                foreach (var pid in g.PermisosIds)
                {
                    if (mapaPermisos.TryGetValue(pid, out var p)) ent.PermisosSimples.Add(p);
                }
                foreach (var sid in g.SubgruposIds)
                {
                    if (mapaGrupos.TryGetValue(sid, out var s)) ent.Subgrupos.Add(s);
                }
            }
            await _contexto.SaveChangesAsync();

            // 4. Restaurar Usuarios + asignación a Grupos
            await InsertarConIdentidadAsync("Usuarios", esSqlServer, async () =>
            {
                foreach (var u in snapshot.Usuarios)
                {
                    var ent = new Usuario
                    {
                        Id = u.Id,
                        NombreUsuario = u.NombreUsuario,
                        Email = u.Email,
                        HashContrasena = u.HashContrasena,
                        RolPrincipal = u.RolPrincipal,
                        Activo = u.Activo,
                        IntentosFallidos = u.IntentosFallidos,
                        BloqueadoHastaUtc = u.BloqueadoHastaUtc,
                        FechaCreacionUtc = u.FechaCreacionUtc,
                        UltimoAccesoUtc = u.UltimoAccesoUtc,
                        UltimoCambioContrasenaUtc = u.UltimoCambioContrasenaUtc
                    };
                    foreach (var gid in u.GruposIds)
                    {
                        if (mapaGrupos.TryGetValue(gid, out var grp)) ent.GruposPermisos.Add(grp);
                    }
                    _contexto.Usuarios.Add(ent);
                }
                await _contexto.SaveChangesAsync();
            });

            // 5. Restaurar Accesorios y ReglasCompatibilidad
            var mapaAccesorios = new Dictionary<int, Accesorio>();
            await InsertarConIdentidadAsync("Accesorios", esSqlServer, async () =>
            {
                foreach (var a in snapshot.Accesorios)
                {
                    var ent = new Accesorio
                    {
                        Id = a.Id,
                        Nombre = a.Nombre,
                        Descripcion = a.Descripcion,
                        Precio = a.Precio,
                        Categoria = a.Categoria
                    };
                    mapaAccesorios[a.Id] = ent;
                    _contexto.Accesorios.Add(ent);
                }
                await _contexto.SaveChangesAsync();
            });

            await InsertarConIdentidadAsync("ReglasCompatibilidad", esSqlServer, async () =>
            {
                foreach (var r in snapshot.ReglasCompatibilidad)
                {
                    _contexto.ReglasCompatibilidad.Add(new ReglaCompatibilidad
                    {
                        Id = r.Id,
                        ComponenteOrigenId = r.ComponenteOrigenId,
                        ComponenteDestinoId = r.ComponenteDestinoId,
                        Tipo = (TipoRegla)r.Tipo
                    });
                }
                await _contexto.SaveChangesAsync();
            });

            // 6. Restaurar Vehículos, ComponentesDesgaste y Trayectos
            await InsertarConIdentidadAsync("Vehiculos", esSqlServer, async () =>
            {
                foreach (var v in snapshot.Vehiculos)
                {
                    var ent = new Vehiculo
                    {
                        Id = v.Id,
                        UsuarioId = v.UsuarioId,
                        Marca = v.Marca,
                        Modelo = v.Modelo,
                        Anio = v.Anio,
                        Patente = v.Patente,
                        KilometrajeInicial = v.KilometrajeInicial,
                        KilometrajeActual = v.KilometrajeActual,
                        TrimId = v.TrimId
                    };
                    foreach (var aid in v.AccesoriosEquipadosIds)
                    {
                        if (mapaAccesorios.TryGetValue(aid, out var acc)) ent.AccesoriosEquipados.Add(acc);
                    }
                    _contexto.Vehiculos.Add(ent);
                }
                await _contexto.SaveChangesAsync();
            });

            await InsertarConIdentidadAsync("ComponentesDesgaste", esSqlServer, async () =>
            {
                foreach (var v in snapshot.Vehiculos)
                {
                    foreach (var c in v.ComponentesDesgaste)
                    {
                        _contexto.ComponentesDesgaste.Add(new ComponenteDesgaste
                        {
                            Id = c.Id,
                            VehiculoId = c.VehiculoId,
                            Nombre = c.Nombre,
                            DesgasteAcumulado = c.DesgasteAcumulado,
                            VidaUtilKmEquivalentes = c.VidaUtilKmEquivalentes,
                            KilometrosSeverosAcumulados = c.KilometrosSeverosAcumulados
                        });
                    }
                }
                await _contexto.SaveChangesAsync();
            });

            await InsertarConIdentidadAsync("Trayectos", esSqlServer, async () =>
            {
                foreach (var v in snapshot.Vehiculos)
                {
                    foreach (var t in v.Trayectos)
                    {
                        _contexto.Trayectos.Add(new Trayecto
                        {
                            Id = t.Id,
                            VehiculoId = t.VehiculoId,
                            Kilometros = t.Kilometros,
                            Suelo = (TipoSuelo)t.Suelo,
                            Fecha = t.Fecha
                        });
                    }
                }
                await _contexto.SaveChangesAsync();
            });

            // 7. Restaurar ConfiguracionesBuild
            await InsertarConIdentidadAsync("ConfiguracionesBuild", esSqlServer, async () =>
            {
                foreach (var b in snapshot.Builds)
                {
                    var ent = new ConfiguracionBuild
                    {
                        Id = b.Id,
                        Nombre = b.Nombre,
                        VehiculoId = b.VehiculoId
                    };
                    foreach (var aid in b.AccesoriosIds)
                    {
                        if (mapaAccesorios.TryGetValue(aid, out var acc)) ent.Accesorios.Add(acc);
                    }
                    _contexto.ConfiguracionesBuild.Add(ent);
                }
                await _contexto.SaveChangesAsync();
            });

            // 8. Restaurar RegistrosAuditoria históricos
            await InsertarConIdentidadAsync("RegistrosAuditoria", esSqlServer, async () =>
            {
                foreach (var l in snapshot.RegistrosAuditoria)
                {
                    _contexto.RegistrosAuditoria.Add(new RegistroAuditoria
                    {
                        Id = l.Id,
                        NombreEntidad = l.NombreEntidad,
                        Accion = l.Accion,
                        ClavePrimaria = l.ClavePrimaria,
                        ValoresAnteriores = l.ValoresAnteriores,
                        ValoresNuevos = l.ValoresNuevos,
                        NombreUsuario = l.NombreUsuario,
                        DireccionIp = l.DireccionIp,
                        FechaHoraUtc = l.FechaHoraUtc
                    });
                }
                await _contexto.SaveChangesAsync();
            });

            await transaccion.CommitAsync();
        }
        catch (Exception ex)
        {
            await transaccion.RollbackAsync();
            return ResultadoOperacion.Fallo($"Error al restaurar backup: {ex.Message}");
        }
        finally
        {
            _contexto.OmitirAuditoriaTemporal = false;
        }

        _contexto.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            NombreEntidad = "ResguardoT07",
            Accion = "RESTAURAR_BACKUP",
            ClavePrimaria = nombreSeguro,
            ValoresNuevos = JsonSerializer.Serialize(new { Snapshot = snapshot.Nombre, Archivo = nombreSeguro }),
            NombreUsuario = adminEjecutor,
            DireccionIp = direccionIp,
            FechaHoraUtc = DateTime.UtcNow
        });
        await _contexto.SaveChangesAsync();

        return ResultadoOperacion.Exito();
    }

    private async Task InsertarConIdentidadAsync(string tabla, bool esSqlServer, Func<Task> accion)
    {
        if (esSqlServer)
        {
            await _contexto.Database.ExecuteSqlRawAsync($"SET IDENTITY_INSERT [{tabla}] ON");
        }
        try
        {
            await accion();
        }
        finally
        {
            if (esSqlServer)
            {
                await _contexto.Database.ExecuteSqlRawAsync($"SET IDENTITY_INSERT [{tabla}] OFF");
            }
        }
    }

    private class SnapshotSistema
    {
        public string Nombre { get; set; } = string.Empty;
        public DateTime FechaCreacionUtc { get; set; }
        public List<PermisoBackup> PermisosSimples { get; set; } = new();
        public List<GrupoBackup> GruposPermisos { get; set; } = new();
        public List<UsuarioBackup> Usuarios { get; set; } = new();
        public List<AccesorioBackup> Accesorios { get; set; } = new();
        public List<ReglaBackup> ReglasCompatibilidad { get; set; } = new();
        public List<VehiculoBackup> Vehiculos { get; set; } = new();
        public List<BuildBackup> Builds { get; set; } = new();
        public List<AuditoriaBackup> RegistrosAuditoria { get; set; } = new();
    }

    private class PermisoBackup { public int Id { get; set; } public string Codigo { get; set; } = ""; public string Nombre { get; set; } = ""; public string Descripcion { get; set; } = ""; public string Modulo { get; set; } = ""; }
    private class GrupoBackup { public int Id { get; set; } public string Codigo { get; set; } = ""; public string Nombre { get; set; } = ""; public string Descripcion { get; set; } = ""; public bool EsRolSistema { get; set; } public List<int> PermisosIds { get; set; } = new(); public List<int> SubgruposIds { get; set; } = new(); }
    private class UsuarioBackup { public int Id { get; set; } public string NombreUsuario { get; set; } = ""; public string Email { get; set; } = ""; public string HashContrasena { get; set; } = ""; public string RolPrincipal { get; set; } = ""; public bool Activo { get; set; } public int IntentosFallidos { get; set; } public DateTime? BloqueadoHastaUtc { get; set; } public DateTime FechaCreacionUtc { get; set; } public DateTime? UltimoAccesoUtc { get; set; } public DateTime? UltimoCambioContrasenaUtc { get; set; } public List<int> GruposIds { get; set; } = new(); }
    private class AccesorioBackup { public int Id { get; set; } public string Nombre { get; set; } = ""; public string Descripcion { get; set; } = ""; public decimal Precio { get; set; } public string Categoria { get; set; } = ""; }
    private class ReglaBackup { public int Id { get; set; } public int ComponenteOrigenId { get; set; } public int ComponenteDestinoId { get; set; } public int Tipo { get; set; } }
    private class VehiculoBackup { public int Id { get; set; } public int? UsuarioId { get; set; } public string Marca { get; set; } = ""; public string Modelo { get; set; } = ""; public int Anio { get; set; } public string Patente { get; set; } = ""; public double KilometrajeInicial { get; set; } public double KilometrajeActual { get; set; } public string TrimId { get; set; } = ""; public List<int> AccesoriosEquipadosIds { get; set; } = new(); public List<ComponenteBackup> ComponentesDesgaste { get; set; } = new(); public List<TrayectoBackup> Trayectos { get; set; } = new(); }
    private class ComponenteBackup { public int Id { get; set; } public int VehiculoId { get; set; } public string Nombre { get; set; } = ""; public double DesgasteAcumulado { get; set; } public double VidaUtilKmEquivalentes { get; set; } public double KilometrosSeverosAcumulados { get; set; } }
    private class TrayectoBackup { public int Id { get; set; } public int VehiculoId { get; set; } public double Kilometros { get; set; } public int Suelo { get; set; } public DateTime Fecha { get; set; } }
    private class BuildBackup { public int Id { get; set; } public string Nombre { get; set; } = ""; public int VehiculoId { get; set; } public List<int> AccesoriosIds { get; set; } = new(); }
    private class AuditoriaBackup { public int Id { get; set; } public string NombreEntidad { get; set; } = ""; public string Accion { get; set; } = ""; public string ClavePrimaria { get; set; } = ""; public string ValoresAnteriores { get; set; } = ""; public string ValoresNuevos { get; set; } = ""; public string NombreUsuario { get; set; } = ""; public string DireccionIp { get; set; } = ""; public DateTime FechaHoraUtc { get; set; } }
}
