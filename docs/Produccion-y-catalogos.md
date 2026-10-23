# Producción y carga de catálogos

## Carga desde Excel
En Inventarios → Catálogos, abre **Carga masiva desde Excel** y descarga la plantilla. Conserva los encabezados y las hojas. Completa unidades y bodegas nuevas y los artículos que las referencian por código. También puedes referenciar unidades o bodegas activas existentes. Usa SI o NO en PermiteDecimales y Venta, Produccion o ActivoFijo en TipoProducto. Para artículos Venta ingresa únicamente PrecioVentaGTQ, con dos decimales como máximo. PrecioVentaUSD se calcula automáticamente con la tasa Banguat del día; la revisión muestra la tasa y los precios que se conservarán al confirmar. En Articulos deja Codigo vacío para generar el siguiente IT-.

Selecciona el archivo, revisa los datos y confirma la carga. Máximo 1000 registros en total. La carga crea artículos nuevos sin sobrescribir códigos. Reutiliza unidades y bodegas idénticas y acepta referencias repetidas si sus datos coinciden. Para nuevas unidades y bodegas asigna códigos UND- y BDG-; el Codigo del Excel sirve de alias para los artículos de ese mismo archivo. También se pueden referenciar unidades y bodegas activas existentes por código o nombre exacto. No carga saldos ni costos. Si cualquier fila es inválida, no se guarda ninguna. Si otro usuario cambia un catálogo durante la revisión, vuelve a revisar antes de confirmar. El permiso requerido es Crear elementos de inventario.

## Producción
1. Crea en Catálogos los materiales y el artículo terminado con sus unidades.
2. Registra las existencias y los costos de los materiales, mediante compra con recepción o carga inicial. Activa la integración contable del inventario y un período abierto. La primera fabricación abre automáticamente la valoración del terminado si no tiene existencias previas; si ya tiene saldo sin costo, primero debe valorarse.
3. En Producción → Recetas y órdenes, registra una receta indicando materiales por una unidad terminada.
4. Crea una orden con cantidad a fabricar, bodega de materiales y bodega de terminados. Esto reserva los materiales sin consumirlos. Las ventas y ajustes respetan las reservas.
5. Al terminar físicamente la fabricación, abre la orden y confirma la producción. Se consumen los materiales y se ingresa el terminado en una sola transacción.
6. Abre el detalle para consultar cantidades, unidades de medida, disponibilidad, costo estimado antes de fabricar, costo histórico confirmado y número de asiento. Consulta además movimientos y valoración. El costo del terminado es el valor exacto de los materiales consumidos, usando el promedio vigente al confirmar.

Configura en cada rol los permisos de Producción: consultar, editar recetas, crear órdenes, confirmar y anular. Estos permisos no se conceden automáticamente a los roles existentes.

Editar una receta afecta órdenes futuras; las órdenes existentes conservan su receta. Anular una pendiente libera sus reservas. Anular una producida restituye cantidades y costos y anula su asiento, pero se bloquea si los artículos tienen movimientos o correcciones posteriores o si el período está cerrado.

La integración actual usa una cuenta global de inventario: la producción transfiere valor entre artículos dentro de esa cuenta, con debe y haber iguales y sin cambiar el valor agregado ni generar ingreso o gasto. Mano de obra, gastos indirectos, mermas y fabricación parcial quedan para una etapa posterior.

## Validación
Validación del 9 de octubre de 2026: 74 comprobaciones de Producción y carga de catálogos, más 32 de costos iniciales y primera compra, aprobadas en bases temporales. Compilación y ESLint correctos. El navegador verificó creación de receta y orden, confirmación de dos unidades, costo histórico y anulación con reversión. La base ficticia fue eliminada y no se copiaron sus datos a la empresa real.


Las recetas nuevas reciben un código REC-000001 correlativo por empresa, generado bajo bloqueo al guardar. El campo es visible y de solo lectura. El nombre proviene automáticamente del producto terminado seleccionado y también es de solo lectura. Editar conserva el código de la receta; las recetas anteriores no se renumeran. Validación actualizada: 79 comprobaciones de Producción y carga de catálogos aprobadas, incluida creación concurrente y conservación de códigos anteriores.

## PDF de órdenes y presentación de números
En Producción → Recetas y órdenes, abrir Ver detalle y pulsar Imprimir / Guardar PDF. En la ventana de impresión seleccionar Guardar como PDF. El documento contiene empresa, número y estado de orden, producto terminado, cantidades, bodegas, materiales, costos estimados o históricos, asiento y responsables con fechas. Las órdenes anuladas quedan identificadas. Los botones y formularios de confirmación/anulación se excluyen de la impresión.

La presentación de importes y cantidades elimina ceros decimales finales: 5.0000 → 5; 5.2500 → 5.25. Se aplica a las pantallas y documentos de ventas, compras, inventarios, producción y contabilidad. Se mantienen la precisión almacenada, los cálculos, la serialización y las validaciones de entrada. Los formatos contables de centavos y costos conservan dígitos grandes sin convertir cadenas exactas a double.

## Referencia en ventas de contado sin anticipo
En una venta sin anticipo, efectivo, transferencia y tarjetas de débito/crédito no solicitan referencia del cobro. Cheque muestra Número de cheque obligatorio, conserva ceros iniciales y admite hasta 100 caracteres. Al cambiar de medio de pago se limpia la referencia previa. El servidor valida número no vacío para cheque y rechaza el cobro completo sin dejar factura ni asientos si falta. La aplicación parcial de anticipos conserva la referencia del pago restante.
Validación: compilación del frontend y API, revisión del frontend y 242 comprobaciones de facturación en una base temporal aislada, incluyendo pagos sin referencia, cheque vacío/espacios, número válido y longitud máxima.

## Control del precio frente al costo de producción
Al crear una orden se abre su detalle con el costo de materiales, costo por unidad y precio GTQ del producto terminado. Para productos de venta, precio no definido o inferior al costo unitario advierte y bloquea Confirmar producción. El mínimo se redondea hacia arriba al centavo: costo Q2.1234 requiere precio mínimo Q2.13. Se compara por unidad, nunca contra el total del lote; los intermedios de producción sin precio comercial quedan exentos.
Actualizar el precio en Inventarios → Catálogos → Artículos → Editar, luego volver a la orden y pulsar Actualizar costo y precio. El servidor recalcula el consumo real y comprueba el precio dentro de la misma transacción antes de ingresar el terminado. Un bloqueo revierte apertura de valoración, consumos, entrada y asientos; mantiene pendiente la orden y sus reservas. Las órdenes previas conservan su costo histórico y pueden mostrar la advertencia frente al precio actual.
Validación: 89 comprobaciones de producción/carga masiva, compilación de API/frontend y revisión del frontend. Prueba visual aislada Q2000/Q2350: advertencia y confirmación deshabilitada; precio corregido a Q2500 habilita confirmar después de actualizar. Captura: Produccion-precio-insuficiente.png.

## Costo automático en entradas manuales
Registrar movimiento → Entrada muestra Último costo unitario registrado GTQ en campo de solo lectura. Recupera el evento más reciente entre apertura de valoración, movimientos valorados y correcciones de costo del artículo en la empresa. Usa GTQ y funciona incluso sin existencias. Si no existe histórico se exige registrar primero el costo inicial en Costos y valoración.
El formulario envía UsarUltimoCosto y el servidor resuelve el costo dentro del bloqueo y transacción del movimiento. Ignora el importe manual enviado en ese modo. Un reintento usa el costo original de su movimiento para no duplicar ni cambiar la entrada después de otras operaciones. Los documentos de compra/producción y ajustes con costos documentados conservan su propio flujo.
Validación: 99 comprobaciones de producción/catálogo/inventario, incluyendo apertura 300 frente a entrada manipulada 10, corrección a 350, reposición desde existencia cero, reintento y falta de histórico. API/frontend compilan y frontend pasa revisión. Captura Entrada-costo-automatico.png.
