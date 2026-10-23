# Cierre del módulo de Anticipos a proveedores

**Proyecto:** SistemaContable  
**Fecha:** 2 de octubre de 2026  
**Empresa utilizada en la validación manual:** Ferreteria Demo  
**Proveedor:** MayasGT

## Estado del cierre

Se da por terminada la implementación y la validación de los flujos principales del módulo. Las pruebas manuales realizadas por el usuario confirman sus efectos en el historial, el estado de cuenta y los asientos contables. El cierre no significa que todas las suites de regresión del proyecto estén aprobadas ni que se hayan comprobado visualmente todas las combinaciones de permisos.

Esta documentación recoge los resultados de la sesión. No crea movimientos, cambia permisos, ejecuta migraciones ni modifica saldos. Los saldos indicados son los observados en las últimas capturas del usuario, no una nueva conciliación directa de la base de datos.

## Funcionalidad entregada

- Registro de anticipos sin exigir factura ni crear pagos ficticios.
- Saldo disponible por proveedor, empresa y moneda, separado de la deuda por compras.
- Aplicación parcial o total a facturas del mismo proveedor, empresa y moneda.
- Varios anticipos sobre una factura y distribución de un anticipo entre varias facturas mediante operaciones individuales.
- Reversión controlada de una aplicación o del anticipo completo. El anticipo solo se puede revertir si no tiene aplicaciones vigentes.
- Conservación de originales, asientos inversos y auditoría de usuario y fecha.
- Vista previa, confirmación con huella e idempotencia de solicitudes.
- Permisos separados para ver, crear, aplicar y revertir.
- GTQ y USD, con bases contables en GTQ y diferencias cambiarias en las aplicaciones USD.

## Activación realizada

Con autorización explícita del usuario se creó y verificó un respaldo de SistemaContableDb, se aplicó exclusivamente la migración aditiva `20261002062502_AddAnticiposProveedor` y se crearon las cuentas 1.1.6, 1.1.6.1 y 1.1.6.2 en Ferreteria Demo. Se concedieron los cuatro permisos de anticipos al rol Administrador.

La comparación de huellas durante la activación confirmó que los documentos y saldos anteriores permanecieron intactos. Posteriormente el usuario confirmó los movimientos de prueba descritos en este documento; por ello el historial actual ya contiene anticipos y reversiones.

## Pruebas manuales verificadas

| Escenario | Resultado observado | Evidencia contable |
| --- | --- | --- |
| Registro GTQ sin factura, comprobante 123456 | Anticipo Q100; posteriormente aplicado completo a TEST-12345; disponible Q0 | Registro #22 y aplicación #23: Debe Proveedores Q100 / Haber Anticipos GTQ Q100 |
| Aplicación parcial, PRUEBA-PARCIAL-001 | Registro Q200; aplicación Q50; disponible Q150; TEST-12345 pendiente Q100 | Aplicación #25 |
| Reversión de la aplicación parcial | Disponible restaurado a Q200; TEST-12345 pendiente Q150; original conservado | Reversión #26; cargo Q50 en estado de cuenta |
| Reversión del anticipo GTQ completo | Anticipo marcado revertido; sin disponibilidad; deuda de TEST-12345 permanece Q150 | #27: Debe Bancos GTQ Q200 / Haber Anticipos GTQ Q200 |
| Consulta automática Banguat | USD cargó tasa 7.64136 del 02/10/2026, mostrando fecha y fuente | Vista previa USD100: Q764.14 |
| Aplicación USD sin diferencia, PRUEBA-USD-001 | USD100 aplicados a S1-123 de USD1,000; deuda USD900; anticipo disponible USD0 | Factura #30; aplicación #31: Debe Proveedores USD Q764.14 / Haber Anticipos USD Q764.14 |
| Pérdida cambiaria, PRUEBA-USD-DIF-001 | USD100 a tasa de prueba 7.80; aplicación consume Q780 y cancela Q764.14; deuda USD800 | #33: Debe Proveedores Q764.14 y Pérdida 6.2 Q15.86 / Haber Anticipos Q780 |
| Reversión de aplicación con pérdida | Restaura USD100 disponibles y deuda USD900; invierte también la pérdida | #34: Debe Anticipos Q780 / Haber Proveedores Q764.14 y Pérdida Q15.86 |
| Ganancia cambiaria, PRUEBA-USD-GAN-001 | USD100 a tasa de prueba 7.50; aplicación consume Q750 y cancela Q764.14; deuda USD800 | #35 registro; #36 aplicación: Debe Proveedores Q764.14 / Haber Anticipos Q750 y Ganancia 4.3 Q14.14 |
| Reversión de aplicación con ganancia | Restaura USD100 disponibles y deuda USD900; invierte también la ganancia | #37: Debe Anticipos Q750 y Ganancia Q14.14 / Haber Proveedores Q764.14 |
| Varios anticipos sobre una factura | Comprobado sobre TEST-12345 y S1-123, con movimientos y reversiones separados | Estados de cuenta GTQ y USD |

Los asientos revisados mostraron totales iguales, estado vigente y auditoría de admin. El asiento inverso permanece vigente aunque la aplicación de origen quede revertida; el original no se elimina.

## Estado final observado

| Documento | Moneda | Estado / saldo |
| --- | --- | --- |
| TEST-12345 | GTQ | Pendiente Q150 |
| S1-123 | USD | Pendiente USD900 |
| Anticipo 123456 | GTQ | Aplicado; disponible Q0 |
| PRUEBA-PARCIAL-001 | GTQ | Anticipo completo revertido; sin disponibilidad |
| PRUEBA-USD-001 | USD | Aplicado; disponible USD0 |
| PRUEBA-USD-DIF-001 | USD | Aplicación revertida; anticipo disponible USD100 |
| PRUEBA-USD-GAN-001 | USD | Aplicación revertida; anticipo disponible USD100 |

**Total de anticipos USD disponibles: USD200.** El estado de cuenta conserva los abonos y sus reversiones, y muestra S1-123 con USD900 pendientes. Los USD200 disponibles no se descuentan automáticamente de la deuda: requieren una aplicación confirmada.

Los comprobantes PRUEBA-PARCIAL-001 y PRUEBA-USD-DIF-001 aparecen con un punto final en algunas capturas. Los nombres abreviados de este informe identifican esas mismas operaciones; no se renombraron documentos.

## Permisos

| Permiso | Acción |
| --- | --- |
| compras.anticipos.ver | Consultar opciones, historial y aplicaciones |
| compras.anticipos.crear | Revisar y registrar anticipos; consultar Banguat para el registro |
| compras.anticipos.aplicar | Revisar y confirmar aplicaciones |
| compras.anticipos.revertir | Revisar y confirmar reversiones |

Las capturas verifican que **amle** no muestra Compras ni Anticipos y que **esdg** accede a Anticipos y ve el formulario de registro. Esto comprueba visibilidad y acceso, sin demostrar por sí solo todas las autorizaciones de escritura de esos usuarios.

Queda pendiente la comprobación visual con un usuario de solo consulta y de los permisos independientes de aplicar y revertir. Las verificaciones de autorización del módulo ya están incluidas en las pruebas automatizadas. No se requiere repetir movimientos contables para completar la revisión visual.

## Validación automatizada y técnica

Resultados registrados durante la implementación y la integración Banguat:

- Backend compilado sin errores; última compilación sin advertencias.
- Frontend TypeScript/Vite compilado correctamente y ESLint sin errores.
- 36 pruebas del frontend aprobadas.
- 52 comprobaciones de Anticipos aprobadas en bases temporales independientes. Incluyen parcialidad, múltiples anticipos/facturas, aislamiento de empresa/proveedor/moneda, USD, centavos, reversiones, cortes históricos, huellas, idempotencia, concurrencia, rollback y permisos.
- 9 comprobaciones del servicio Banguat aprobadas, incluyendo fecha, precisión y rechazo de respuestas inválidas.
- Consulta real Banguat satisfactoria: 02/10/2026, GTQ7.64136 por USD. La carga automática también se confirmó en la captura del formulario de anticipos.

Dos suites generales tienen fallos previamente reproducidos en el código original: compras se detiene después de 151 comprobaciones por una nota de crédito que supera el saldo pendiente; seguridad se detiene después de 65 comprobaciones por la expectativa de respuesta de un token sin empresa. No se consideran suites completamente aprobadas y no se alteraron esas reglas para ocultar los fallos.

## Límites vigentes

- Los desembolsos parten de Caja/Banco GTQ. La valoración de tesorería USD no forma parte de esta versión.
- Banguat consulta la referencia del día; para otra fecha se requiere tasa documentada. Una respuesta de otra fecha no se aplica automáticamente. Una tasa manual ingresada se conserva.
- La consulta común se integró en anticipos, pagos, facturas con entrada de mercancía, asientos e inventario. La comprobación manual de carga automática se realizó en anticipos; no se recorrieron visualmente todos esos formularios durante el cierre.
- Facturas basadas en recepciones, notas de crédito, aplicaciones y reversiones mantienen sus bases originales; no se revaloran con la referencia diaria.
- Los asientos de anticipos muestran GTQ/tasa 1 en la cabecera porque contabilizan importes ya convertidos; la moneda e importe del anticipo se conservan en su documento.
- Cada solicitud aplica un anticipo a una factura. No hay confirmación colectiva de varias facturas en una sola transacción.
- Las reversiones son completas respecto de la operación elegida. Para corregir parte de una aplicación, se revierte y se registra la aplicación correcta.
- El selector muestra hasta 200 facturas pendientes de la empresa; el historial pagina 50 anticipos.
- Se impide mezclar aplicaciones de anticipos con traslados de saldos a favor en facturas USD cuando esos traslados no conservan base GTQ.
- El estado de cuenta cubre documentos de compras; asientos manuales anteriores requieren conciliación separada.
- El módulo registra contabilidad; no ejecuta transferencias bancarias ni solicita devoluciones.

## Trabajo restante y conservación

Los flujos principales quedan cerrados con la evidencia anterior. La distribución manual de un anticipo entre varias facturas y algunas combinaciones de permisos no se probaron en pantalla; la cobertura automatizada se registra por separado.

Se conservan todos los documentos de prueba y los saldos finales observados. No es necesario añadir, borrar o revertir más documentos para documentar el cierre. Cualquier limpieza posterior de los datos de prueba debe ser una tarea explícita y mantener su trazabilidad.

Referencia del proyecto: [diseño e implementación](AnticiposProveedor.md). Los informes de activación y de integración Banguat se entregaron en la carpeta outputs de la conversación. El diseño refleja su momento de elaboración; este cierre documenta el estado posterior a la activación y a las pruebas manuales.
