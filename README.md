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
dotnet run --project backend/SistemaContable.CorreccionesCostoTests
cd frontend/sistema-contable
npm test
npm run build
npm run lint
```

Validación del 25/09/2026: 67 comprobaciones de seguridad, 52 de movimientos, 44 de ajustes, 32 de Kardex, 51 de valoración, 43 de correcciones y 30 pruebas del frontend aprobadas. Las 107 comprobaciones de reglas pasaron en la etapa anterior. Compilación y lint del frontend aprobados. La suite de reglas prueba servicios y controladores sin el filtro de autorización; la suite de seguridad y las suites de movimientos y ajustes verifican la autorización HTTP.

## Kardex por artículo

La pantalla Kardex requiere `inventario.movimientos.ver` y consulta `GET /api/empresas/{empresaId}/inventario-movimientos/kardex` con `articuloId`, `desde`, `hasta`, `bodegaId` opcional y `pagina` (50 filas).

Los días se interpretan en America/Guatemala (UTC-6), incluyendo el día final completo. Los movimientos se ordenan por fecha y número. El saldo inicial se deriva de movimientos anteriores; los acumulados no se reinician al cambiar de página. En todas las bodegas, un traslado aparece como entrada y salida iguales, con efecto neto cero. Los ajustes conservan su identificación y auditoría.

El saldo del período y la existencia actual se muestran separados. La conciliación compara todo el historial, incluidos movimientos posteriores, contra las existencias actuales; cualquier saldo heredado sin movimiento genera una diferencia visible. Esta consulta no corrige ni modifica datos. El cálculo recorre el historial completo del artículo seleccionado para detectar diferencias; la respuesta se pagina a 50 filas.

## Costos y valoración

Promedio ponderado móvil por artículo y empresa, compartido por todas sus bodegas. La moneda base es GTQ. Las aperturas y entradas admiten costo documentado en GTQ o USD; para USD se ingresa el tipo de cambio expresado en quetzales por un dólar. Se conservan moneda, costo original y tipo de cambio de cada operación. Los nuevos costos ingresados admiten hasta 4 decimales. El costo convertido se redondea a 4 decimales y los valores se conservan a 8 decimales.

La pantalla Costos y valoración utiliza `inventario.valoracion.ver` para consultar y `inventario.valoracion.crear` para registrar la apertura. Super Usuario mantiene su bypass; los demás roles requieren asignación explícita. Los costos no se incluyen en los historiales generales de movimientos o ajustes.

La apertura requiere costo documentado, motivo, confirmación y coincidencia con la existencia actual. No modifica cantidades ni permite una segunda apertura del mismo artículo. En la verificación del 25/09/2026, TECLADO ya tiene valoración registrada de GTQ 245 para 7 unidades: 2 en BODEGA GENERAL y 5 en BODEGA INFORMATICA. La instalación de correcciones no modifica esa valoración.

Después de la apertura, las entradas y ajustes positivos requieren costo y recalculan el promedio. Las salidas y ajustes negativos consumen el promedio vigente. Los traslados y correcciones entre bodegas mantienen el valor total. La salida de toda la existencia consume el valor restante para evitar residuos. Los cambios de stock y costo se guardan en la misma transacción, con bloqueo e idempotencia; una discrepancia entre cantidad valorada y existencia impide registrar nuevos movimientos valorados.

Endpoints: `GET /api/empresas/{empresaId}/inventario-valoracion/opciones`, `GET /api/empresas/{empresaId}/inventario-valoracion?articuloId=...&pagina=1` y `POST /api/empresas/{empresaId}/inventario-valoracion/apertura`. El historial de costos tiene páginas de 50 registros e incluye usuario y referencia. La migración `AddValoracionInventario` crea tablas nuevas; su reversión se bloquea si existen registros para proteger la auditoría.

La valoración conserva GTQ como base. Los asientos multimoneda y la integración opcional se describen al final; las diferencias cambiarias de liquidación y cierre siguen pendientes.
### Consulta del tipo de cambio diario

Al seleccionar USD, los formularios consultan `GET /api/empresas/{empresaId}/inventario-tipo-cambio`. La API consume por HTTPS la operación oficial `TipoCambioDia` de Banguat, valida una única tasa positiva y exige la fecha actual de Guatemala. La pantalla muestra fecha y fuente; conserva los decimales de la tasa oficial (hasta seis), mientras los costos ingresados y convertidos usan cuatro. Si el usuario ya escribió una tasa, la respuesta no la reemplaza. Ante indisponibilidad o fecha distinta, muestra el error y permite ingreso manual documentado.

La consulta exige sesión, empresa de sesión y alguno de los permisos de consulta/apertura de valoración, corrección de costos, creación de movimientos o creación de ajustes. No envía datos de inventario a Banguat. Los registros históricos conservan sus valores; no se cambió la precisión de las columnas existentes.

Validación de esta ampliación: 51 comprobaciones de valoración y 29 pruebas frontend, compilación y lint. Consulta real oficial verificada el 24/09/2026; la disponibilidad futura depende de Banguat.

### Corrección auditada de costos de entrada

En Costos y valoración se puede corregir la última entrada valorada de un artículo activo, siempre que no existan movimientos posteriores de ese artículo y la cantidad valorada concilie con las existencias. Se bloquean entradas anteriores a la apertura, artículos sin stock, salidas y casos que requieran recalcular movimientos posteriores. Movimientos de otros artículos no interfieren.

El rol necesita `inventario.valoracion.ver` para abrir la pantalla y `inventario.costos.corregir` (Corregir costos de inventario) para revisar y registrar correcciones. El catálogo incorpora el permiso, sin asignarlo automáticamente a roles. Super Usuario conserva su bypass. Los permisos se comprueban de nuevo en cada solicitud.

La vista previa calcula diferencia = cantidad de la entrada × costo nuevo convertido − valor efectivo anterior de esa entrada. Solo esa diferencia se añade al valor actual; no se impone el costo de una entrada como promedio de todo el artículo. Por ejemplo, 1000 unidades a Q100 y 1000 a Q0, corregidas estas últimas a Q100, conservan 2000 unidades y pasan de Q100000 a Q200000, promedio Q100.

Las entradas y sus costos históricos permanecen intactos. Un documento separado registra la entrada, corrección anterior si existe, costo anterior/nuevo, valor anterior/nuevo, diferencia, promedios, usuario, fecha, motivo, referencia, moneda y tasa. Se pueden realizar nuevas correcciones de esa misma entrada mientras siga siendo el último movimiento; cada una parte del costo efectivo anterior. Las salidas futuras utilizan el promedio corregido. Con integración contable activa, la diferencia genera un asiento vinculado en la misma transacción.

API bajo `/api/empresas/{empresaId}/inventario-valoracion/correcciones`: POST `vista-previa` calcula sin guardar; POST confirma usando cantidad, valor y corrección anterior revisados; GET recibe `articuloId` y `pagina` para consultar 50 correcciones por página. Una transacción y el mismo bloqueo de los movimientos protegen los cálculos; cambios concurrentes invalidan la vista previa. `SolicitudId` evita duplicados al reintentar. La migración `AddCorreccionesCostosInventario` añade únicamente la tabla de auditoría y bloquea su reversión si contiene registros.

## Preparación contable septiembre 2026

El 25/09/2026 se agregaron 21 cuentas a Ferreteria Demo y se abrió septiembre de 2026 mediante los servicios existentes. Se conservaron las 11 cuentas anteriores, los 6 asientos de prueba, los períodos noviembre/diciembre y el valor de inventario de GTQ 200245. La herramienta `tools/SistemaContable.PrepararCatalogo` recibe empresa, año y mes; por defecto simula dentro de una transacción que revierte. Solo `--aplicar` confirma. Rechaza códigos incompatibles y cuentas padre utilizadas en asientos; una segunda ejecución no duplica registros. La conexión se suministra por variable de entorno, nunca se guarda en el código.

Nuevo asiento propone la fecha actual en America/Guatemala y el período abierto que la contiene. No se fija permanentemente septiembre ni se selecciona un período futuro como sustituto. El usuario puede cambiar la fecha y se mantienen las validaciones de período.

Se prepararon cuentas de inventario, costo de ventas, ajustes, caja/bancos/clientes/proveedores USD, recepciones pendientes, diferencias cambiarias y redondeo. Los nombres GTQ/USD identifican su uso previsto; aún no imponen moneda a la cuenta ni habilitan saldos contables en moneda original. La cuenta de apertura por conciliar es temporal y no recibió saldo.

La siguiente implementación debe conservar GTQ como base y USD como moneda de operación: importe original, tasa aplicada, fecha y fuente de tasa, conversión a GTQ y vínculos al documento. Esta preparación fue ampliada por la implementación descrita a continuación; siguen pendientes las diferencias cambiarias y la confirmación del asiento inicial conciliado. Banguat proporciona la referencia diaria; la tasa usada se debe congelar por documento y no reemplazar por tasas posteriores.

Validación: simulación, aplicación y repetición idempotente verificadas; frontend compila, lint sin errores y 30 pruebas aprobadas.
## Asientos multimoneda e integración de inventario

Los asientos manuales admiten GTQ o USD, conservando importes originales, tipo de cambio (hasta seis decimales), fecha y fuente. Los libros siguen en GTQ. La conversión redondea cada línea a centavos y rechaza descuadres por redondeo; no agrega diferencias silenciosamente. El botón Banguat consulta la referencia del día y exige que coincida con la fecha del asiento. No hay revaluación cambiaria automática ni liquidación de cuentas por cobrar/pagar en USD.

La migración AddAsientosMultimoneda conserva los asientos anteriores como GTQ y copia sus importes a los campos originales. AddIntegracionContableInventario incorpora configuración y vínculos de auditoría. Ambas protegen su reversión cuando existen datos nuevos.

Inventarios > Integración contable permite revisar la apertura y activar la contabilización futura. GET /api/empresas/{empresaId}/inventario-contabilidad requiere inventario.contabilidad.ver; POST /activar requiere inventario.contabilidad.administrar. Los permisos no se asignan automáticamente; Super Usuario conserva su bypass.

La activación exige existencias conciliadas con valoración, catálogo válido, período actual abierto y cuenta de inventario sin asientos previos. Registra débito a 1.1.4.1 y crédito temporal a 3.1 por el valor revisado. Después, entradas normales usan 2.3.1/2.3.2 según moneda, salidas 5.1 y ajustes/correcciones 4.2/6.1. Los traslados no cambian el valor contable. Esta configuración no sustituye facturación ni determina impuestos.

Stock, costo y asiento se confirman juntos; cualquier error revierte todo. Los reintentos no duplican documentos. Se acumulan valores exactos antes de redondear a centavos para mantener conciliación, conservando un vínculo incluso cuando no corresponde un asiento por importe cero. Los asientos vinculados no admiten edición/anulación independiente y la cuenta de inventario integrada no admite movimientos manuales.

Instalación del 25/09/2026: migraciones aplicadas; integración todavía sin activar, sin asiento de apertura real. Se conservaron los seis asientos anteriores y el valor de inventario GTQ 200245. Validación: 449 comprobaciones backend (incluidas 22 multimoneda y 31 integración), 31 pruebas frontend, compilación y lint aprobados. Suites nuevas: SistemaContable.AsientosMonedaTests y SistemaContable.IntegracionInventarioTests; utilizan bases desechables aisladas.

## Proveedores

Compras > Proveedores permite consultar, crear, editar y desactivar proveedores por empresa. Conserva código, nombre, identificación opcional, contacto, moneda preferida GTQ/USD y usuario de creación/última edición. La preferencia no restringe la moneda de futuras operaciones y la identificación no se valida ante SAT. No se eliminan proveedores desde la API.

GET/POST /api/empresas/{empresaId}/proveedores y PUT /{id} requieren compras.proveedores.ver/crear/editar respectivamente. Super Usuario conserva bypass dentro de la empresa de sesión. Código e identificación son únicos por empresa; la versión de edición evita sobrescribir cambios concurrentes. No se asignan permisos automáticamente a roles.

AddProveedores agrega solo el catálogo. Validación: 18 pruebas HTTP en base desechable, compilación backend/frontend y lint aprobados. La migración se aplicó el 25/09/2026 sin registrar proveedores reales ni alterar inventario/asientos. Revisión visual autenticada pendiente por sesión vencida. Facturas, impuestos y cuentas por pagar quedan pendientes de definir el tratamiento fiscal solicitado al usuario.

Definición de compras confirmada por el usuario: precios netos sin IVA; impuesto separado; contemplar régimen general, pequeño contribuyente y operaciones exentas; tomar SAP Business One como referencia funcional. El tratamiento fiscal por documento debe verificarse antes de implementar facturación; esta definición no activa cálculos ni facturas todavía.

Menú lateral: grupos cerrados inicialmente y al seleccionar Inicio; cada encabezado despliega únicamente su grupo. Compras > Proveedores verificado con sesión de admin el 25/09/2026, incluyendo consulta del catálogo vacío. Compilación frontend y lint aprobados tras el cambio.

## Facturas de compra sobre recepciones

Compras > Facturas de compra registra obligaciones en GTQ/USD y sus asientos, con vista previa y confirmación explícita. La factura completa de una recepción normal cancela la cuenta de recepciones pendientes y acredita proveedores; no vuelve a ingresar mercancía ni cambia costos. Cada recepción solo puede vincularse a una factura. El documento conserva proveedor/identificación al registrar, referencia, usuario, fecha, vencimiento, moneda, tasa, tratamiento fiscal, cuentas, importes originales/GTQ y recepciones vinculadas.

Se ingresa referencia documental y se eligen recepciones al costo neto ya registrado. General calcula 12 % separado y exige confirmación de procedencia del crédito fiscal; pequeño contribuyente y exenta no generan IVA crédito fiscal ni recargo del 5 %. Estos dos casos requieren referencia del tratamiento fiscal. La elegibilidad tributaria del documento no se valida ante SAT.

Alcance inicial: recepciones completas contabilizadas después de activar integración, con importe positivo, sin correcciones de costo, misma moneda y tasa. Se rechazan diferencias de costo, tasa y redondeo que impidan cancelar exactamente las recepciones. No hay facturación parcial, impuestos mixtos por línea, retenciones, IVA no recuperable, importaciones, notas de crédito, anulaciones de factura ni pagos. La lista de obligaciones muestra su total original pendiente porque este módulo todavía no aplica pagos. Las recepciones heredadas no contienen proveedor: el usuario confirma expresamente su correspondencia al seleccionarlas.

GET /api/empresas/{empresaId}/facturas-compra (página de 50), GET /{id}, GET /opciones y GET /pendientes (últimas 200 elegibles) exigen compras.facturas.ver. POST /vista-previa y POST raíz exigen compras.facturas.crear. Super Usuario mantiene bypass en su empresa de sesión; no se asignan permisos automáticamente a roles.

Confirmación serializada con el bloqueo de inventario, huella de datos revisados y solicitud idempotente. Referencia única por proveedor/empresa, recepción única en base de datos. El asiento vinculado no admite edición/anulación manual y una recepción facturada no admite corrección de costo aislada. AddFacturasCompra bloquea reversión si existen facturas. La tasa histórica proviene de las recepciones; no se consulta Banguat para reemplazarla por la del día ni se inventa su fecha.

Instalación 25/09/2026: agregadas 1.1.5 Impuestos por recuperar y 1.1.5.1 IVA crédito fiscal mediante preparación simulada y aplicada. Se conservaron siete asientos y valor de inventario GTQ 200245; cero facturas reales. Pruebas aisladas: 32 de compras, 43 de corrección de costos, 31 de integración y 22 de asientos multimoneda. Frontend: compilación y lint aprobados; se agregaron pruebas de precisión de totales de facturas. Revisión visual autenticada pendiente de inicio de sesión.

Referencias funcionales/fiscales consultadas:
- SAP B1, factura basada en recepción: https://help.sap.com/docs/SAP_BUSINESS_ONE/87e1767ca7584b8f8d60775347637b07/ed643101072341febf439fd102b6bba2.html
- SAT, régimen de pequeño contribuyente y crédito fiscal: https://portal.sat.gob.gt/portal/descarga/1817/orientacion-legal-y-derechos-de-contribuyentes/11584/regimen-del-pequeno-contribuyente.pdf
- SAT, tarifa general: https://portal.sat.gob.gt/portal/descarga/5001/capacitacion-presentaciones/17206/iva-general-oct2017.pdf

Revisión visual autenticada completada: menú Compras, proveedor activo, fecha y cuentas predeterminadas cargan correctamente. General muestra IVA crédito fiscal; pequeño contribuyente/exenta lo ocultan. Cero recepciones elegibles y cero facturas; no se registraron documentos. Se corrigió el desbordamiento del formulario en panel estrecho y se verificó en pantalla. Frontend compila y lint aprobado.


## Factura con entrada de mercancía y fechas independientes

Compras > Facturas de compra ofrece dos modalidades. La basada en recepción mantiene el flujo anterior, sin duplicar inventario. La factura con entrada permite 1–50 líneas de artículos/bodegas, cantidades conforme a su unidad y costos netos positivos de hasta cuatro decimales. Requiere valoración abierta e integración contable activa. GTQ es la base; USD conserva tasa e importes originales. El botón Banguat aplica expresamente la referencia del día a una compra nueva; las recepciones existentes conservan su tasa histórica.

La vista previa no escribe movimientos ni consume números. Al confirmar, todas las entradas reutilizan las reglas de inventario dentro de la transacción y bloqueo de la factura. Cada entrada conserva su asiento de inventario; el asiento de la factura cancela las recepciones generadas, separa el IVA y registra proveedores. Cualquier fallo revierte cantidades, valoración, asientos y obligación. Solicitud idempotente y huella de revisión evitan duplicar compras. Se mantienen las restricciones de redondeo y el alcance fiscal del módulo anterior.

Fecha es la del documento del proveedor; FechaContable determina el período y el asiento. La fecha del proveedor puede ser anterior a la recepción. Las entradas nuevas se registran en el día actual de Guatemala; las facturas basadas en recepciones admiten una fecha contable abierta, no futura ni anterior al documento o a sus recepciones. El detalle muestra Asiento #número, modalidad y ambas fechas. El permiso compras.facturas.crear habilita ambos flujos y la consulta de Banguat; compras.facturas.ver mantiene la consulta.

Migración FacturasConEntradaYFechaContable copia la fecha anterior a FechaContable y marca las facturas existentes como basadas en recepción. Su reversión se bloquea si eliminaría fechas distintas o facturas con mercancía. Aplicada el 27/09/2026: se conservaron 2 facturas por GTQ 556, 9 movimientos y cantidad agregada 2022; no se registraron operaciones de prueba en la empresa.

Verificación: 52 comprobaciones HTTP de facturas (incluyendo USD, fechas, concurrencia y fallo de persistencia posterior a las entradas), 52 de movimientos, 31 de integración; 33 pruebas frontend, compilación y lint aprobados. API actualizada en localhost:5036 con el alias estable de LocalDB. Revisión visual autenticada pendiente de inicio de sesión.


## Datos FEL en facturas de proveedores

El formulario propone documento FEL y separa tipo DTE (FACT, FCAM, FPEQ o FCAP), autorización UUID, serie y número. El NIT/identificación se obtiene del proveedor y se conserva como snapshot al registrar. Se mantienen otros documentos/referencias históricas sin clasificarlos retroactivamente como FEL. La referencia visible de un FEL se compone de serie y número; el UUID completo queda en el detalle.

La API normaliza UUID/serie a mayúsculas y número sin ceros iniciales; exige formato UUID, serie y número, identificación del proveedor y coherencia del DTE de pequeño contribuyente. Rechaza UUID repetido por empresa y serie/número repetidos por proveedor, con índices únicos como respaldo. La huella de confirmación incluye estos datos. No importa XML, no emite DTE ni verifica autenticidad/estado ante SAT; el formulario enlaza al verificador público sin transmitir los datos del documento. La captura local no concede por sí misma crédito fiscal.

Referencia primaria consultada: esquema SAT GTDocumento, https://portal.sat.gob.gt/portal/descarga/6524/factura-electronica-fel/25559/gt-documento-0-1-0.pdf . Verificador: https://portal.sat.gob.gt/portal/verificador-integrado/ . El alcance se limita a los cuatro tipos de factura señalados; otros DTE requieren sus procesos específicos.

AddDatosFelFacturaCompra aplicada el 27/09/2026 conservando 2 facturas (GTQ 556), 9 movimientos y existencias agregadas 2022. No se fabricaron datos FEL históricos. Reversión protegida si hay documentos FEL. Pruebas: 65 comprobaciones de compras, 33 frontend, compilación y lint aprobados. Revisión visual autenticada completada: factura 123456 muestra Asiento #11, ambas modalidades y campos FEL visibles. No se confirmaron facturas ni movimientos de prueba en Ferreteria Demo.

Simplificación de captura FEL: se retiró autorización UUID del formulario. La identificación se ingresa mediante serie y número DTE, manteniendo unicidad por empresa/proveedor. La API conserva soporte opcional para UUID y datos históricos; los valores nulos no se consideran duplicados. Verificación: 64 pruebas de compras aprobadas, frontend compila y lint sin errores. No requiere migración ni modifica facturas existentes.


## Pagos y abonos a proveedores

Compras > Pagos a proveedores registra un abono o cancelación por factura, con fecha, medio (transferencia/cheque/efectivo), comprobante y cuenta de salida. Es registro contable de pagos efectuados: no envía órdenes al banco. Esta primera versión paga obligaciones GTQ o USD desde cuentas GTQ bajo 1.1.1.1 (caja) o 1.1.2.1 (bancos), incluidas sus subcuentas activas de movimiento. Los pagos desde tesorería USD necesitan valoración del saldo bancario y quedan fuera de este alcance; tampoco incluye anticipos, retenciones, comisiones, pagos colectivos ni reversión. No se asigna una cuenta de salida automáticamente.

La vista previa muestra importe en moneda de la factura, saldo posterior, salida GTQ, deuda contable cancelada y diferencia cambiaria. En USD se ingresa la tasa documentada del pago (hasta seis decimales); Banguat puede consultar la referencia del día cuando coincide con la fecha del pago. El valor cancelado parte del valor GTQ original de la factura y la proporción acumulada pagada, conservando los centavos residuales para la cancelación final. Mayor salida que deuda cancelada se lleva a 6.2 (pérdida), menor salida a 4.3 (ganancia). El asiento se expresa íntegramente en GTQ por combinar deuda histórica y desembolso actual; el documento de pago conserva importe USD y tasa. Referencia del tratamiento de diferencias de liquidación: IAS 21, párrafos 28–29, https://www.ifrs.org/content/dam/ifrs/publications/pdf-standards/english/2024/issued/part-a/ias-21-the-effects-of-changes-in-foreign-exchange-rates.pdf?bypass=on . No se implementa revaluación de saldos al cierre.

POST /api/empresas/{empresaId}/pagos-proveedor/vista-previa y POST raíz requieren compras.pagos.crear; GET raíz (historial de 50) y GET /opciones requieren compras.pagos.ver. El catálogo sincroniza permisos sin asignarlos a roles. Super Usuario conserva bypass. La factura aporta proveedor y cuenta de pasivo, sin permitir reemplazarlos en el pago. Historial conserva usuario real de sesión, fecha de creación y número de asiento. Facturas muestra total original, abonado y saldo pendiente calculados desde los pagos, sin cambiar sus importes históricos.

Transacción serializable y bloqueo de inventario/compras por empresa; huella de revisión con saldo vigente, idempotencia por solicitud y comprobante único por empresa/cuenta de salida. Se rechazan sobrepagos, centavos excesivos, período cerrado, fecha futura/anterior a factura o abonos anteriores, cuentas ajenas/inactivas/agrupadoras y facturas pagadas. El asiento vinculado no admite edición o anulación manual. AddPagosProveedor impide revertir la migración si hay pagos. Cualquier falla revierte el pago y su asiento completos. No modifica cantidades ni costos del inventario.

Verificación 27/09/2026: 96 comprobaciones HTTP de compras/pagos y 34 pruebas frontend; compilación, lint y modelo/migración consistentes. Incluye permisos/revocación, concurrencia, sobrepago, saldo obsoleto, pérdida/ganancia cambiaria, cancelación de centavo residual y fallo de persistencia. Pruebas realizadas en base desechable. Revisión autenticada de menú y formulario completada, con las tres facturas pendientes y cuentas GTQ visibles. Cero pagos registrados en Ferreteria Demo durante la instalación.

Validación de pruebas del usuario: factura ERQER-123564 por Q500, entrada #10 de 10 TECLADO a Q50 y asiento #13. TECLADO tiene 32 unidades conciliadas con valoración. Valor de inventario Q201295 concilia con la cuenta contable; recepciones pendientes GTQ a cero. Tres facturas por Q1056, trece asientos cuadrados y existencias agregadas 2032 conservados. La cuenta 2.1 tiene Q3806.30: Q1056 de estas facturas más Q2750.30 de asientos previos #1 (1500), #2 (500), #4 (750) y #6 (0.30). Este saldo anterior no se convirtió en facturas ni se eliminó: requiere conciliación separada antes de uso definitivo.

## Reversión auditada de pagos

El historial ofrece Revertir con permiso compras.pagos.revertir (Super Usuario conserva bypass). Requiere fecha en período abierto, motivo, vista previa vigente y confirmación. Revierte el pago completo mediante asiento inverso exacto, incluyendo diferencias cambiarias; conserva el pago y asiento originales y restaura el saldo de la factura. No cancela transferencias bancarias. Historial conserva motivo, usuario, fecha y número del asiento inverso.

Unicidad por pago y solicitud, transacción serializable y protección de los asientos vinculados. Los pagos posteriores distribuyen la deuda GTQ restante sobre el saldo original restante, absorbiendo centavos al cancelar; los abonos revertidos quedan excluidos del saldo. No cambia inventario. Migración AddReversionesPagoProveedor aplicada; su eliminación se bloquea si existen reversiones.

Validación 27/09/2026: 122 comprobaciones de compras/pagos/reversiones en bases aisladas; 34 pruebas frontend, compilación y lint aprobados. Se conservaron los cuatro pagos reales por Q1056 y los 17 asientos; cero reversiones en la empresa. API y frontend responden HTTP 200. Revisión visual de la versión nueva pendiente: el navegador integrado reportó conexión rechazada aunque ambos servidores responden desde el host.

## Estado de cuenta por proveedor

Compras > Estado de cuenta por proveedor requiere compras.estado.ver, con bypass de Super Usuario. Consulta proveedor, desde, fecha de corte no futura y moneda GTQ o USD separadas. Incluye facturas por fecha contable, pagos y reversiones por su fecha, saldo inicial anterior al período, saldo acumulado, pendientes y vencidos al corte. Una reversión posterior no modifica el saldo de cortes anteriores. Los vencimientos del día no se consideran vencidos. Importes decimales se transmiten como texto y se formatean sin conversión a punto flotante.

Consulta consistente en transacción serializable, sin escrituras; límite explícito de 10000 facturas por proveedor/moneda al corte. No incluye asientos manuales sin documento de compras, ni mezcla monedas ni convierte saldos a la tasa del día. No requiere migración; el permiso se sincroniza sin asignarlo automáticamente a roles.

Validación: 148 comprobaciones HTTP de compras, pagos, reversiones y reporte, incluida autorización/revocación, aislamiento, rango de fechas, saldo acumulado, apertura y corte anterior a reversión. Compilación y lint del frontend aprobados. API instalada. Verificación visual pendiente de inicio de sesión del usuario.

Revisión visual autenticada completada el 28/09/2026: menú y formulario visibles, MayasGT GTQ muestra ocho movimientos (tres facturas, cuatro pagos y una reversión), saldo inicial cero y saldo final Q50. Factura 12345 pendiente Q50 con vencimiento 27/09 y un día vencido al corte 28/09. Se verificaron también los saldos mediante consulta de solo lectura. 34 pruebas frontend aprobadas. No se registraron operaciones durante esta revisión. Se reinició Vite para descartar un módulo incompleto almacenado durante la actualización.

## Devoluciones y notas de crédito de proveedores

Compras > Devoluciones y notas de crédito registra una nota recibida del proveedor vinculada a una factura y de 1 a 50 líneas únicas. Se capturan serie/número separados, fecha documental, motivo, cantidad y bodega por línea. El proveedor, moneda, tasa y tratamiento fiscal se heredan de la factura. Cantidades hasta cuatro decimales respetando UnidadMedida, cantidad aún no devuelta y existencias de la bodega. Mercancía y contabilidad se registran hoy en Guatemala en período abierto; la fecha documental puede ser anterior a hoy pero no a la factura. La revisión documental y la confirmación de la vista previa son explícitas.

Esta modalidad combina devolución física y crédito; no emite/certifica FEL, no registra descuentos sin salida ni diferencias de tasa del documento. Los importes deben coincidir con la nota recibida. Neto e IVA se distribuyen proporcionalmente desde el documento original con acumulados para absorber centavos al completar la devolución; pequeño/exenta conserva IVA cero. GTQ es base contable; USD conserva tasa histórica sin sustituirla por Banguat del día. La conversión debe producir al menos un centavo.

La salida reutiliza el promedio vigente y el mecanismo de conciliación global de centavos del inventario. Genera su asiento de salida habitual; el asiento de nota compensa esa contrapartida, reduce la deuda y revierte el IVA original. La diferencia entre neto histórico y valor retirado se registra en las cuentas configuradas de ajuste positivo/negativo, y se muestra en la revisión. Los dos asientos y vínculos quedan protegidos contra edición/anulación independiente. Esta es la política implementada para este sistema; no pretende reproducir todas las reglas de copia y valoración de SAP B1.

Saldo de factura = total original - pagos vigentes - notas. Los saldos negativos representan crédito a favor de la empresa con el proveedor; no se pagan ni se aplican automáticamente a otras facturas. Facturas muestra acreditado separado; Estado de cuenta incorpora notas en su fecha contable y conserva saldos a favor, excluyéndolos de vencido. Pagos y reversiones validan cronología respecto de notas. Aplicación entre facturas, devolución bancaria de créditos y anulación de notas quedan para flujos posteriores.

Permisos compras.notas.ver y compras.notas.crear; Super Usuario conserva bypass. Unicidad de serie/número normalizados por empresa/proveedor, idempotencia por solicitud y usuario, huella de revisión con existencias, valores y fecha contable; transacción serializable y bloqueo compartido de inventario. Vista previa sin escrituras. Un fallo revierte cantidades, valoración, documentos y asientos juntos. Migración AddNotasCreditoCompra aplicada 28/09/2026, con reversión de migración protegida si hay notas. Se conservaron tres facturas Q1056, cuatro pagos Q1056, una reversión, 18 asientos, cantidad agregada 2032 y valoración Q201295; cero notas creadas en Ferreteria Demo.

Validación: 184 comprobaciones HTTP en base desechable, 35 pruebas frontend, compilación y lint. Incluye concurrencia, fallo tras salidas, sobredevolución, bodega vacía, precisión, cambio de stock, USD, IVA, pequeño/exenta, saldo a favor, pagos posteriores y permisos/revocación. Opciones muestra las últimas 200 facturas; historial paginado de 50 notas. Revisión visual autenticada pendiente.

Referencias consultadas: SAP Business One, Goods Returns and A/P Credit Memos, https://help.sap.com/doc/download_multimedia_ebooks_businessone90_tb1000_02_06_story_html/9.0/en-US/story_html5.html ; SAT Proceso General FEL, https://portal.sat.gob.gt/portal/descarga/6524/factura-electronica-fel/25541/fel-proceso-general-2.pdf .

Revisión visual autenticada completada: el menú abre Devoluciones y notas de crédito; factura ERQER-123564 carga TECLADO, cantidad pendiente 10, costo original Q50, GTQ/tasa 1 y ambas bodegas. Serie, número, motivo y revisión documental siguen vacíos; no se envió ni confirmó una devolución. Historial muestra cero notas. La entrega quedó instalada y los datos reales permanecen sin cambios.

## Notas de crédito sin devolución física

Desde 01/10/2026 el formulario ofrece Devolución, Descuento sobre artículos y Bonificación comercial. Las dos nuevas modalidades no crean movimientos físicos ni cambian cantidades. Reutilizan permisos compras.notas.ver/crear, proveedor y moneda de la factura, tasa histórica, controles fiscales, límites acumulados por línea/factura, revisión, idempotencia y transacción compartida. No certifican FEL.

Descuento: se indica el neto por línea en moneda de factura y la parte documentada que reduce inventario en GTQ; el resto reduce la cuenta configurada de costo de ventas. La distribución es explícita: el promedio ponderado no identifica por sí solo qué unidades de una recepción continúan disponibles. Se valida valor disponible, conciliación de cantidades y límite del descuento convertido; sin existencias la parte de inventario debe ser cero. No se recalculan movimientos ni ventas pasadas. Se conserva cantidad, valor anterior/nuevo y reducción en la línea de nota; Costos y valoración presenta esta auditoría separada de movimientos físicos y la integración incluye el asiento de la nota.

Bonificación comercial: requiere seleccionar una cuenta activa de costo o gasto de movimiento de la misma empresa; se acredita esa cuenta sin modificar valoración. Es para bonificaciones que correspondan a ese tratamiento, no para convertir un descuento de precio de compra en ingreso libremente. Se distribuye entre líneas de la factura para controlar importes ya acreditados. Las devoluciones posteriores toman el neto restante después de descuentos/bonificaciones; sin notas monetarias previas se conserva el redondeo acumulado original. Un documento completamente acreditado no admite otra nota monetaria; una devolución física sin importe necesita un flujo independiente.

Vista previa muestra neto, IVA, total, reducción de inventario/costo y saldo posterior, además de valores anterior y nuevo por artículo en descuentos. Solo se registra al confirmar. Cantidad, valoración, configuración o saldo cambiados invalidan la revisión. Facturas, pagos y estado de cuenta consideran ambas modalidades con los mismos totales de notas; aplicación de saldos a favor entre facturas sigue pendiente. La distribución entre inventario y costo requiere soporte documental del usuario.

Referencias de diseño: IAS 2, descuentos sobre costo de compra, https://www.ifrs.org/issued-standards/list-of-standards/ias-2-inventories/ ; IFRIC, distinción entre descuentos de compra y reembolsos de gastos, https://www.ifrs.org/content/dam/ifrs/supporting-implementation/agenda-decisions/2004/ias-2-discounts-and-rebates-nov-04.pdf . No se promete equivalencia completa con SAP B1.

Validación: 208 comprobaciones HTTP en base desechable y 35 pruebas frontend; compilación, lint y modelo/migración aprobados. Incluye rollback, concurrencia, permisos, USD, IVA, devolución posterior, inventario agotado y vista previa obsoleta. AddNotasCreditoSinCantidad aplicada con protección para no eliminar auditoría en una reversión de migración. Instalación conservó 3 facturas, 0 notas, 18 asientos, cantidades agregadas 2032 y valoración Q201295. API/frontend iniciados; revisión visual autenticada pendiente de inicio de sesión. No se registraron documentos en Ferreteria Demo.

Revisión visual autenticada completada el 01/10/2026: ambas modalidades visibles y funcionales en Ferreteria Demo. Factura ERQER-123564 carga TECLADO y neto pendiente Q500; descuento ofrece reparto GTQ y bonificación muestra cuentas de costo/gasto. No se ingresaron importes ni se confirmó una nota. Se recargó la versión antigua conservada por el navegador y el usuario volvió a iniciar sesión.
