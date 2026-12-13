# 4x4MasterEngine.Aplicacion — Reglas de Negocio y Contratos (Capa 2)

Contiene la lógica de negocio pura, los contratos (interfaces) para invertir dependencias (**Dependency Inversion Principle**) y los patrones **Strategy** y **Factory Method**.

## Carpetas y Archivos

### 📁 `Contratos/`
- **`IContratosSeguridad.cs`**: Interfaces de `IEncriptadorContrasena`, `IValidadorPoliticaContrasena`, `IGeneradorTokenJwt`, `IUsuarioActual`, `IServicioAutenticacion` y `IServicioGestionSeguridad`.
- **`IContratosServicios.cs`**: Interfaces del motor de compatibilidad, seguimiento de mantenimiento, presupuesto, catálogo NHTSA y tienda Mercado Libre.
- **`IRepositorioGenerico.cs`** y **`IRepositoriosDominio.cs`**: Contratos del **Patrón Repository**.

### 📁 `Patrones/EstrategiasCompatibilidad/` (⭐ Patrón Strategy - GoF Comportamiento)
- **`IEstrategiaReglaCompatibilidad.cs`**: Interfaz común para evaluar un tipo de regla mecánica.
- **`EstrategiaRequisito.cs`**: Verifica que si se equipa el accesorio origen, el destino obligatorio también esté presente.
- **`EstrategiaIncompatibilidad.cs`**: Bloquea combinaciones mutuamente excluyentes en ambos sentidos.

### 📁 `Patrones/Fabricas/` (⭐ Patrón Factory Method - GoF Creacional)
- **`FabricaVehiculo4x4.cs`**: Método `CrearVehiculoConMonitoreoBase(dto)`. Garantiza que todo vehículo nuevo nazca con sus 3 componentes críticos de desgaste (Suspensión, Neumáticos, Frenos).

### 📁 `Servicios/`
- **`MotorReglasCompatibilidad.cs`**: Contexto del Patrón Strategy. Método principal: `ValidarCompatibilidadAccesorios(...)`.
- **`ServicioSeguimientoMantenimiento.cs`**: Métodos `ObtenerCoeficienteSeveridad`, `RegistrarTrayectoYCalcularDesgaste` y `RevertirTrayectoYDesgaste`.
- **`ValidadorPoliticaContrasena.cs`**: Método `ValidarFortalezaContrasena` (política OWASP: $\ge 8$ caracteres, mayúscula, minúscula, número y símbolo).
- **`ServicioPresupuesto.cs`**: Método `CalcularPresupuestoTotal`.

### 📁 `ModelosDatos/` y 📁 `Excepciones/`
- DTOs claros por módulo (`AutenticacionDtos`, `SeguridadDtos`, `VehiculoDtos`, `AccesorioDtos`, `CatalogoExternoDtos`) y excepciones tipadas (`ExcepcionReglaNegocio`, `ExcepcionSeguridad`).
