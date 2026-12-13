# 4x4MasterEngine.Pruebas — Pruebas Unitarias Automatizadas (xUnit)

Ejecutar desde la raíz con `dotnet test` (17 pruebas automatizadas).

## Archivos
- **`PruebasSeguridad.cs`**:
  - Verifica que `EncriptadorContrasenaPbkdf2` genere *salt* aleatorio único, produzca hashes distintos para la misma clave y valide correctamente.
  - Verifica los 6 casos de la política OWASP de contraseñas (`ValidadorPoliticaContrasena`).
  - Verifica el **Patrón Composite** (`GrupoPermisos` heredando subgrupos recursivamente y previniendo ciclos infinitos).
  - Verifica el bloqueo anti fuerza bruta tras 5 intentos fallidos y el desbloqueo administrativo.
- **`PruebasMotorCompatibilidad.cs`**: Verifica el **Patrón Strategy** en `MotorReglasCompatibilidad` (requisito faltante, incompatibilidad física y configuración válida).
- **`PruebasMantenimiento.cs`**: Verifica los 4 coeficientes de terreno (`1.0x`, `1.5x`, `2.0x`, `2.5x`) y el cálculo de desgaste acumulado + incremento de odómetro.
