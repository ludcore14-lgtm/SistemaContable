# SistemaContable

Sistema contable con API ASP.NET Core (.NET 10), SQL Server y frontend React.

## Ejecución local

Desde PowerShell en la carpeta del repositorio:

```powershell
sqllocaldb info MSSQLLocalDB
dotnet run --project backend/SistemaContable.Api -- --urls http://localhost:5036
```

En otra terminal:

```powershell
cd frontend/sistema-contable
$env:VITE_API_URL = 'http://localhost:5036'
npm run dev -- --host localhost
```

La clave JWT se configura fuera del repositorio mediante los secretos de usuario del proyecto o la variable de entorno `Jwt__Key`. No incluir contraseñas ni tokens en archivos versionados.

La conexión habitual es `(localdb)\MSSQLLocalDB`. El 24/09/2026 se comprobó que el alias funciona en la terminal del usuario, mientras el entorno de herramientas reportaba un estado diferente. Para ese entorno se utilizó temporalmente el canal local de la instancia activa mediante `ConnectionStrings__DefaultConnection`, sin cambiar `appsettings.json`. El canal cambia al reiniciar SQL Server: no guardar un nombre de canal fijo como conexión permanente.

## Inventario

- Catálogos separados de artículos, unidades de medida y bodegas.
- Entradas, salidas y traslados con auditoría e idempotencia.
- `PermiteDecimales` controla las cantidades admitidas por unidad.
- Ajustes físicos por cantidad nueva y correcciones atómicas entre bodegas.
- Historial de ajustes con filtros por artículo y bodega y páginas de 50 registros.
- `inventario.ajustes.ver` permite consultar historial, opciones y existencias.
- `inventario.ajustes.crear` permite registrar ajustes; la pantalla requiere consulta para abrirse.
- Super Usuario conserva el bypass de permisos dentro de la empresa de su sesión.
- Los ajustes confirmados conservan `EsAjuste=true`, usuario, motivo, referencia y saldos finales.

## Validación

Los proyectos de integración crean una base temporal con identificador único y la eliminan al terminar. No usan el inventario real. `SISTEMA_TEST_SQL_SERVER` permite indicar una instancia local alternativa para las pruebas.

```powershell
dotnet run --project backend/SistemaContable.ReglasTests
dotnet run --project backend/SistemaContable.SeguridadTests
dotnet run --project backend/SistemaContable.MovimientosTests
dotnet run --project backend/SistemaContable.AjustesTests
dotnet run --project backend/SistemaContable.KardexTests
cd frontend/sistema-contable
npm test
npm run build
npm run lint
```

Última validación: 107 comprobaciones de reglas, 67 de seguridad, 52 de movimientos, 44 de ajustes y 26 pruebas del frontend aprobadas. La suite de reglas prueba servicios y controladores sin el filtro de autorización; la suite de seguridad y las suites de movimientos y ajustes verifican la autorización HTTP.

## Kardex por artículo

La pantalla Kardex requiere `inventario.movimientos.ver` y consulta `GET /api/empresas/{empresaId}/inventario-movimientos/kardex` con `articuloId`, `desde`, `hasta`, `bodegaId` opcional y `pagina` (50 filas).

Los días se interpretan en America/Guatemala (UTC-6), incluyendo el día final completo. Los movimientos se ordenan por fecha y número. El saldo inicial se deriva de movimientos anteriores; los acumulados no se reinician al cambiar de página. En todas las bodegas, un traslado aparece como entrada y salida iguales, con efecto neto cero. Los ajustes conservan su identificación y auditoría.

El saldo del período y la existencia actual se muestran separados. La conciliación compara todo el historial, incluidos movimientos posteriores, contra las existencias actuales; cualquier saldo heredado sin movimiento genera una diferencia visible. Esta consulta no corrige ni modifica datos. El cálculo recorre el historial completo del artículo seleccionado para detectar diferencias; la respuesta se pagina a 50 filas.
