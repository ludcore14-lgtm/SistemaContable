# Conciliación bancaria: revisión y diseño inicial

SistemaContable · 2 de octubre de 2026.

## Código actual revisado

No se encontraron entidades, controladores ni servicios de cuentas bancarias o conciliaciones. La tesorería se representa mediante CuentaContable; el catálogo contempla Bancos GTQ (1.1.2.1) y Bancos USD (1.1.2.2), pero CuentaContable no declara una moneda ni identifica una cuenta bancaria real.

AsientoContable contiene empresa, período, fecha, número, concepto, moneda, tasa y estado de anulación. DetalleAsiento identifica la cuenta y conserva Debe/Haber en GTQ e importes originales. El mayor existente calcula el saldo anterior con todo el historial vigente anterior al inicio y los movimientos dentro del rango. No hay una tabla adicional de movimientos de banco que deba duplicarse.

Los asientos manuales se pueden modificar y anular mediante AsientoContableService. Las conciliaciones deberán coordinarse con ese flujo; proteger únicamente la pantalla de conciliación no protege un cierre contra cambios posteriores en el libro. También deben contemplarse los asientos generados por compras, anticipos e inventario y las nuevas operaciones con fecha anterior al corte.

La seguridad utiliza CatalogoPermisos, AccesoAplicacionFilter y asignaciones actuales en base de datos. La interfaz filtra el menú y las acciones mediante puede(). ApplicationDbContext, configuraciones EF, auditoría y ServiceCollectionExtensions proporcionan los puntos de integración existentes.

## Alcance propuesto

Conciliar una cuenta bancaria real y un rango de fechas contra las líneas contables existentes. Registrar el estado de cuenta, relacionar movimientos, explicar pendientes y guardar un cierre verificable. No crear pagos, transferencias ni asientos ficticios para hacer coincidir saldos.

Alcance confirmado por el usuario: iniciar con ingreso manual de movimientos; incorporar después Excel, CSV y PDF. Actualmente no dispone de un estado bancario de muestra. Primera implementación: GTQ, con estructura de importación normalizada para que todas las cargas pasen por las mismas validaciones. El importador de cada formato se define con una muestra real; no se presupone que todos los bancos usan iguales columnas o signos. PDF requerirá distinguir texto/tablas de documentos escaneados y revisar la extracción antes de guardarla.

USD queda preparado mediante moneda explícita en la cuenta bancaria. Su activación debe verificar cómo se conservan los importes originales de las líneas de tesorería; no se pueden inferir dólares dividiendo todo el saldo GTQ por la referencia Banguat de hoy. Los movimientos históricos conservan sus tasas originales.

## Modelo integrado

| Entidad | Responsabilidad |
| --- | --- |
| CuentaBancaria | Empresa, banco, alias/referencia de cuenta, moneda, cuenta contable de movimiento asociada y estado activo |
| ConciliacionBancaria | Cuenta bancaria, rango, saldos inicial/final del extracto, estado borrador/cerrada, versión, solicitud, huella, usuario y fechas de auditoría |
| MovimientoExtractoBancario | Fecha, referencia, concepto, importe firmado, orden y origen de carga; pertenece a la conciliación |
| CoincidenciaConciliacion | Agrupa una o varias líneas del extracto y una o varias líneas contables, con sumas iguales en la misma moneda |
| LineaCoincidenciaBancaria / LineaCoincidenciaContable | Vinculan cada movimiento original sin duplicar importes ni permitir que se concilie dos veces |
| EventoConciliacion | Registra cambios, retiro de coincidencias, cierre y reapertura con usuario, fecha y motivo |
| InstantaneaCierreConciliacion | Conserva los valores y documentos que sustentaron el cierre, sus pendientes y la huella contable |

Las claves y relaciones se validan por empresa. No se debe compartir una cuenta contable de movimiento entre cuentas bancarias físicas diferentes: los asientos existentes no permiten distinguirlas. Si Bancos GTQ es una cuenta genérica con movimientos históricos, estos requieren identificación y conciliación inicial; no se repartirán automáticamente entre bancos.

No se convertirá una cuenta de movimiento con historial en agrupadora creando subcuentas sin revisar las reglas del plan de cuentas. La configuración y cualquier reclasificación posterior serán operaciones explícitas, fuera de la carga del extracto.

## Reglas de saldos y coincidencias

Los movimientos del extracto se normalizan desde la perspectiva de la empresa: entradas positivas, salidas negativas. Para un banco activo en GTQ, las líneas del libro utilizan Debe menos Haber. La importación debe indicar cómo traducir los términos débito/crédito de cada banco; no asumir que coinciden con el Debe/Haber contable.

1. El saldo inicial del extracto más sus entradas menos sus salidas debe ser igual al saldo final informado, al centavo.
2. El saldo contable al corte se obtiene de todo el historial vigente de la cuenta, sin limitarlo a las filas importadas.
3. El libro debe incluir pendientes anteriores que todavía no fueron conciliados, incluso si su fecha precede al inicio del extracto actual.
4. Una coincidencia exige suma igual, moneda igual y líneas pertenecientes a la misma cuenta/empresa. Fecha o referencia parecidas solo generan sugerencias; nunca confirmaciones automáticas.
5. Se permiten agrupaciones para depósitos o pagos consolidados. Una línea completa solo puede pertenecer a una coincidencia vigente; el fraccionamiento de líneas queda fuera de la primera versión.
6. Anulados no son elegibles. Asientos inversos vigentes son movimientos independientes y no deben desaparecer silenciosamente.
7. Los importes se operan en decimal en el backend y se conservan como cadenas/centavos exactos en el frontend.

Para el cierre inicial, los movimientos del banco sin contabilizar deben resolverse mediante los asientos existentes y luego relacionarse. Los pendientes del libro pueden trasladarse al siguiente corte con identificación y motivo.

**Saldo bancario ajustado = saldo final del extracto + entradas pendientes del libro − salidas pendientes del libro.** Debe coincidir con el saldo del libro al corte. La igualdad de saldos por sí sola no basta: no se permite compensar movimientos del banco desconocidos entre sí para ocultarlos.

Ejemplo: libro Q10,000; banco Q9,950; comisión bancaria Q50 sin registrar. La conciliación informa esa comisión pendiente. El usuario registra el asiento de comisión por el flujo contable existente; el libro pasa a Q9,950 y la línea de banco se puede relacionar. La conciliación no crea ese asiento automáticamente.

## Cierre, reapertura e integridad

El borrador permite editar el extracto y las coincidencias con control de versión. Las acciones usan SolicitudId para reintentos y rechazan una solicitud repetida con datos distintos. El cierre utiliza vista previa y confirmación de huella calculada en el servidor sobre extracto, coincidencias, pendientes y líneas contables actuales.

No se cierra con datos cambiados desde la revisión, movimientos bancarios sin resolver, discrepancia de saldo ni referencias a líneas anuladas/modificadas. No se exige cerrar el período contable para conciliar un banco; ambos cierres son conceptos diferentes.

Un cierre conserva una instantánea inmutable. La reapertura requiere permiso separado y motivo, conserva el cierre anterior y debe rechazar dependencias de conciliaciones posteriores que utilicen su saldo o pendientes.

Antes de implementar el cierre definitivo se debe cubrir la concurrencia con modificaciones, anulaciones y nuevas contabilizaciones retroactivas. El bloqueo usado por compras/inventario no es suficiente por sí solo: los asientos manuales actuales no participan de ese mismo bloqueo. El diseño debe coordinar ambas escrituras y proteger movimientos conciliados, o invalidar explícitamente el cierre ante cambios; no presentar un cierre histórico como vigente si su libro cambió.

## Interfaz

Contabilidad → Conciliaciones bancarias:

1. Configurar/seleccionar la cuenta bancaria y su cuenta contable.
2. Crear borrador con rango y saldos del extracto.
3. Ingresar o importar movimientos y revisar el total antes de guardarlos.
4. Comparar extracto y libro en dos listas; seleccionar líneas y revisar coincidencias.
5. Consultar pendientes y diferencias; registrar ajustes por el flujo existente cuando corresponda.
6. Revisar el cierre, confirmar y conservar su reporte.

Se muestran saldos iniciales/finales, pendientes anteriores, entradas/salidas pendientes, diferencia de conciliación, estado y auditoría. No se incluyen tokens, credenciales bancarias ni conexión directa con cuentas bancarias.

## Permisos propuestos

| Código | Acción |
| --- | --- |
| contabilidad.bancos.ver | Consultar cuentas bancarias |
| contabilidad.bancos.administrar | Configurar o desactivar cuentas bancarias |
| contabilidad.conciliaciones.ver | Consultar conciliaciones y reportes |
| contabilidad.conciliaciones.editar | Crear borradores, cargar extractos y relacionar movimientos |
| contabilidad.conciliaciones.cerrar | Revisar y confirmar cierres |
| contabilidad.conciliaciones.reabrir | Reabrir con motivo y control de dependencias |

Los permisos no conceden crear o modificar asientos; los ajustes mantienen las autorizaciones contables existentes. La activación debe asignar los permisos de manera explícita; no modificar roles ajenos al alcance autorizado.

## Implementación y pruebas siguientes

1. Catálogo bancario y modelo EF con migración exclusivamente aditiva.
2. Consulta integrada del mayor y pendientes, sin duplicar movimientos de compras/anticipos.
3. Borradores y extracto normalizado; importador según el formato confirmado.
4. Coincidencias y controles de duplicados, empresa, moneda y versiones.
5. Cierre/reapertura, instantánea, protección de integridad y huella.
6. Pantallas y permisos; pruebas en una base temporal independiente.

Pruebas requeridas: saldos anteriores, pendientes arrastrados, signos, centavos, coincidencia individual/agrupada, duplicados dentro/entre cargas, solapamiento de rangos, reintentos, huella obsoleta, empresas distintas, asientos anulados, modificaciones y contabilizaciones retroactivas concurrentes, reapertura dependiente, permisos y ausencia de efectos contables al importar/conciliar.

## Estado de esta etapa

Se completó la revisión del código y este diseño inicial. **No se implementó ni activó todavía el módulo**, no se crearon cuentas bancarias, no se modificaron documentos, no se ejecutaron migraciones y no se cambiaron roles. No corresponde afirmar que pasaron builds o pruebas de un módulo aún no implementado.
