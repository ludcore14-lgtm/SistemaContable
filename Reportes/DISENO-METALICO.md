> **Actualización de integración (15/10/2026):** los 21 formatos ya están conectados a datos del servidor. Impresión, descarga y correo utilizan el FRX de la empresa, con respaldo original como alternativa. Los resúmenes se abren en Ventas → Reporte de ventas y Compras → Reporte de compras. El kárdex utiliza las fechas y el artículo consultados. El catálogo dinámico para dar de alta futuros reportes SQL continúa pendiente. Las descripciones de preparación que aparecen más abajo corresponden a la etapa anterior.

# Diseño metálico de los reportes

Se aplicó a los 21 formatos (originales y versiones de ambas empresas) el modelo curvo de referencia con la paleta de KENSEI: azul noche, azul, cian y plata. El relieve es un efecto visual 2D mediante formas, sombras y degradados nativos; no requiere imágenes externas del encabezado.

## Personalizar

Abre el acceso Editar correspondiente en Reportes/Accesos, selecciona la empresa y guarda con Ctrl+S. Cada texto, tabla, forma y degradado puede modificarse en FastReport. Conserva los nombres de los parámetros y los campos Lineas. Los objetos MetalCab..., MetalDatos... y MetalPie... son decorativos y pueden recolorearse o moverse. Logo sigue recibiendo la imagen de la empresa al integrar/generar el reporte. En el recetario conserva Logo, Firma, Sello, GraduacionBanda y ColegiadoTexto: el generador los utiliza.

Se conservan los diccionarios completos, parámetros, datos ficticios de vista previa y campos de cada formato. No se agregaron datos bancarios ni condiciones comerciales de la factura de referencia. Las notas de validez de los documentos permanecen.

## Alcance

El recetario ya conectado utiliza el nuevo diseño en la siguiente generación, sin reiniciar. Los otros 20 diseños continúan pendientes de conexión con los datos reales; cambiar estos FRX no reemplaza la impresión HTML actual de esos módulos.

El pie con empresa y número se repite en cada página; el encabezado principal aparece en la primera. Se verificó la carga, preparación y exportación de las 63 plantillas, se revisaron visualmente los 21 formatos y se probó el recetario con imágenes y contenido de tres páginas.

## Recuperar el diseño anterior

Se respaldaron y verificaron todos los archivos antes de reemplazarlos. Para restaurar un formato, cierra el diseñador y copia su FRX de la ruta equivalente en el respaldo a su carpeta activa, conservando primero una copia de cualquier cambio posterior.

Respaldo de esta aplicación: `C:\Proyectos\SistemaContable\Reportes\Respaldos\DisenoMetalico_20261015_122030`.
