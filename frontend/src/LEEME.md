# frontend/src — Interfaz Web SPA (React 19 + TypeScript + Vite)

Todas las carpetas y funciones internas están organizadas por módulo funcional en español.

## Carpetas y Archivos

### 📁 `servicios/`
- **`clienteApi.ts`**: Función `llamarApi()` que adjunta el token JWT Bearer y **renueva automáticamente la sesión con Refresh Token** ante un HTTP 401 sin interrumpir al usuario.

### 📁 `contextos/`
- **`ContextoAutenticacion.tsx`**: Maneja sesión, `iniciarSesion`, `registrarUsuario`, `cerrarSesion` (revoca token en servidor), `cambiarContrasena` y `tienePermiso(codigo)` (evaluado con los permisos Composite del JWT).
- **`ContextoVehiculo.tsx`**: Estado global de vehículos, catálogo, builds y acciones (`crearVehiculo`, `equiparAccesorio`, `guardarConfiguracion`, `registrarTrayecto`, `reiniciarDesgastePorService`, `irATiendaConBusqueda`).

### 📁 `componentes/`
- **`autenticacion/`**: `VistaAutenticacion.tsx` (Login, Registro con medidor de política OWASP, Recuperar Clave con código de 6 dígitos y accesos demo 1-clic) y `ModalCambiarContrasena.tsx`.
- **`estructura/`**: `BarraSuperior.tsx` (rol, contador de permisos Composite, botón Cambiar Clave y Logout real) y `MenuLateral.tsx` (muestra *Seguridad & Admin* según permisos Composite + badge rojo de desgaste crítico).
- **`garaje/`**: `SolapaGaraje.tsx` (Mi Garaje + catálogo NHTSA vPIC + VIN Decoder + alertas críticas).
- **`taller_workbench/`**: `SolapaTallerWorkbench.tsx` (Armado mecánico en vivo con previsualización de reglas Strategy y gestión de builds).
- **`mantenimiento/`**: `SolapaMantenimiento.tsx` (Route Tracker, desgaste ponderado, autonomía restante, reversión de trayectos y botón *Registrar Service 0%*).
- **`tienda/`**: `SolapaTienda.tsx` (Tienda Oficial Mercado Libre Argentina contextualizada al vehículo activo).
- **`administracion/`**: `SolapaAdministracion.tsx` (Gestión de Usuarios y Bloqueos T02, Editor de Permisos Composite T03, Catálogo/Reglas CU08 y Bitácora de Auditoría T06).
- **`comunes/`**: `NotificacionToast.tsx`.

### 📁 `tipos/`
- **`modelos.ts`**: Interfaces TypeScript sincronizadas con los DTOs de la API .NET 9.
