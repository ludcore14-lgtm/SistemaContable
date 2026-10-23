# Anticipos a proveedores

Implementación basada en el estado local de SistemaContable del 2 de octubre de 2026. Se preservaron los cambios locales de aplicación de saldos a favor. No se modificaron datos de la base de la aplicación.

## Integración y decisiones

`AnticipoProveedor` registra proveedor, empresa, moneda, cuenta del activo, cuenta de salida, comprobante, fecha, importe original, tipo de cambio e importe GTQ. No tiene FacturaId y no crea PagoProveedor.

`AplicacionAnticipoProveedor` vincula un anticipo y una factura. Cada solicitud aplica un importe a una factura; se pueden repetir operaciones para distribuir el anticipo entre varias facturas o aplicar varios anticipos a una misma factura. Ambas entidades deben pertenecer a la misma empresa, proveedor y moneda.

`ReversionAnticipoProveedor` referencia exclusivamente el registro o una aplicación. La reversión es completa respecto del documento seleccionado. Para devolver parte de una aplicación se revierte y se registra una aplicación corregida. No se borra ni se modifica el documento original. Para revertir un registro se deben revertir primero todas sus aplicaciones vigentes.

Las tres entidades heredan la auditoría existente y guardan usuario, SolicitudId y HuellaSolicitud. Los índices únicos protegen solicitudes, comprobantes, asientos y reversiones. Las relaciones compuestas protegen la empresa del proveedor, anticipo y factura. Las cuentas y asientos se validan por empresa en el servicio, siguiendo el patrón actual.

Se reutiliza ApplicationDbContext, el catálogo de cuentas, los períodos contables, los modelos de asiento y detalle y el filtro de seguridad. SaldosCompra centraliza el saldo pendiente de factura, incluyendo notas, pagos vigentes, traslados de saldos y aplicaciones de anticipos vigentes. El listado de facturas, pagos, notas, reversiones de pagos, saldos a favor y estado del proveedor consultan el saldo integrado. Las consultas históricas solo consideran movimientos y reversiones hasta el corte.

Todas las escrituras usan transacciones Serializable y el mismo bloqueo de empresa que compras e inventario (`inventario-movimientos-{empresa}`). Las aplicaciones de saldos también usan ahora ese bloqueo, para evitar que compitan con anticipos y pagos por la misma deuda. Las fechas no pueden preceder a operaciones posteriores ya registradas.

Cada operación tiene vista previa y confirmación con huella ligada al usuario y a los datos revisados. Una solicitud confirmada se puede reintentar sin duplicar documentos; cambiar sus datos genera conflicto. Los asientos automáticos de anticipos y reversiones quedan protegidos contra edición y anulación manual.

## Contabilidad

Registro: Debe Anticipos a proveedores; Haber Caja/Banco. La contabilización utiliza GTQ. Para un anticipo USD desembolsado desde GTQ se guarda la tasa documentada y ambos importes.

Aplicación: Debe Cuentas por Pagar, usando la cuenta que conserva la factura; Haber Anticipos a proveedores, usando la cuenta que conserva el anticipo. En USD se consume proporcionalmente la base contable restante de cada documento. La última aplicación absorbe los centavos restantes. La diferencia se registra en las cuentas existentes 6.2 (pérdida) o 4.3 (ganancia).

Reversión: copia exactamente el asiento original intercambiando Debe/Haber e importes originales. Restaura la deuda y disponibilidad cuando revierte una aplicación. Cuando revierte el anticipo completo, elimina su disponibilidad y devuelve contablemente la salida de tesorería. Es un registro contable; no ordena transferencias bancarias.

El estado del proveedor muestra anticipos disponibles como activo separado de las cuentas por pagar. Solo las aplicaciones y sus reversiones modifican el saldo de deuda.

## Monedas y límites

Se admiten GTQ y USD para anticipos y facturas. GTQ exige tipo de cambio 1. Los desembolsos se realizan desde cuentas GTQ 1.1.1.1 / 1.1.2.1 o sus subcuentas, igual que pagos existentes. La tesorería USD requiere valoración propia del banco y queda fuera de esta versión.

Las transferencias existentes de saldos a favor no conservan base GTQ. Se bloquea la aplicación de anticipos a una factura USD que tenga esos traslados; también se bloquea un traslado USD entre facturas con aplicaciones vigentes de anticipos. Esto evita mezclar bases contables desconocidas. No se corrigen ni recalculan documentos anteriores.

Se reservan las cuentas activas de movimiento 1.1.6.1 (GTQ) y 1.1.6.2 (USD), incluidas sus subcuentas. PrepararCatalogo incorpora estas definiciones, pero no se ejecutó contra la base de la aplicación. Si los códigos ya existen con otra configuración, la herramienta rechaza sobrescribirlos.

El historial pagina 50 anticipos. El selector de facturas muestra hasta 200 pendientes de la empresa, ordenadas por vencimiento; la API permite aplicar a cualquier factura válida por identificador. Cada solicitud aplica un anticipo a una factura; no existe confirmación colectiva de varias facturas en una sola transacción.

## API y permisos

Base: `/api/empresas/{empresaId}/anticipos-proveedor`.

| Operación | Ruta | Permiso |
| --- | --- | --- |
| Consultar opciones/historial | GET opciones / GET raíz | compras.anticipos.ver |
| Revisar/registrar | POST vista-previa / POST raíz | compras.anticipos.crear |
| Revisar/aplicar | POST aplicaciones/vista-previa / POST aplicaciones | compras.anticipos.aplicar |
| Revisar/revertir | POST reversiones/vista-previa / POST reversiones | compras.anticipos.revertir |

Los permisos siguen la sincronización y asignación de roles existentes. Ver no concede crear, aplicar ni revertir. La interfaz se incorpora al menú de Compras y conserva importes monetarios como cadenas para evitar pérdida de centavos en JavaScript.

## Activación pendiente

La migración `20261002062502_AddAnticiposProveedor` crea únicamente las tres tablas nuevas, restricciones e índices. No actualiza ni elimina filas anteriores. Fue generada y probada en una base nueva temporal; no se aplicó a SistemaContable.

Antes de usar el módulo, revisar y aplicar esa migración aditiva con el procedimiento habitual del proyecto, configurar las cuentas de anticipos y asignar los cuatro permisos a los roles correspondientes. No ejecutar Down sobre una base que contenga anticipos, porque elimina las tablas del módulo.

## Verificación

- Backend .NET: compilación correcta, cero errores.
- Frontend TypeScript/Vite: compilación correcta.
- ESLint: sin errores.
- Frontend: 36 pruebas correctas, incluyendo precisión monetaria de anticipos.
- SistemaContable.AnticiposTests: 52 comprobaciones correctas en una base SQL Express nueva y temporal, eliminada al finalizar. Incluye migración/modelo, documentos sin factura, asientos, parcialidad, varios anticipos/facturas, aislamiento, USD, centavos, cortes históricos, huellas, reintentos, concurrencia, rollback y permisos.
- Regresión de compras: las primeras 151 comprobaciones pasan; se detiene en una nota de crédito que supera el saldo pendiente. El mismo fallo aparece en la copia original sin cambios.
- Regresión de seguridad: las primeras 65 comprobaciones pasan; falla la expectativa de respuesta para un token sin empresa. El mismo fallo aparece en la copia original sin cambios.

Las dos suites anteriores aún no completan su ejecución. No se cambió la regla de notas de crédito ni el comportamiento del token para hacer pasar pruebas ajenas al módulo.

Para ejecutar la nueva suite con SQL Express:

```powershell
$env:SISTEMA_TEST_SQL_SERVER = '.\SQLEXPRESS'
dotnet run --project backend\SistemaContable.AnticiposTests
```

La suite genera un nombre aleatorio de base de pruebas y nunca toma la conexión de producción de appsettings.
