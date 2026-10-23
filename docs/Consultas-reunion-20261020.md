# Consultas: cambios de la reunión — 20 de octubre de 2026

Versión local activa: estable_20261020_consultas_reunion.

## Cambios entregados

Reprogramación: motivo obligatorio de hasta 1000 caracteres. Se conserva una entrada de historial por cambio con fecha, hora, fin, profesional anterior y nuevo, autor y momento del cambio. La cita mantiene el mismo paciente. Se conservan las comprobaciones de solapamiento y de versión para las nuevas pantallas. Se consulta desde «Ver reprogramaciones».

Agenda al programar: calendario semanal por profesional, con citas ocupadas y espacios seleccionables. Semana anterior/siguiente; rango visible de horas ajustable y duración de 15, 30, 45, 60, 90 o 120 minutos. El horario visible inicial 08:00–18:00 es un rango de visualización, no una definición de horario laboral. El servidor vuelve a comprobar el espacio al guardar. No se exponen notas clínicas ni nombres de pacientes en la consulta de disponibilidad.

Tratamiento: tras guardar una consulta médica con recetario, se pregunta si se agrega todo el tratamiento a Medicamentos actuales. «Sí» agrega exactamente el recetario indicado por el profesional con su fecha y autor, conservando medicamentos, alergias y antecedentes. Se crea una nueva revisión inmutable de la ficha. La consulta actúa como clave para no duplicar el agregado por reintentos o doble clic. Si otra persona modificó la ficha, se pide actualizar antes de continuar. Si se superan 5000 caracteres no se recorta ni sustituye información. «No» conserva la consulta y deja intactos los medicamentos actuales.

Impresión: opciones específicas de «Imprimir tratamiento térmico» y «Descargar tratamiento térmico» junto al recetario habitual. Plantilla inicial de 80 mm y largo ajustado al contenido. No incluye diagnóstico, motivo ni hallazgos; sí tratamiento e indicaciones. Se conserva la impresión habitual del recetario. El PDF respeta una plantilla particular por empresa si existe.

## Modificar el reporte térmico

Abrir Herramientas-Kensei → Reportes → Editar-Tratamiento-Termico.cmd. Elegir la empresa y editar como los demás reportes. Archivo por empresa: carpeta de esa empresa en Reportes/Empresas, subcarpeta Consultas, TratamientoTermico.frx. El original de respaldo se encuentra en Reportes/Originales/Consultas/TratamientoTermico.frx. El editor guarda copia del diseño antes de editar. Ancho, márgenes, fuente y disposición se ajustan en la plantilla; en el controlador de la impresora debe seleccionarse el papel correspondiente y escala real.

## Verificación y conservación

259 comprobaciones satisfactorias: 26 nuevas de API, seguridad, reprogramación, tratamiento y formato térmico; 228 de agenda/consultas existentes; 5 de cálculo de espacios. Se actualizaron los datos ficticios de las pruebas antiguas para reflejar las cuentas independientes por empresa y su contexto de autorización, sin relajar las comprobaciones de seguridad.

Revisión de pantalla con datos ficticios: selección de horario y registro del motivo, historial de cambio, pregunta al terminar consulta, incorporación a la ficha y acciones de impresión. PDF revisado visualmente: muestra corta de 80 × 109,1 mm y tratamiento largo de 80 × 671,2 mm, sin desperdiciar una página fija de 300 mm. La exportación de FastReport usa contenido gráfico; no se utilizó extracción de texto como prueba de integridad visual.

Respaldo previo creado y verificado: KENSEI_20261020_233805_7eac76aa.zip. Se verificó que la migración aditiva conserva los conteos de las tablas existentes. Sigue únicamente SistemaContableDb en la instancia principal; las bases de pruebas se retiraron. kensei permanece como único propietario/superusuario.

Las versiones y fuentes anteriores se conservan. La migración añade el historial de reprogramaciones y la vinculación entre tratamiento y revisión médica; un retorno completo debe revisar esquema y recuperar en una base nueva, evitando sobrescribir la base activa.

La prueba física en la impresora térmica queda pendiente. No se afirmó que el equipo imprima hasta comprobar papel, controlador y escala. El instalador para otro equipo aún requiere incorporar esta nueva versión antes de distribuirse como entrega actualizada.

Publicación web completada y verificada: kensei.gt.tc carga /assets/index-CfYM0F2O.js y obtiene las empresas del servidor. Se conservaron promoción, demo y configuración SPA. Paquete público Kensei-consultas-reunion.zip. No se incluyeron credenciales, bases, datos ficticios de las vistas de revisión ni configuraciones privadas. La comprobación interactiva de los cambios se realizó con datos ficticios; la impresión física sigue pendiente.
