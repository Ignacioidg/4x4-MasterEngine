using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Dominio.Entidades;
using MasterEngine4x4.Dominio.Seguridad;

namespace MasterEngine4x4.Infraestructura.Persistencia;

/// <summary>
/// Contexto principal de Entity Framework Core (SQL Server).
/// Implementa Unit of Work e intercepta SaveChanges para auditar automáticamente
/// los cambios en entidades críticas enmascarando siempre datos sensibles (hashes y tokens).
/// </summary>
public class ContextoBaseDatos : DbContext
{
    private readonly IUsuarioActual _usuarioActual;
    public bool OmitirAuditoriaTemporal { get; set; }

    private static readonly HashSet<string> PropiedadesSensibles = new(StringComparer.OrdinalIgnoreCase)
    {
        nameof(Usuario.HashContrasena),
        nameof(TokenRefresco.HashToken),
        nameof(TokenRefresco.ReemplazadoPorHash),
        nameof(CodigoRecuperacionClave.HashCodigo)
    };

    public ContextoBaseDatos(
        DbContextOptions<ContextoBaseDatos> opciones,
        IUsuarioActual usuarioActual) : base(opciones)
    {
        _usuarioActual = usuarioActual;
    }

    // Módulo de Seguridad (Identidad, Composite de Permisos y Tokens)
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<PermisoSimple> PermisosSimples => Set<PermisoSimple>();
    public DbSet<GrupoPermisos> GruposPermisos => Set<GrupoPermisos>();
    public DbSet<TokenRefresco> TokensRefresco => Set<TokenRefresco>();
    public DbSet<TokenRevocado> TokensRevocados => Set<TokenRevocado>();
    public DbSet<CodigoRecuperacionClave> CodigosRecuperacionClave => Set<CodigoRecuperacionClave>();

    // Módulo de Negocio 4x4
    public DbSet<Vehiculo> Vehiculos => Set<Vehiculo>();
    public DbSet<ConfiguracionBuild> ConfiguracionesBuild => Set<ConfiguracionBuild>();
    public DbSet<Accesorio> Accesorios => Set<Accesorio>();
    public DbSet<ReglaCompatibilidad> ReglasCompatibilidad => Set<ReglaCompatibilidad>();
    public DbSet<Trayecto> Trayectos => Set<Trayecto>();
    public DbSet<ComponenteDesgaste> ComponentesDesgaste => Set<ComponenteDesgaste>();

    // Módulo de Auditoría
    public DbSet<RegistroAuditoria> RegistrosAuditoria => Set<RegistroAuditoria>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // --- Seguridad y Patrón Composite ---
        modelBuilder.Entity<Usuario>(entidad =>
        {
            entidad.HasKey(u => u.Id);
            entidad.HasIndex(u => u.NombreUsuario).IsUnique();
            entidad.HasIndex(u => u.Email).IsUnique();

            entidad.HasMany(u => u.GruposPermisos)
                .WithMany(g => g.Usuarios)
                .UsingEntity("UsuariosGruposPermisos");
        });

        modelBuilder.Entity<PermisoSimple>(entidad =>
        {
            entidad.HasKey(p => p.Id);
            entidad.HasIndex(p => p.Codigo).IsUnique();
        });

        modelBuilder.Entity<GrupoPermisos>(entidad =>
        {
            entidad.HasKey(g => g.Id);
            entidad.HasIndex(g => g.Codigo).IsUnique();

            entidad.HasMany(g => g.PermisosSimples)
                .WithMany(p => p.Grupos)
                .UsingEntity("GruposPermisosSimples");

            // Relación recursiva del Patrón Composite (Un grupo puede heredar subgrupos)
            entidad.HasMany(g => g.Subgrupos)
                .WithMany(g => g.GruposPadres)
                .UsingEntity<Dictionary<string, object>>(
                    "GruposPermisosJerarquia",
                    derecha => derecha
                        .HasOne<GrupoPermisos>()
                        .WithMany()
                        .HasForeignKey("SubgrupoId")
                        .OnDelete(DeleteBehavior.Restrict),
                    izquierda => izquierda
                        .HasOne<GrupoPermisos>()
                        .WithMany()
                        .HasForeignKey("GrupoPadreId")
                        .OnDelete(DeleteBehavior.Restrict),
                    tablaUnion =>
                    {
                        tablaUnion.HasKey("GrupoPadreId", "SubgrupoId");
                    });
        });

        modelBuilder.Entity<TokenRefresco>(entidad =>
        {
            entidad.HasKey(t => t.Id);
            entidad.HasIndex(t => t.HashToken).IsUnique();
            entidad.HasOne(t => t.Usuario)
                .WithMany(u => u.TokensRefresco)
                .HasForeignKey(t => t.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TokenRevocado>(entidad =>
        {
            entidad.HasKey(t => t.Id);
            entidad.HasIndex(t => t.Jti).IsUnique();
        });

        modelBuilder.Entity<CodigoRecuperacionClave>(entidad =>
        {
            entidad.HasKey(c => c.Id);
            entidad.HasOne(c => c.Usuario)
                .WithMany()
                .HasForeignKey(c => c.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // --- Negocio 4x4 ---
        modelBuilder.Entity<Vehiculo>(entidad =>
        {
            entidad.HasKey(v => v.Id);

            entidad.HasOne(v => v.Propietario)
                .WithMany()
                .HasForeignKey(v => v.UsuarioId)
                .OnDelete(DeleteBehavior.SetNull);

            entidad.HasMany(v => v.AccesoriosEquipados)
                .WithMany()
                .UsingEntity("VehiculosAccesoriosEquipados");

            entidad.HasMany(v => v.ComponentesDesgaste)
                .WithOne()
                .HasForeignKey(cd => cd.VehiculoId)
                .OnDelete(DeleteBehavior.Cascade);

            entidad.HasMany(v => v.Trayectos)
                .WithOne()
                .HasForeignKey(t => t.VehiculoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ConfiguracionBuild>(entidad =>
        {
            entidad.HasKey(b => b.Id);

            entidad.HasOne(b => b.Vehiculo)
                .WithMany(v => v.Builds)
                .HasForeignKey(b => b.VehiculoId)
                .OnDelete(DeleteBehavior.Cascade);

            entidad.HasMany(b => b.Accesorios)
                .WithMany(a => a.ConfiguracionesBuild)
                .UsingEntity("ConfiguracionesBuildAccesorios");
        });

        modelBuilder.Entity<Accesorio>(entidad =>
        {
            entidad.HasKey(a => a.Id);
            entidad.Property(a => a.Precio).HasPrecision(18, 2);
        });

        modelBuilder.Entity<ReglaCompatibilidad>(entidad =>
        {
            entidad.HasKey(r => r.Id);

            entidad.HasOne(r => r.ComponenteOrigen)
                .WithMany(a => a.ReglasComoOrigen)
                .HasForeignKey(r => r.ComponenteOrigenId)
                .OnDelete(DeleteBehavior.Restrict);

            entidad.HasOne(r => r.ComponenteDestino)
                .WithMany(a => a.ReglasComoDestino)
                .HasForeignKey(r => r.ComponenteDestinoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Trayecto>().HasKey(t => t.Id);
        modelBuilder.Entity<ComponenteDesgaste>().HasKey(c => c.Id);
        modelBuilder.Entity<RegistroAuditoria>().HasKey(a => a.Id);
    }

    public override int SaveChanges()
    {
        RegistrarAuditoriaAutomatica();
        return base.SaveChanges();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        RegistrarAuditoriaAutomatica();
        return await base.SaveChangesAsync(cancellationToken);
    }

    private void RegistrarAuditoriaAutomatica()
    {
        if (OmitirAuditoriaTemporal) return;

        ChangeTracker.DetectChanges();
        var entradasAuditoria = new List<EntradaAuditoriaTemporal>();
        var nombreUsuario = _usuarioActual?.NombreUsuario ?? "Sistema";
        var direccionIp = _usuarioActual?.DireccionIp ?? "local";

        foreach (var entry in ChangeTracker.Entries())
        {
            // No auditar la propia tabla de auditoría, tokens efímeros ni diccionarios internos N:M
            if (entry.Entity is RegistroAuditoria
                || entry.Entity is TokenRefresco
                || entry.Entity is TokenRevocado
                || entry.Entity is CodigoRecuperacionClave
                || entry.Entity is Dictionary<string, object>
                || entry.State == EntityState.Detached
                || entry.State == EntityState.Unchanged)
            {
                continue;
            }

            var entrada = new EntradaAuditoriaTemporal(entry)
            {
                NombreEntidad = entry.Entity.GetType().Name,
                NombreUsuario = nombreUsuario,
                DireccionIp = direccionIp
            };

            foreach (var propiedad in entry.Properties)
            {
                string nombrePropiedad = propiedad.Metadata.Name;
                if (propiedad.Metadata.IsPrimaryKey())
                {
                    entrada.Claves[nombrePropiedad] = propiedad.CurrentValue;
                    continue;
                }

                bool esSensible = PropiedadesSensibles.Contains(nombrePropiedad);
                object? valorActualSeguro = esSensible ? "[PROTEGIDO]" : propiedad.CurrentValue;
                object? valorAnteriorSeguro = esSensible ? "[PROTEGIDO]" : propiedad.OriginalValue;

                switch (entry.State)
                {
                    case EntityState.Added:
                        entrada.ValoresNuevos[nombrePropiedad] = valorActualSeguro;
                        break;
                    case EntityState.Deleted:
                        entrada.ValoresAnteriores[nombrePropiedad] = valorAnteriorSeguro;
                        break;
                    case EntityState.Modified:
                        if (propiedad.IsModified)
                        {
                            entrada.ValoresAnteriores[nombrePropiedad] = valorAnteriorSeguro;
                            entrada.ValoresNuevos[nombrePropiedad] = valorActualSeguro;
                        }
                        break;
                }
            }

            entradasAuditoria.Add(entrada);
        }

        foreach (var entrada in entradasAuditoria)
        {
            RegistrosAuditoria.Add(entrada.ConvertirARegistroAuditoria());
        }
    }
}

internal class EntradaAuditoriaTemporal
{
    public EntradaAuditoriaTemporal(EntityEntry entry)
    {
        Entry = entry;
    }

    public EntityEntry Entry { get; }
    public string NombreEntidad { get; set; } = string.Empty;
    public string NombreUsuario { get; set; } = string.Empty;
    public string DireccionIp { get; set; } = "local";
    public Dictionary<string, object?> Claves { get; } = new();
    public Dictionary<string, object?> ValoresAnteriores { get; } = new();
    public Dictionary<string, object?> ValoresNuevos { get; } = new();

    public RegistroAuditoria ConvertirARegistroAuditoria()
    {
        return new RegistroAuditoria
        {
            NombreEntidad = NombreEntidad,
            NombreUsuario = NombreUsuario,
            DireccionIp = DireccionIp,
            FechaHoraUtc = DateTime.UtcNow,
            ClavePrimaria = JsonSerializer.Serialize(Claves),
            Accion = Entry.State switch
            {
                EntityState.Added => "INSERT",
                EntityState.Deleted => "DELETE",
                EntityState.Modified => "UPDATE",
                _ => "DESCONOCIDO"
            },
            ValoresAnteriores = ValoresAnteriores.Count == 0 ? string.Empty : JsonSerializer.Serialize(ValoresAnteriores),
            ValoresNuevos = ValoresNuevos.Count == 0 ? string.Empty : JsonSerializer.Serialize(ValoresNuevos)
        };
    }
}
