# Importación de extractos bancarios

Primera versión: Excel XLSX y CSV, incorporada a Conciliaciones bancarias manuales GTQ.

## Uso

1. Crear o abrir un borrador editable, seleccionar banco y fechas del corte.
2. En Importar extracto de Excel o CSV, elegir el archivo. La plantilla CSV descargable contiene los encabezados fecha, referencia, concepto e importe; puede completarse con Excel y guardarse como CSV o XLSX.
3. Elegir la hoja, cuando corresponda, y asignar una columna distinta a cada campo. La primera fila debe contener encabezados.
4. Pulsar Revisar archivo. Revisar errores y posibles duplicados, y seleccionar las filas que se incorporarán.
5. Pulsar Agregar filas seleccionadas al borrador. Completar los saldos inicial y final por separado, relacionar movimientos y revisar y confirmar el guardado habitual.

La importación no guarda automáticamente en el servidor y no modifica asientos. No está disponible para cortes cerrados o descartados. Conservar cerrado el corte de prueba de Versión 8.

## Formatos y límites

- CSV UTF-8 con coma o punto y coma; admite campos entre comillas y saltos de línea dentro de campos.
- XLSX con selección de hoja; los archivos XLS antiguos y PDF no están incluidos.
- Fecha AAAA-MM-DD, DD/MM/AAAA o celda de fecha de Excel. Debe pertenecer al corte.
- Importe firmado: entradas positivas y salidas negativas. Máximo dos decimales, sin separadores de miles; se acepta punto o coma decimal. No se acepta cero.
- Concepto obligatorio de hasta 300 caracteres y referencia de hasta 100.
- Máximo 5 MB por archivo, 1000 movimientos por hoja y 100 columnas de Excel. El borrador no puede superar 1000 movimientos.
- Las hojas con fórmulas se rechazan: convertir a valores antes de importar.
- Los posibles duplicados se detectan por fecha, referencia, concepto e importe dentro del archivo y frente a los movimientos del borrador; aparecen sin seleccionar. Pueden existir movimientos legítimos iguales, por lo que la selección final corresponde al usuario.

Los archivos se leen localmente en el navegador. La revisión no consulta otros extractos ni garantiza detectar duplicados con referencias o conceptos diferentes. Los saldos inicial y final no se extraen del archivo.

## Verificación

Seis pruebas específicas verifican CSV con campos entre comillas, fechas, precisión monetaria, selección de columnas, duplicados, lectura de XLSX con fechas y varias hojas, fórmulas y archivos corruptos. La compilación y la revisión de código pasaron.

Queda pendiente la prueba visual del flujo completo de importación con el usuario. La prueba de arrastre del 03/10/2026 y la validación de renovación de sesión siguen registradas como pendientes en ValidacionConciliacionManual.md.
