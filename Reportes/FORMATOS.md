> **Actualización de integración (15/10/2026):** los 21 formatos ya están conectados a datos del servidor. Impresión, descarga y correo utilizan el FRX de la empresa, con respaldo original como alternativa. Los resúmenes se abren en Ventas → Reporte de ventas y Compras → Reporte de compras. El kárdex utiliza las fechas y el artículo consultados. El catálogo dinámico para dar de alta futuros reportes SQL continúa pendiente. Las descripciones de preparación que aparecen más abajo corresponden a la etapa anterior.

# Formatos editables existentes

Los formatos se prepararon a partir de los documentos y libros imprimibles actuales. No son descargas de datos de clientes. Cada archivo nuevo tiene datos ficticios de vista previa, sin conexión SQL ni credenciales. El recetario ya integrado se conservó intacto.

**Estado:** solo el recetario está conectado a la aplicación. Los otros 20 diseños están listos para editar; su conexión a datos, permisos y menú se realizará con el catálogo dinámico pendiente. No se ha cambiado la impresión actual de esos módulos.

| Módulo | Formato | Estado |
|---|---|---|
| Consultas | Recetario.frx | Integrado |
| Inventarios | Kardex.frx | Preparado, conexión pendiente |
| Ventas | ResumenVentas.frx | Preparado, conexión pendiente |
| Compras | ResumenCompras.frx | Preparado, conexión pendiente |
| Ventas | Cotizacion.frx | Preparado, conexión pendiente |
| Ventas | OrdenVenta.frx | Preparado, conexión pendiente |
| Ventas | FacturaVenta.frx | Preparado, conexión pendiente |
| Ventas | EntregaVenta.frx | Preparado, conexión pendiente |
| Ventas | NotaCreditoVenta.frx | Preparado, conexión pendiente |
| Ventas | ReciboCobro.frx | Preparado, conexión pendiente |
| Ventas | ReciboAnticipoCliente.frx | Preparado, conexión pendiente |
| Ventas | SaldoFavorCliente.frx | Preparado, conexión pendiente |
| Ventas | LiquidacionTarjetas.frx | Preparado, conexión pendiente |
| Compras | PagoProveedor.frx | Preparado, conexión pendiente |
| Compras | ChequeProveedor.frx | Preparado, conexión pendiente |
| Produccion | OrdenProduccion.frx | Preparado, conexión pendiente |
| Contabilidad | LibroDiario.frx | Preparado, conexión pendiente |
| Contabilidad | LibroMayor.frx | Preparado, conexión pendiente |
| Contabilidad | BalanceComprobacion.frx | Preparado, conexión pendiente |
| Contabilidad | BalanceGeneral.frx | Preparado, conexión pendiente |
| Contabilidad | EstadoResultados.frx | Preparado, conexión pendiente |

## Cómo abrirlos

- Abre `Reportes/Accesos`, entra al módulo y ejecuta el archivo `Editar-...cmd` que corresponda. Selecciona la empresa; se abrirá su plantilla y se creará un respaldo previo.
- También puedes ejecutar `Herramientas-Kensei/Reportes/Editar-Reporte.cmd` en la raíz y elegir módulo, formato y empresa.
- Los originales se guardan en `Reportes/Originales/Módulo`; las versiones de empresa, en `Reportes/Empresas/Nombre de empresa/Módulo`. Guarda con Ctrl+S en la plantilla de la empresa.
- En FastReport, los nuevos formatos incluyen parámetros de encabezado y una tabla `Lineas` con datos ficticios para ver su disposición. La consulta SQL deberá entregar esos campos al conectarlos. El aviso de datos ficticios se debe retirar en la integración de datos reales.
- Los importes de vista previa son ejemplos para diseño; no constituyen cálculos contables ni documentos reales.
- El recetario personalizado mantiene su estructura original y no incluye estos datos ficticios.

Inventarios incluye ahora Kardex.frx. Ventas y Compras incluyen ResumenVentas.frx y ResumenCompras.frx, con parámetros de período (día, semana de lunes a domingo, mes o rango), fecha de referencia, Desde/Hasta y agrupación. Sus parámetros todavía no tienen formulario ni cálculo automático de fechas en KENSEI: eso corresponde a la integración pendiente. El kárdex se filtra por artículo, bodega y rango, y muestra cantidades, no valoración de costos. Agenda y ActivosFijos permanecen preparados para futuros formatos.
