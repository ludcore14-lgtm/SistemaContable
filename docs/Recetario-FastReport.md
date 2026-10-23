# Editar el recetario de KENSEI

1. Ejecuta `Herramientas-Kensei/Reportes/Editar-Recetario.cmd` en la carpeta del sistema. Si existen varias empresas, elige una.
2. Se abre FastReport Designer Community Edition, instalado en `tools/FastReportDesigner`.
3. Mueve los elementos y cambia fuentes, tamaños, colores y textos fijos. Las bandas de Indicaciones y Recetario crecen cuando el contenido es largo.
4. Guarda con Ctrl+S y cierra el diseñador. No necesitas reiniciar ni recompilar KENSEI.
5. En KENSEI abre un recetario y pulsa Imprimir o Descargar PDF. El envío por correo usa el mismo generador y formato. Imprimir solicita el diálogo de impresión del PDF generado, sin descargarlo automáticamente. Si el navegador no permite la impresión directa, usa Descargar PDF y ábrelo para imprimirlo.

La carpeta `Reportes/Empresas` contiene el formato de cada empresa. No se comparte automáticamente una edición con las otras empresas. `Reportes/Originales/Consultas/Recetario.frx` conserva el diseño inicial. El lanzador crea una copia en `Respaldos/Consultas` antes de abrir la plantilla. Para restaurar, cierra el diseñador y copia el respaldo deseado sobre el `Recetario.frx` de la misma empresa.

## Datos automáticos

En el árbol de Datos → Parámetros encontrarás Empresa, Paciente, Responsable, Fecha, Profesional, Indicaciones, Recetario, Graduacion, Firmante y Colegiado. Puedes mover sus cuadros o agregar otro cuadro con estos parámetros; conserva sus nombres. El sistema asigna los datos al generar el documento. Los datos clínicos de motivo, evaluación e IMC no se entregan a esta plantilla.

Los objetos de imagen llamados Logo, Firma y Sello reciben las imágenes desde KENSEI. Puedes cambiar su tamaño y posición, conservando esos nombres. Las firmas y sellos corresponden a los guardados en la consulta, aunque cambies después tu perfil. El colegiado y la graduación se ocultan cuando no corresponden.

No hace falta configurar una conexión SQL en el diseñador. Edita los archivos locales de confianza; no agregues conexiones externas ni scripts. La API comprueba los permisos y la empresa antes de obtener los datos. Los formatos se guardan en el servidor, no en los teléfonos de los usuarios.

## Alcance

El primer formato integrado es el recetario. Los demás reportes conservan su funcionamiento actual. Los PDF ya enviados no cambian al editar una plantilla; las próximas generaciones utilizan el formato actualizado.

El motor y el exportador PDF son FastReport Open Source. El diseñador de escritorio Community es gratuito bajo sus propios términos, distintos de la licencia MIT del motor. Descarga oficial: https://github.com/FastReports/FastReport/releases/tag/v2026.2.0

## Carpeta central por modulo

La carpeta principal es `C:\Proyectos\SistemaContable\Reportes`. Dentro de Originales y de cada empresa hay carpetas Consultas, Ventas, Compras, Inventarios, Contabilidad, Produccion, ActivosFijos y Agenda. El recetario activo esta en `Reportes/Empresas/Ferreteria Demo/Consultas/Recetario.frx`. Las carpetas se identifican por el nombre de la empresa. Empresa.json guarda su vínculo interno para conservar los formatos aunque se renombre la carpeta; no cambies ni elimines ese archivo. Los respaldos se organizan por modulo. La carpeta `Reportes/Respaldos/Migracion_fecha` conserva todos los archivos anteriores a esta reorganizacion, sin utilizarlos como formatos activos.

El recetario está integrado con KENSEI. Hay otros 17 formatos FastReport preparados para editar y revisar con datos ficticios, pendientes de conectar a los datos reales. Sus accesos están en Reportes/Accesos y su inventario en Reportes/FORMATOS.md. En esta instalacion, la configuracion de desarrollo resuelve ../../Reportes desde la carpeta de la API; en otra instalacion se configura Reportes:Directorio apuntando a su carpeta central. Al publicar, se incluyen los formatos originales y los personalizados se trasladan con su respaldo.
