# Conciliación bancaria manual — entrega preparada

Fecha: 2 de octubre de 2026.

Estado: implementada en una copia de trabajo y verificada con bases temporales. Pendiente de instalación, migración de la base de la empresa y validación visual en la aplicación. No se han modificado los datos bancarios reales.

## Alcance

- Registro de bancos en GTQ, vinculados a una cuenta contable activa de bancos que no tenga subcuentas. Cada banco requiere una cuenta exclusiva; no se redistribuyen movimientos históricos automáticamente.
- Captura manual de fecha, referencia, concepto e importe de cada movimiento del estado bancario. Entradas positivas y salidas negativas.
- Consulta de movimientos contables vigentes, incluyendo pendientes anteriores.
- Asociación de uno o varios movimientos bancarios con uno o varios movimientos contables, con igualdad de importes y dirección.
- Reconocimiento explícito de los movimientos anteriores que integran el saldo inicial del primer corte.
- Vista previa y confirmación de guardado, cierre, reapertura y descarte de borradores. Reaperturas y descartes requieren motivo; se conserva la auditoría.
- Continuidad de fechas y saldos entre cortes, control de duplicados, permisos separados y protección contra confirmaciones simultáneas.

No genera asientos de ajuste automáticamente. Los cargos, intereses u otras diferencias requieren su registro contable antes de conciliarlos. Un cambio posterior en el libro que afecta un corte cerrado invalida su comprobación y requiere revisión.

## Primera prueba al activar

1. Ingresar con un usuario autorizado y abrir Contabilidad → Conciliaciones bancarias.
2. Registrar el banco con una cuenta contable exclusiva en GTQ.
3. Crear un corte con fechas, saldo inicial y saldo final del estado bancario.
4. Cargar movimientos manualmente y consultar el libro. En el primer corte, reconocer los movimientos anteriores que componen el saldo inicial.
5. Seleccionar movimientos de ambos lados, asociarlos y registrar motivos para los pendientes del libro.
6. Revisar y confirmar el guardado. Comprobar los pendientes y las diferencias.
7. Cerrar solamente cuando el extracto cuadre, no existan movimientos bancarios pendientes y los pendientes contables tengan motivo.
8. Verificar el informe del cierre y probar la reapertura con motivo usando datos de prueba.

## Validación realizada

- 52 comprobaciones de conciliación en bases temporales: saldos, asociaciones, reservas, cortes sucesivos, permisos, concurrencia, recuperación y reversión de transacciones ante fallos.
- 52 comprobaciones de Anticipos correctas sobre la versión modificada.
- Compilación del servidor y de la pantalla correctas; revisión de código del frontend sin errores y 36 pruebas del frontend correctas.
- La pantalla nueva todavía requiere validación visual. Las comprobaciones no constituyen una conciliación de una cuenta bancaria real.

## Instalación pendiente

El paquete contiene los archivos modificados y nuevos, junto con un manifiesto de sus huellas para detectar cambios concurrentes en el proyecto. Se preparó la migración `20261002085517_AddConciliacionesBancarias`.

La activación debe respaldar primero los archivos y la base actual, instalar los cambios, aplicar la migración y habilitar los seis permisos nuevos al rol Administrador. Otros roles se configuran de manera explícita. No se crean bancos, movimientos ni asientos de prueba en la empresa como parte de la activación.

La persistencia utiliza cuatro tablas: bancos, conciliaciones, eventos de auditoría y reservas de líneas contables. Los movimientos del extracto y las asociaciones se guardan dentro de un documento JSON versionado; las reservas relacionales evitan reutilizar líneas. Este es el diseño implementado para la primera versión.

## Próximas etapas

- Importación de Excel y CSV con vista previa, selección de columnas y detección de duplicados.
- Lectura de PDF con revisión antes de aceptar los movimientos; los documentos escaneados requieren extracción adicional.
- Bancos en USD, conservando importes originales y su valoración contable.

Estas importaciones y los bancos en USD no están incluidos en esta entrega.
