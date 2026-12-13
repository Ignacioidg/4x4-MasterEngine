# 4x4MasterEngine.Infraestructura — Base de Datos, Criptografía y APIs Externas (Capa 3)

Implementa los contratos técnicos de persistencia en SQL Server, criptografía de seguridad y consumo de servicios externos.

## Carpetas y Archivos

### 📁 `Seguridad/` (⭐ Módulo Estrella de Seguridad)
- **`EncriptadorContrasenaPbkdf2.cs`**: Hasheo **PBKDF2-HMAC-SHA256** con **100.000 iteraciones**, **Salt aleatorio de 128 bits** por contraseña y comparación en tiempo constante (`CryptographicOperations.FixedTimeEquals`) contra *Timing Attacks*. También provee `CalcularHashSha256` para guardar Refresh Tokens y códigos de recuperación hasheados.
- **`GeneradorTokenJwt.cs`**: Firma tokens JWT (`HMAC-SHA256`) con identificador único `jti` e inyecta los claims `"permiso"` resueltos por el árbol **Composite**. También genera Refresh Tokens criptográficos de 256 bits.
- **`ServicioAutenticacion.cs`**:
  - `IniciarSesionAsync`: Controla cuenta inactiva, bloqueo tras 5 intentos fallidos (15 min) y audita cada evento con IP.
  - `RegistrarUsuarioAsync`: Valida política OWASP y **siempre asigna `ROL_USUARIO`** (impide escalada de privilegios).
  - `RenovarTokenAccesoAsync`: Rotación de Refresh Tokens + **detección de reutilización de token robado** (cierra todas las sesiones si alguien reusa un token revocado).
  - `CerrarSesionAsync`: Logout real en servidor insertando el `jti` en `TokensRevocados`.
  - `CambiarContrasenaAsync`, `SolicitarCodigoRecuperacionAsync`, `ConfirmarRecuperacionContrasenaAsync`.
- **`ServicioGestionSeguridad.cs`**: Gestión administrativa (T02 y T03): activar/desactivar cuentas, desbloquear cuentas bloqueadas, cambiar rol/grupo, resetear clave y editar los permisos de los grupos **Composite**.

### 📁 `Persistencia/` (⭐ Unit of Work + Interceptor de Auditoría con Enmascaramiento)
- **`ContextoBaseDatos.cs`**: DbContext de EF Core. Intercepta `SaveChangesAsync()` para auditar `INSERT/UPDATE/DELETE` y **enmascara como `[PROTEGIDO]`** cualquier propiedad sensible (`HashContrasena`, `HashToken`, `HashCodigo`).
- **`InicializadorBaseDatos.cs`**: Carga el árbol Composite (`ROL_USUARIO` y `ROL_ADMINISTRADOR`), usuarios demo (`admin`/`Admin123!` y `user`/`User123!`), catálogo inicial y Jeep demo.

### 📁 `Repositorios/` (⭐ Patrón Repository)
- **`RepositorioGenerico.cs`** y **`RepositoriosDominio.cs`**: Encapsulan las consultas a SQL Server.

### 📁 `AdaptadoresExternos/` (⭐ Patrón Adapter - GoF Estructural)
- **`AdaptadorCatalogoNhtsa.cs`**: Adapta la API gubernamental NHTSA vPIC + decodificador VIN con caché concurrente en memoria (`ConcurrentDictionary`).
- **`AdaptadorMercadoLibre.cs`**: Adapta OAuth 2.0 y búsqueda MLA de Mercado Libre Argentina con catálogo de respaldo resiliente.
