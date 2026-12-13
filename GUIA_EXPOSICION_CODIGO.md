# Guía Maestra de Exposición de Código — 4x4 MasterEngine (UAI)

Este índice resume la arquitectura en **Clean Architecture**, los **6 Patrones de Diseño implementados** y el **Módulo de Seguridad de Grado Producción** para defender el proyecto paso a paso ante el profesor.

---

## 1. Mapa Rápido de Carpetas (Todo en Español)

| Carpeta / Proyecto | Capa | Qué contiene adentro | Guía rápida |
| :--- | :---: | :--- | :--- |
| **`4x4MasterEngine.Dominio`** | 1 (Núcleo) | Entidades puras, **Patrón Composite de Seguridad**, Enumeraciones y `ResultadoOperacion` | `4x4MasterEngine.Dominio/LEEME.md` |
| **`4x4MasterEngine.Aplicacion`** | 2 (Negocio) | Contratos, DTOs, **Patrón Strategy**, **Patrón Factory Method** y servicios de dominio | `4x4MasterEngine.Aplicacion/LEEME.md` |
| **`4x4MasterEngine.Infraestructura`** | 3 (Técnica) | SQL Server (`ContextoBaseDatos`), **Patrón Repository**, **Seguridad PBKDF2/JWT**, **Patrón Adapter** | `4x4MasterEngine.Infraestructura/LEEME.md` |
| **`4x4MasterEngine.API`** | 4 (Web) | Controladores REST protegidos con `[RequierePermiso]`, **Middlewares OWASP** y `Program.cs` | `4x4MasterEngine.API/LEEME.md` |
| **`4x4MasterEngine.Pruebas`** | 5 (QA) | 17 Pruebas Unitarias xUnit (Seguridad, Compatibilidad y Mantenimiento) | `4x4MasterEngine.Pruebas/LEEME.md` |
| **`frontend/src`** | SPA Web | Interfaz React 19 + TypeScript organizada por solapa funcional en español | `frontend/src/LEEME.md` |

---

## 2. Los 6 Patrones de Diseño Implementados (Punto T01)

1. **Composite (GoF Estructural)** — `4x4MasterEngine.Dominio/Seguridad/` (`ComponentePermiso`, `PermisoSimple`, `GrupoPermisos`)
   - *Por qué es útil:* Permite agrupar permisos atómicos y subgrupos jerárquicos en un árbol (ej. `ROL_ADMINISTRADOR` hereda todo `ROL_USUARIO` + permisos de administración). `TienePermiso(codigo)` evalúa recursivamente con protección contra ciclos.
2. **Strategy (GoF Comportamiento)** — `4x4MasterEngine.Aplicacion/Patrones/EstrategiasCompatibilidad/` (`IEstrategiaReglaCompatibilidad`, `EstrategiaRequisito`, `EstrategiaIncompatibilidad`)
   - *Por qué es útil:* Elimina `if/else` rígidos dentro de `MotorReglasCompatibilidad`. Si mañana se agrega una regla de "peso máximo de suspensión", solo se crea una nueva estrategia sin tocar el motor (*Open/Closed Principle*).
3. **Adapter (GoF Estructural)** — `4x4MasterEngine.Infraestructura/AdaptadoresExternos/` (`AdaptadorMercadoLibre`, `AdaptadorCatalogoNhtsa`)
   - *Por qué es útil:* Aísla al sistema de los formatos JSON externos de Mercado Libre y NHTSA vPIC, sumando caché concurrente y catálogo de respaldo automático si falla una API externa.
4. **Factory Method + Result Pattern (GoF Creacional)** — `FabricaVehiculo4x4.cs` y `ResultadoOperacion.cs`
   - *Por qué es útil:* Garantiza que todo vehículo nuevo nazca con sus 3 componentes críticos de desgaste inicializados y que las validaciones devuelvan resultados explícitos (`Exito()` / `Fallo()`) sin usar excepciones como control de flujo.
5. **Repository + Unit of Work / Interceptor de Auditoría (Arquitectural)** — `4x4MasterEngine.Infraestructura/Repositorios/` y `ContextoBaseDatos.cs`
   - *Por qué es útil:* Desacopla SQL Server y audita automáticamente cada `INSERT/UPDATE/DELETE` enmascarando propiedades sensibles (`HashContrasena`, `HashToken`) como `[PROTEGIDO]`.
6. **Chain of Responsibility (GoF Comportamiento)** — `4x4MasterEngine.API/Middlewares/` y `Program.cs`
   - *Por qué es útil:* Cada petición HTTP atraviesa una cadena ordenada de defensas: `MiddlewareCabecerasSeguridad` (OWASP) $\rightarrow$ `MiddlewareManejoErrores` $\rightarrow$ `RateLimiter` $\rightarrow$ `JwtBearer + Validación de Revocación` $\rightarrow$ `[RequierePermiso]`.

---

## 3. Checklist del Módulo de Seguridad (Para mostrarle al Profesor)

- **Credenciales Demo precargadas** (respetan la política OWASP):
  - **Administrador:** usuario `admin` / clave `Admin123!`
  - **Usuario Común:** usuario `user` / clave `User123!`
- **Puntos técnicos clave para destacar en la defensa oral:**
  1. **Hash PBKDF2-HMAC-SHA256 (100.000 iteraciones + Salt aleatorio de 128 bits + `FixedTimeEquals`)** en `EncriptadorContrasenaPbkdf2.cs`.
  2. **Anti-Escalada de Privilegios:** El registro público (`RegistrarUsuarioAsync`) SIEMPRE asigna `ROL_USUARIO`; solo un administrador con permiso `SEGURIDAD_GESTIONAR_USUARIOS` puede promover roles.
  3. **Access Token JWT (30 min) + Refresh Token con Rotación y Detección de Robo:** Si un atacante reutiliza un Refresh Token ya rotado, el servidor cierra automáticamente TODAS las sesiones de esa cuenta y registra `ALERTA_REUTILIZACION_TOKEN`.
  4. **Logout Real en Servidor:** El `jti` del JWT se inserta en `TokensRevocados` y se valida en `JwtBearerEvents.OnTokenValidated` en cada petición.
  5. **Bloqueo Anti Fuerza Bruta + Rate Limiting:** 5 fallos consecutivos bloquean la cuenta 15 minutos (`BloqueadoHastaUtc`) + límite de 20 peticiones/minuto por IP en `/api/auth/*`.
  6. **Gestión Completa de Claves y Usuarios (T02/T03):** Cambiar clave propia, recuperar clave con código criptográfico temporal de 6 dígitos, activar/desactivar usuarios, desbloquear cuentas y editar permisos Composite desde la solapa **Seguridad & Admin**.
  7. **Auditoría con Enmascaramiento (T06):** Registra `LOGIN_EXITOSO`, `LOGIN_FALLIDO`, `CUENTA_BLOQUEADA`, `LOGOUT`, `CAMBIO_CONTRASENA`, `ACTUALIZAR_PERMISOS_COMPOSITE` con IP y nunca expone hashes ni tokens.
