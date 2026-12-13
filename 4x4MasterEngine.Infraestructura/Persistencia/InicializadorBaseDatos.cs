using Microsoft.EntityFrameworkCore;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Aplicacion.Patrones.Fabricas;
using MasterEngine4x4.Dominio.Entidades;
using MasterEngine4x4.Dominio.Enumeraciones;
using MasterEngine4x4.Dominio.Seguridad;

namespace MasterEngine4x4.Infraestructura.Persistencia;

/// <summary>
/// Carga los datos iniciales obligatorios del sistema (Seed):
/// 1. Árbol de permisos y roles del Patrón Composite (PermisosSimples + GruposPermisos jerárquicos).
/// 2. Usuarios demo con contraseñas fuertes PBKDF2-SHA256 (admin / Admin123! y user / User123!).
/// 3. Catálogo inicial de accesorios, reglas mecánicas y Jeep Wrangler Rubicon demo.
/// </summary>
public static class InicializadorBaseDatos
{
    public static void InicializarDatosSemilla(ContextoBaseDatos contexto, IEncriptadorContrasena encriptador)
    {
        // 1. Seed de Permisos Atómicos (Hojas del Patrón Composite)
        if (!contexto.PermisosSimples.Any())
        {
            foreach (var (codigo, nombre, modulo) in CatalogoPermisos.Todos)
            {
                contexto.PermisosSimples.Add(new PermisoSimple
                {
                    Codigo = codigo,
                    Nombre = nombre,
                    Descripcion = $"Permiso atómico para {nombre.ToLowerInvariant()}",
                    Modulo = modulo
                });
            }
            contexto.SaveChanges();
        }

        // 2. Seed de Grupos/Roles Jerárquicos (Compuestos del Patrón Composite)
        if (!contexto.GruposPermisos.Any())
        {
            var todosLosPermisos = contexto.PermisosSimples.ToDictionary(p => p.Codigo, StringComparer.OrdinalIgnoreCase);

            var grupoUsuario = new GrupoPermisos
            {
                Codigo = "ROL_USUARIO",
                Nombre = "Usuario",
                Descripcion = "Propietario 4x4: acceso completo a Garaje, Build Workbench, Route Tracker y Tienda Oficial.",
                EsRolSistema = true
            };

            grupoUsuario.AgregarPermiso(todosLosPermisos[CatalogoPermisos.GarajeVer]);
            grupoUsuario.AgregarPermiso(todosLosPermisos[CatalogoPermisos.GarajeGestionar]);
            grupoUsuario.AgregarPermiso(todosLosPermisos[CatalogoPermisos.WorkbenchUsar]);
            grupoUsuario.AgregarPermiso(todosLosPermisos[CatalogoPermisos.WorkbenchGuardarBuild]);
            grupoUsuario.AgregarPermiso(todosLosPermisos[CatalogoPermisos.MantenimientoRegistrar]);
            grupoUsuario.AgregarPermiso(todosLosPermisos[CatalogoPermisos.TiendaConsultar]);

            var grupoAdministrador = new GrupoPermisos
            {
                Codigo = "ROL_ADMINISTRADOR",
                Nombre = "Administrador",
                Descripcion = "Administrador del sistema: hereda todos los permisos de Usuario (Composite) + Catálogo CU08, Auditoría y Seguridad.",
                EsRolSistema = true
            };

            // Patrón Composite en acción: Administrador hereda el subgrupo Usuario
            grupoAdministrador.AgregarSubgrupo(grupoUsuario);
            grupoAdministrador.AgregarPermiso(todosLosPermisos[CatalogoPermisos.CatalogoAdministrar]);
            grupoAdministrador.AgregarPermiso(todosLosPermisos[CatalogoPermisos.AuditoriaVer]);
            grupoAdministrador.AgregarPermiso(todosLosPermisos[CatalogoPermisos.SeguridadGestionarUsuarios]);
            grupoAdministrador.AgregarPermiso(todosLosPermisos[CatalogoPermisos.SeguridadGestionarPermisos]);

            contexto.GruposPermisos.AddRange(grupoUsuario, grupoAdministrador);
            contexto.SaveChanges();
        }

        // 3. Seed de Usuarios Iniciales con Hash PBKDF2-HMAC-SHA256 + Salt
        if (!contexto.Usuarios.Any())
        {
            var grupoAdmin = contexto.GruposPermisos.First(g => g.Codigo == "ROL_ADMINISTRADOR");
            var grupoUser = contexto.GruposPermisos.First(g => g.Codigo == "ROL_USUARIO");

            var usuarioAdmin = new Usuario
            {
                NombreUsuario = "admin",
                Email = "admin@4me.io",
                HashContrasena = encriptador.EncriptarContrasena("Admin123!"),
                RolPrincipal = "Administrador",
                Activo = true,
                FechaCreacionUtc = DateTime.UtcNow
            };
            usuarioAdmin.GruposPermisos.Add(grupoAdmin);

            var usuarioComun = new Usuario
            {
                NombreUsuario = "user",
                Email = "user@4me.io",
                HashContrasena = encriptador.EncriptarContrasena("User123!"),
                RolPrincipal = "Usuario",
                Activo = true,
                FechaCreacionUtc = DateTime.UtcNow
            };
            usuarioComun.GruposPermisos.Add(grupoUser);

            contexto.Usuarios.AddRange(usuarioAdmin, usuarioComun);
            contexto.SaveChanges();
        }

        // 4. Seed de Accesorios, Reglas Mecánicas y Vehículo Base
        if (!contexto.Accesorios.Any())
        {
            var neum37 = new Accesorio { Nombre = "Neumatico de 37 pulgadas MaxClaw", Descripcion = "Neumáticos off-road extremos de 37 pulgadas.", Precio = 450.00m, Categoria = "Neumatico" };
            var susp4 = new Accesorio { Nombre = "Suspension Reforzada de 4 pulgadas ToughDog", Descripcion = "Kit de suspensión de 4 pulgadas para trabajo pesado.", Precio = 1200.00m, Categoria = "Suspension" };
            var neum35 = new Accesorio { Nombre = "Neumatico de 35 pulgadas TrailRunner", Descripcion = "Neumáticos todoterreno de 35 pulgadas.", Precio = 350.00m, Categoria = "Neumatico" };
            var susp2 = new Accesorio { Nombre = "Suspension de 2 pulgadas IronMan", Descripcion = "Kit de suspensión estándar de 2 pulgadas.", Precio = 800.00m, Categoria = "Suspension" };
            var paragolpes = new Accesorio { Nombre = "Paragolpes Off-road de Acero Rhino", Descripcion = "Paragolpes delantero de acero de alta resistencia.", Precio = 750.00m, Categoria = "Paragolpes" };
            var winch = new Accesorio { Nombre = "Malacate / Winch Warn 12000 lbs", Descripcion = "Winch de rescate con cable sintético de 12000 lbs.", Precio = 600.00m, Categoria = "Winch" };

            contexto.Accesorios.AddRange(neum37, susp4, neum35, susp2, paragolpes, winch);
            contexto.SaveChanges();

            contexto.ReglasCompatibilidad.AddRange(
                new ReglaCompatibilidad { ComponenteOrigenId = neum37.Id, ComponenteDestinoId = susp4.Id, Tipo = TipoRegla.Requisito },
                new ReglaCompatibilidad { ComponenteOrigenId = neum37.Id, ComponenteDestinoId = susp2.Id, Tipo = TipoRegla.Incompatibilidad },
                new ReglaCompatibilidad { ComponenteOrigenId = winch.Id, ComponenteDestinoId = paragolpes.Id, Tipo = TipoRegla.Requisito }
            );
            contexto.SaveChanges();

            var propietarioDemo = contexto.Usuarios.FirstOrDefault(u => u.NombreUsuario == "user");
            var jeep = new Vehiculo
            {
                UsuarioId = propietarioDemo?.Id,
                Marca = "Jeep",
                Modelo = "Wrangler Rubicon",
                Anio = 2022,
                Patente = "AF370ME",
                TrimId = "Rubicon [4WD / 4x4 (Alta y Baja)]",
                KilometrajeInicial = 25000,
                KilometrajeActual = 25000,
                ComponentesDesgaste = FabricaVehiculo4x4.CrearComponentesDesgastePorDefecto()
            };

            contexto.Vehiculos.Add(jeep);
            contexto.SaveChanges();
        }
    }
}
