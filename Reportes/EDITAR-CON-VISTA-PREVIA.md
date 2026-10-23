# Editar reportes con vista previa

Abre `Herramientas-Kensei/Reportes/Editar-Reporte.cmd` con doble clic. Selecciona empresa, módulo y formato. Se incluyen los formatos propios de la empresa (como Agenda.frx) y los originales que todavía no tenga copiados. Nunca se incluyen las carpetas de respaldos en el selector. Los cambios se guardan en la carpeta del módulo de esa empresa, con Ctrl+S.

Antes de preparar datos se crea un respaldo en `Reportes/Empresas/<empresa>/Respaldos/<módulo>`. Cierra una versión anterior del mismo archivo en el diseñador antes de abrirlo de nuevo; guardar una ventana antigua puede sobrescribir el archivo recién preparado.

## Conexión y vista previa

El acceso detecta la instancia SQL LocalDB de este equipo, la inicia si está detenida y conecta a SistemaContableDb con autenticación de Windows. No usa el usuario admin de KENSEI, no guarda contraseñas y no modifica registros de la base. El inicio de la API no es necesario. Requiere el SDK/runtime .NET instalado en el equipo y la herramienta compilada en tools/SistemaContable.PrepararEditor.

- **Agenda / ConsultasPacientes:** prepara la conexión SQL y su consulta con EmpresaId. Preview consulta la base directamente. La fuente conserva el nombre ConsultasPacientes para funcionar también al generar desde KENSEI. La ruta de la instancia se actualiza cada vez que se abre mediante el acceso.
- **Documentos existentes:** solicita un documento de la empresa, o fechas y artículo/cuenta si corresponde. Consulta los mismos cálculos de KENSEI y carga los parámetros, renglones e imágenes para Preview. Estos datos son una instantánea: para actualizarlos, guarda y cierra el diseñador y abre otra vez Editar-Reporte. No se ejecuta una consulta SQL cada vez que se pulsa Preview en estos formatos. Así se conservan los cálculos de documentos, costos, impuestos y saldos.
- **Formatos nuevos o personalizados:** prepara una conexión llamada ConexionKensei. Debes agregar tu SELECT mediante el asistente de datos y asignar esa fuente a la banda Data. El acceso no puede deducir qué datos necesita un reporte nuevo. El parámetro EmpresaId identifica la empresa elegida y debe usarse en la consulta. Tener conexión no registra automáticamente el reporte en KENSEI ni su consulta en el catálogo.

Los datos reales de vista previa quedan dentro del archivo editable y sus respaldos en los documentos que usan instantáneas. Mantén estos archivos en el equipo de administración. Los datos de producción se vuelven a consultar al generar documentos desde KENSEI, sin depender de la instantánea del diseñador.

## Accesos existentes

`Herramientas-Kensei/Reportes/Editar-Recetario.cmd` delega al mismo selector con Consultas y Recetario preseleccionados. Los accesos de Reportes/Accesos siguen funcionando. `Herramientas-Kensei/Reportes/Crear-Reporte.cmd` copia la plantilla base, elige empresa y módulo y usa el mismo preparador para dejar la conexión lista. No sobrescribe un formato existente.

Opciones administrativas de Editar-Reporte.ps1:

- `-Validar`: muestra selección y rutas, sin escribir archivos, conectar ni abrir el editor.
- `-SoloDiseno`: abre con respaldo, sin preparar datos ni conectar.
- `-PrepararSinAbrir`: prepara y respalda, sin abrir ventanas (para comprobaciones).

Si no hay registros para la empresa o el período, la herramienta informa el problema. No inventa un documento. Para diseñar sin datos puede utilizarse SoloDiseno. La selección muestra los últimos 50 documentos de la empresa.

La herramienta de preparación solo lee datos y nunca aplica migraciones. Debe compilarse tras cambios en los cálculos de reportes del servidor para que ambos usen la misma versión.
