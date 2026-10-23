# Pagos a proveedores y comprobantes

En Compras > Pagos y abonos a proveedores, selecciona proveedor, factura pendiente, fecha, medio, cuenta e importe. Transferencia, depÃ³sito y cheque requieren una cuenta bancaria GTQ; efectivo admite caja o banco. La referencia es obligatoria, y para cheque se identifica como nÃºmero de cheque. El nÃºmero/comprobante no se puede repetir dentro de la misma cuenta, incluso si el pago se revirtiÃ³.

Revisar pago muestra el saldo posterior y el efecto contable antes de confirmar. Registrar genera una sola salida y reduce la deuda. Revertir conserva el original, genera el asiento inverso y restaura el saldo. Los permisos existentes de consulta, registro y reversiÃ³n siguen aplicando.

En el historial, Ver comprobante muestra empresa, beneficiario, factura, referencia o nÃºmero de cheque, cuenta, importe, asiento y estado vigente/revertido. Imprimir / Guardar PDF imprime Ãºnicamente el comprobante. Para cheques es un comprobante interno, no un formato preimpreso bancario. No realiza transferencias ni emite cheques a travÃ©s del banco. Estado cobrado/compensado y formatos bancarios especÃ­ficos requieren una etapa posterior.

ValidaciÃ³n: 234 comprobaciones de compras/pagos en base temporal, incluyendo los tres medios bancarios, aplicaciÃ³n exacta a deuda, reintentos sin duplicados y cheque sin nÃºmero rechazado. CompilaciÃ³n y revisiÃ³n estÃ¡tica de frontend correctas.

## Impresión y diseños editables

Se unificó el comprobante de pago con la clase de reportes imprimibles y se restauró explícitamente la visibilidad de sus contenedores, incluidos los diálogos. Las reglas que ocultan la pantalla solo se aplican cuando existe un reporte imprimible.

El reporteador pendiente debe permitir editar las plantillas de todos los reportes. Para cheques se requieren diseños por banco/formato, tamaño del papel, posición y dimensiones de cada campo en milímetros, márgenes, fuente, vista previa y prueba de alineación; conservar versiones y permisos de edición. El comprobante actual no es una plantilla de cheque preimpreso.
