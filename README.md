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
dotnet run --project backend/SistemaContable.ValoracionTests
cd frontend/sistema-contable
npm test
npm run build
npm run lint
```

Última validación: 107 comprobaciones de reglas, 67 de seguridad, 52 de movimientos, 44 de ajustes, 32 de Kardex, 41 de valoración y 28 pruebas del frontend aprobadas. Compilación y lint del frontend aprobados. La suite de reglas prueba servicios y controladores sin el filtro de autorización; la suite de seguridad y las suites de movimientos y ajustes verifican la autorización HTTP.

## Kardex por artículo

La pantalla Kardex requiere `inventario.movimientos.ver` y consulta `GET /api/empresas/{empresaId}/inventario-movimientos/kardex` con `articuloId`, `desde`, `hasta`, `bodegaId` opcional y `pagina` (50 filas).

Los días se interpretan en America/Guatemala (UTC-6), incluyendo el día final completo. Los movimientos se ordenan por fecha y número. El saldo inicial se deriva de movimientos anteriores; los acumulados no se reinician al cambiar de página. En todas las bodegas, un traslado aparece como entrada y salida iguales, con efecto neto cero. Los ajustes conservan su identificación y auditoría.

El saldo del período y la existencia actual se muestran separados. La conciliación compara todo el historial, incluidos movimientos posteriores, contra las existencias actuales; cualquier saldo heredado sin movimiento genera una diferencia visible. Esta consulta no corrige ni modifica datos. El cálculo recorre el historial completo del artículo seleccionado para detectar diferencias; la respuesta se pagina a 50 filas.

## Costos y valoración

Promedio ponderado móvil por artículo y empresa, compartido por todas sus bodegas. La moneda base es GTQ. Las aperturas y entradas admiten costo documentado en GTQ o USD; para USD se ingresa el tipo de cambio expresado en quetzales por un dólar. Se conservan moneda, costo original y tipo de cambio de cada operación. Los nuevos costos ingresados admiten hasta 4 decimales. El costo convertido se redondea a 4 decimales y los valores se conservan a 8 decimales.

La pantalla Costos y valoración utiliza `inventario.valoracion.ver` para consultar y `inventario.valoracion.crear` para registrar la apertura. Super Usuario mantiene su bypass; los demás roles requieren asignación explícita. Los costos no se incluyen en los historiales generales de movimientos o ajustes.

La apertura requiere costo documentado, motivo, confirmación y coincidencia con la existencia actual. No modifica cantidades ni permite una segunda apertura del mismo artículo. TECLADO permanece pendiente de apertura: sus existencias son 2 en BODEGA GENERAL y 5 en BODEGA INFORMATICA, total 7; no se ha supuesto un costo.

Después de la apertura, las entradas y ajustes positivos requieren costo y recalculan el promedio. Las salidas y ajustes negativos consumen el promedio vigente. Los traslados y correcciones entre bodegas mantienen el valor total. La salida de toda la existencia consume el valor restante para evitar residuos. Los cambios de stock y costo se guardan en la misma transacción, con bloqueo e idempotencia; una discrepancia entre cantidad valorada y existencia impide registrar nuevos movimientos valorados.

Endpoints: `GET /api/empresas/{empresaId}/inventario-valoracion/opciones`, `GET /api/empresas/{empresaId}/inventario-valoracion?articuloId=...&pagina=1` y `POST /api/empresas/{empresaId}/inventario-valoracion/apertura`. El historial de costos tiene páginas de 50 registros e incluye usuario y referencia. La migración `AddValoracionInventario` crea tablas nuevas; su reversión se bloquea si existen registros para proteger la auditoría.

Este alcance cubre conversión de costos de inventario a GTQ. No implementa contabilidad general en dos monedas, diferencias cambiarias ni asientos automáticos.
### Consulta del tipo de cambio diario

Al seleccionar USD, los formularios consultan `GET /api/empresas/{empresaId}/inventario-tipo-cambio`. La API consume por HTTPS la operación oficial `TipoCambioDia` de Banguat, valida una única tasa positiva y exige la fecha actual de Guatemala. La pantalla muestra fecha y fuente; conserva los decimales de la tasa oficial (hasta seis), mientras los costos ingresados y convertidos usan cuatro. Si el usuario ya escribió una tasa, la respuesta no la reemplaza. Ante indisponibilidad o fecha distinta, muestra el error y permite ingreso manual documentado.

La consulta exige sesión, empresa de sesión y alguno de los permisos de consulta/apertura de valoración, creación de movimientos o creación de ajustes. No envía datos de inventario a Banguat. Los registros históricos conservan sus valores; no se cambió la precisión de las columnas existentes.

Validación de esta ampliación: 51 comprobaciones de valoración y 29 pruebas frontend, compilación y lint. Consulta real oficial verificada el 24/09/2026; la disponibilidad futura depende de Banguat. La edición de costos desde valoración sigue pendiente de definir si afecta existencias actuales o solo futuras entradas.