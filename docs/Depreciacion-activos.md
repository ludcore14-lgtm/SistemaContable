# Contabilidad de activos fijos

Ubicación: Contabilidad → Activos fijos → botón Contabilidad del equipo.

## Configurar y capitalizar

1. Verifica que el equipo tenga su ficha y que una unidad esté registrada y valorada en inventario.
2. La integración contable de inventario debe estar activa y conciliada. La fecha de capitalización debe estar en un período abierto y no preceder el inicio de esa integración.
3. Selecciona bodega, fecha, mes inicial, vida útil en meses, residual y cinco cuentas: activo, depreciación acumulada, gasto de depreciación, ganancia por baja y pérdida por baja. Deben ser cuentas activas de movimiento de la empresa. La acumulada usa tipo Activo con saldo acreedor; gasto y pérdida usan Gasto; ganancia usa Ingreso.
4. Revisa el asiento y confirma. El costo se calcula automáticamente con la valoración vigente y el redondeo del saldo contable de inventario. No es el precio de venta y puede diferir del costo de referencia histórico de la ficha.

La confirmación retira una unidad y su costo del inventario y debita la cuenta del activo, conservando la conciliación contable. La ficha continúa disponible para asignación a empleados, independientemente de las existencias comerciales. Asignar o devolver no vuelve a mover cantidades.

Las cuentas, vida útil, residual e inicio se conservan al confirmar. Esta versión no modifica estimaciones ya capitalizadas ni importa depreciación acumulada anterior. Las cuentas específicas se crean desde Plan de cuentas cuando no existan; no se crean ni seleccionan automáticamente.

## Registrar depreciación

Selecciona Registrar depreciación. La fecha corresponde al cierre del siguiente mes pendiente; solo se registra cuando el mes haya terminado. Completa motivo, revisa el asiento y confirma. El sistema debita gasto y acredita depreciación acumulada.

El cálculo es lineal: (costo − residual) / vida útil en meses. Los cargos usan el acumulado objetivo redondeado a centavos; el último mes conserva exactamente el residual. No se permiten saltos, duplicados, fechas futuras ni períodos cerrados. Se exige un cargo teórico mínimo de Q0.01 mensual. Un activo completamente depreciado conserva su residual y puede seguir en custodia.

La convención de esta entrega es por meses completos desde el primer día del mes seleccionado; el inicio puede definirse hasta doce meses adelante. No aplica porcentajes fiscales automáticamente. La vida útil es una estimación configurable. Como referencia conceptual del cálculo, consultar [IAS 16](https://www.ifrs.org/issued-standards/list-of-standards/ias-16-property-plant-and-equipment/?headerSearchOption=phrase).

## Registrar baja contable

1. Recibe primero el equipo si está asignado.
2. Registra los meses completos pendientes hasta el mes anterior a la baja.
3. Selecciona Registrar baja contable e indica fecha, motivo y recuperación neta, que puede ser cero.
4. Si hay recuperación, elige banco, caja o una cuenta por cobrar. Esto registra el importe contablemente; no ejecuta una transferencia ni sustituye una factura fiscal.
5. Revisa costo, acumulada, depreciación proporcional del mes de baja, valor en libros, recuperación y ganancia o pérdida. Confirma.

La operación registra la fracción del mes hasta la fecha de baja, retira el costo y el saldo de depreciación, cierra la ficha y bloquea futuras depreciaciones. La acumulada en el asiento de baja se presenta neta del cargo final. El valor actual en libros pasa a cero; la revisión histórica conserva el valor anterior. No se descuenta otra unidad: ya salió del inventario al capitalizar.

## Permisos e historial

Los permisos Configurar y capitalizar activos fijos, Registrar depreciación de activos fijos y Registrar bajas contables de activos fijos son configurables por rol. Ver activos fijos permite consultar el historial. La revisión no guarda datos y vence a los veinte minutos; si cambia el costo, equipo o las cuentas, debe repetirse.

Reintentar la misma solicitud no duplica asientos ni movimientos. Todas las confirmaciones son atómicas. Los asientos generados están protegidos de edición y anulación manual; esta entrega no incorpora reversiones contables desde el módulo de activos. La baja administrativa sigue disponible únicamente para equipos sin capitalizar.

## Validación de la entrega

57 comprobaciones nuevas de depreciación y baja contable, 41 de custodia, 32 de costos iniciales, 51 de valoración y 22 de asientos multimoneda: 203 aprobadas. Compilación y ESLint aprobados. El navegador verificó capitalización, cargo mensual Q200 e historial de baja en una base ficticia que se eliminó al finalizar.

Se verificó el respaldo SistemaContableDb_antes_depreciacion_20261009_180546.bak antes de aplicar AddDepreciacionActivos. La huella de equipos, empleados, eventos, ventas, artículos, existencias, costos y asientos históricos se conservó. La empresa real comenzó con cero capitalizaciones y cero operaciones nuevas de prueba.
