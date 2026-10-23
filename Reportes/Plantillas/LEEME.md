# Crear un reporte conservando el diseño de KENSEI

1. Ejecuta **Herramientas-Kensei/Reportes/Crear-Reporte.cmd**, ubicado en la carpeta principal del sistema.
2. Elige la empresa y el módulo, escribe un nombre de archivo sin espacios y elige orientación vertical u horizontal.
3. Se crea una copia de la plantilla correspondiente y se abre FastReport. Personaliza título, parámetros, columnas y campos; guarda con Ctrl+S.

El nuevo FRX se guarda directamente en `Reportes/Empresas/Nombre de empresa/Módulo/Nombre.frx`. La herramienta no sobrescribe archivos existentes ni modifica las bases.

Las bases reutilizables están en `Reportes/Plantillas/BaseVertical.frx` y `BaseHorizontal.frx`. Incluyen encabezado, curvas, logo, colores metálicos, pie y estilo de tabla editables. No tienen datos de clientes ni conexiones. También puedes abrir una base manualmente, pero usa Guardar como para crear una copia en la empresa/módulo, conservando el original.

Crear el archivo y guardar su diseño no lo registra automáticamente en el menú ni conecta una consulta SQL. El catálogo dinámico para dar de alta reportes sigue pendiente; hasta implementarlo se necesita agregar su conexión a datos y permiso. Los 21 formatos actuales ya tienen esa conexión.

Estos archivos son copias independientes: conservan el estilo inicial, pero una modificación posterior de la base no actualiza automáticamente los reportes ya creados.

## Firma del recetario

La banda `FirmasBanda` del recetario tiene PrintOnBottom activado y CanBreak desactivado. Firma y sello se centran en la parte inferior de la última página, encima del pie. Al editar conserva los nombres Firma, Sello, FirmanteTexto y ColegiadoTexto.
