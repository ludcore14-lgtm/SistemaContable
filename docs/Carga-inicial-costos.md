# Carga inicial de cantidades y costos

Ubicación: Inventarios → Costos y valoración → Carga inicial desde Excel.

Selecciona los tipos de artículos y descarga la plantilla filtrada. Solo incluye artículos físicos activos pendientes de valoración. Completa Cantidad, CostoGTQ, Motivo y ReferenciaDocumento; revisa los datos y confirma la carga. La identificación del artículo está protegida. Se admiten hasta 1000 filas; no se aceptan fórmulas.

Si ya existen unidades, la cantidad debe coincidir con las existencias y la operación solamente incorpora su valoración. Si no hay existencias, se registra una entrada a la bodega predeterminada y su costo en una misma operación. El costo es unitario en GTQ. Un cero explícito es válido; un costo vacío no lo es. No se reemplazan valoraciones existentes.

El registro individual utiliza los mismos cuatro campos y validaciones. Cuando hay existencias, la cantidad aparece automáticamente y no se modifica. La revisión no guarda datos; la confirmación es atómica e impide duplicados por reintentos. Un cambio de existencias después de revisar exige repetir la revisión.

Se requiere permiso para crear valoraciones y, si se agregan unidades, para registrar movimientos. Con integración contable activa, la apertura utiliza patrimonio y respeta cuentas y períodos configurados.

## Compras

La factura de compra con entrada de inventario registra cantidad y costo juntos. La primera recepción abre automáticamente la valoración si el artículo empieza sin existencias. Si ya existen unidades sin costo, primero debe valorarse ese saldo. No debe repetirse una compra recibida mediante una carga inicial. El flujo disponible corresponde a factura de compra con recepción; no se implementa aquí una orden de compra.

La carga de catálogos crea artículos, unidades y bodegas; las existencias y sus costos pertenecen a entradas, compras con recepción o cargas iniciales.

## Activos fijos

El costo de referencia del equipo se obtiene del costo promedio de inventario y se conserva al registrar su ficha. No utiliza el precio de venta. El registro informa si faltan existencias o valoración, y limita las fichas activas a las unidades disponibles. La ubicación inicial corresponde a la bodega predeterminada; al asignar, se obtiene del área del empleado, que debe estar registrada. Al devolver, utiliza la bodega predeterminada.
