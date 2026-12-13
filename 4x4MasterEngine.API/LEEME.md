# 4x4MasterEngine.API — Capa Web REST, Middlewares OWASP y Host SPA (Capa 4)

Punto de entrada del backend .NET 9 y servidor unificado del frontend React (`wwwroot`).

## Carpetas y Archivos

### 📁 `Controladores/` (Todos los métodos nombrados por su acción exacta en español)
- **`AutenticacionController.cs`** (`/api/auth`): `IniciarSesion`, `RegistrarUsuario`, `RenovarToken`, `CerrarSesion`, `CambiarContrasena`, `SolicitarRecuperacionContrasena`, `ConfirmarRecuperacionContrasena`, `ObtenerMiPerfil`. Protegido con **Rate Limiting** (`20 req/min por IP`).
- **`SeguridadController.cs`** (`/api/seguridad`): `ListarUsuarios`, `CambiarEstadoUsuario`, `DesbloquearUsuario`, `CambiarGrupoUsuario`, `ResetearContrasenaUsuario`, `ListarGruposYPermisos`, `ListarCatalogoPermisos`, `ActualizarPermisosDeGrupo`.
- **`AuditoriaController.cs`** (`/api/audit`): `ObtenerRegistrosAuditoria`, `ObtenerResumenUsuarios` (protegidos con `[RequierePermiso("AUDITORIA_VER")]`).
- **`VehiculosController.cs`** (`/api/vehiculos`): `ListarVehiculos`, `ObtenerVehiculoPorId`, `CrearVehiculo`, `ActualizarVehiculo`, `EliminarVehiculo`, `EquiparAccesorio`, `DesequiparAccesorio`, `GuardarConfiguracion`, `CargarConfiguracion`, `RenombrarConfiguracion`, `EliminarConfiguracion`.
- **`AccesoriosController.cs`** (`/api/accesorios`): `ListarAccesorios`, `CrearAccesorio`, `ListarReglasCompatibilidad`, `CrearReglaCompatibilidad`, `EliminarReglaCompatibilidad`.
- **`MantenimientoController.cs`** (`/api/maintenance`): `RegistrarTrayecto`, `EliminarTrayecto`, `ReiniciarDesgastePorService`, `ObtenerEstadoDesgaste`.
- **`CatalogoExternoController.cs`** (`/api/catalog`): `ObtenerAnios`, `ObtenerMarcas`, `ObtenerModelos`, `ObtenerVersiones`, `DecodificarChasisVin`.
- **`TiendaController.cs`** (`/api/store`): `BuscarRepuestosEnTienda`.

### 📁 `Middlewares/` (⭐ Patrón Chain of Responsibility)
- **`MiddlewareCabecerasSeguridad.cs`**: Agrega cabeceras OWASP (`X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, `Permissions-Policy`, `Cache-Control: no-store` en `/api`).
- **`MiddlewareManejoErrores.cs`**: Captura excepciones de forma centralizada sin filtrar *stack traces* internos.

### 📁 `SeguridadWeb/`
- **`RequierePermisoAttribute.cs`**: Atributo `[RequierePermiso("...")]` que exige que el token JWT contenga el permiso atómico resuelto por el **Patrón Composite**.
- **`ServicioUsuarioActual.cs`**: Extrae usuario autenticado, IP y `jti` del `HttpContext`.

### 📄 `Program.cs`
Configura inyección de dependencias, **JWT Bearer con verificación de tokens revocados en `OnTokenValidated`**, **Rate Limiter**, pipeline de middlewares y seed inicial de SQL Server (`4x4MasterEngineDb_V2`).
