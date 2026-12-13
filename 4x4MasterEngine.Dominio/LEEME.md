# 4x4MasterEngine.Dominio — Núcleo del Negocio (Capa 1)

Esta capa es el corazón puro del sistema (**Clean Architecture**): **no depende de ninguna base de datos, framework ni librería externa**.

## Carpetas y Archivos

### 📁 `Entidades/`
- **`Vehiculo.cs`**: Camioneta base registrada en el garaje (marca, modelo, año, patente, kilometraje, accesorios equipados, desgaste, trayectos y builds).
- **`Accesorio.cs`**: Pieza off-road del catálogo con sus relaciones de reglas de compatibilidad.
- **`ReglaCompatibilidad.cs`**: Regla mecánica entre un accesorio origen y destino (`Requisito` o `Incompatibilidad`).
- **`ConfiguracionBuild.cs`**: Proyecto / build guardada de un vehículo con su lista N:M de accesorios.
- **`Trayecto.cs`**: Ruta recorrida por un vehículo con kilómetros reales y `TipoSuelo`.
- **`ComponenteDesgaste.cs`**: Pieza monitoreada (Frenos, Amortiguadores, Neumáticos). Métodos: `AplicarDesgaste`, `RevertirDesgaste`, `ReiniciarPorService`, `RequiereReemplazo` ($\ge 80\%$).
- **`RegistroAuditoria.cs`**: Evento inmutable de trazabilidad (entidad, acción, valores anteriores/nuevos, usuario, IP, fecha UTC).

### 📁 `Seguridad/` (⭐ Patrón Composite)
- **`ComponentePermiso.cs`**: Clase abstracta base del **Patrón Composite (GoF Estructural)**. Define `TienePermiso(codigo)` y `ObtenerCodigosPermisosEfectivos()`.
- **`PermisoSimple.cs`**: Hoja (*Leaf*) del Composite. Representa un permiso atómico (ej. `AUDITORIA_VER`).
- **`GrupoPermisos.cs`**: Compuesto (*Composite*). Agrupa `PermisosSimples` y `Subgrupos` heredados recursivamente con protección anti-ciclos. Ejemplo: `Administrador` hereda `Usuario`.
- **`CatalogoPermisos.cs`**: Constantes de los 10 permisos atómicos del sistema.
- **`Usuario.cs`**: Identidad del usuario con bloqueo anti fuerza bruta (`RegistrarIntentoFallido`, `EstaBloqueado`, `DesbloquearCuenta`), baja lógica (`Activo`) y evaluación de permisos (`TienePermiso`, `ObtenerPermisosEfectivos`).
- **`TokenRefresco.cs`**: Refresh Token almacenado solo como hash SHA-256 con soporte de rotación y revocación.
- **`TokenRevocado.cs`**: Lista negra de JWT (`jti`) para cierre de sesión real en servidor.
- **`CodigoRecuperacionClave.cs`**: Código temporal de 6 dígitos (hasheado, 15 min de vida) para recuperar contraseña.

### 📁 `Enumeraciones/`
- **`TipoRegla.cs`**: `Requisito = 1`, `Incompatibilidad = 2`.
- **`TipoSuelo.cs`**: `Asfalto = 1`, `Barro = 2`, `Arena = 3`, `Piedra = 4`.

### 📁 `Patrones/` (⭐ Result Pattern + Factory Method)
- **`ResultadoOperacion.cs`**: Devuelve `Exito()` o `Fallo(mensaje)` sin lanzar excepciones para validaciones esperadas.
