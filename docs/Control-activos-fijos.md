# Control individual y custodia de activos fijos

Ubicación: Contabilidad → Activos fijos.

El catálogo continúa definiendo el producto. El módulo nuevo permite registrar una ficha por equipo usando artículos activos cuyo comportamiento sea Activo fijo, incluidos los tipos personalizados basados en ese comportamiento.

## Flujo disponible

1. Crear o elegir el artículo de Activo fijo en Inventarios.
2. Registrar al empleado en la pestaña Empleados; no requiere usuario de acceso.
3. Registrar el equipo con código automático EQ-, serie opcional, descripción, fecha y referencia de adquisición. El costo promedio de inventario y la bodega inicial se obtienen automáticamente.
4. Asignar el equipo a un empleado activo con fecha y motivo. La ubicación se obtiene automáticamente de su área.
5. Consultar la ficha e historial. Para cambiar de responsable, registrar primero la devolución y luego la nueva entrega.

Las series son únicas por empresa, incluso para equipos dados de baja. La ficha conserva las operaciones, nombres históricos de los empleados y usuario que registra cada evento. Una baja de control conserva la información y bloquea nuevas asignaciones.

## Permisos configurables

- Ver activos fijos y responsables: contabilidad.activos.ver.
- Registrar activos fijos y bajas de control: contabilidad.activos.registrar.
- Asignar y recibir activos fijos: contabilidad.activos.asignar.
- Administrar empleados de activos fijos: contabilidad.activos.empleados.

Se necesita el permiso de consulta para acceder al menú, además del permiso correspondiente para cada operación.

## Alcance contable

Esta entrega implementa el registro individual y la custodia. El costo obtenido del inventario se conserva como referencia; no capitaliza el bien ni sustituye una factura o asiento de adquisición. Las asignaciones, devoluciones y bajas de control no generan asientos ni movimientos de bodega. El registro limita las fichas activas a las unidades disponibles y muestra un mensaje si faltan existencias o valoración.

La configuración de vida útil, valor residual, capitalización, depreciación lineal mensual y baja contable está disponible desde el botón Contabilidad del equipo. Consulta Depreciacion-activos.md para requisitos, cálculo, permisos y alcance. Las bajas de control de equipos capitalizados se realizan mediante la baja contable.

## Evidencia

- 35 comprobaciones de activos fijos aprobadas: aislamiento por empresa, permisos, series únicas, idempotencia del alta, fechas, versiones, doble asignación, devoluciones, historial y concurrencia.
- 41 comprobaciones de regresión de tipos de artículos y servicios aprobadas.
- Compilación y revisión del frontend completadas.
- Prueba mediante navegador en base aislada: registro de una laptop, asignación a una empleada y consulta de ficha e historial. Captura: Activos-fijos-prueba.png. Los datos son ficticios y la base temporal fue eliminada.
- API real disponible después de activar: HTTP 200 en la consulta de empresas.

Antes de aplicar la migración AddControlActivosFijos se creó y verificó el respaldo SistemaContableDb_antes_activos_fijos_20261008_222153.bak. Se comprobó que los datos históricos de artículos, inventario, ventas, anticipos y contabilidad se conservaron. La empresa inicia el módulo con cero empleados y cero equipos; no se copiaron registros de prueba.


