# Revisión del módulo de consultas — 15/10/2026

Se comparó el código local de KENSEI con las funciones publicadas por OpenEMR, un sistema de expediente electrónico y gestión de consultas. Esta revisión funcional no certifica equivalencia ni cumplimiento normativo sanitario. Los otros módulos del ERP no fueron auditados en su totalidad.

Referencia: [OpenEMR Features](https://www.open-emr.org/wiki/index.php/OpenEMR_Features), [Portal de pacientes](https://www.open-emr.org/wiki/index.php/The_OpenEMR_6.0%2B_Patient_Portal), [flujo de consulta](https://www.open-emr.org/wiki/index.php/A_Generic_Medical_Encounter_Workflow_in_OpenEMR_6.1).

OpenEMR documenta agenda, expediente, problemas médicos, alergias, medicamentos, mediciones, prescripción y portal. Su portal incluye documentos y formularios, entre ellos consentimientos e historia médica. Estas funciones se usaron como referencia para identificar brechas en KENSEI.

| Función | Estado comprobado en KENSEI |
|---|---|
| Pacientes e identidad vinculada al cliente | Existente |
| Citas y control de disponibilidad por profesional | Existente; profesional de cita escrito como texto |
| Confirmaciones y avisos antes de la cita | Existente; depende de la configuración de correo y del servidor encendido |
| Historial de consultas por paciente | Existente |
| Motivo, evaluación e indicaciones | Existente |
| Peso, estatura e IMC | Existente; otros signos vitales todavía no tienen campos específicos |
| Recetario, firma y sello como imágenes | Existente; formato FastReport editable; no es firma con certificado |
| Antecedentes personales, quirúrgicos y familiares | Implementados en esta revisión |
| Estado de alergias y descripción referida | Implementado; sin evaluar, sin conocidas o registradas |
| Medicamentos actuales referidos | Implementados como texto; sin catálogo farmacológico ni validación de interacciones |
| Revisiones de la ficha y autor de cada cambio | Implementadas; no sobrescribe versiones anteriores |
| Diagnóstico / impresión clínica por consulta | Implementado como texto; no incluye catálogo CIE |
| Adjuntos clínicos, resultados y estudios | Pendiente |
| Consentimientos y documentos firmados | Pendiente |
| Órdenes de laboratorio / estudios e interpretación | Pendiente |
| Recetas con renglones estructurados por medicamento | Pendiente; la receta actual es texto del profesional |
| Vacunación y prevención | Pendiente |
| Portal de pacientes y teleconsulta | Pendiente |
| Enlace directo entre atención y cobro de servicio | Pendiente; el ERP tiene ventas/cobros, pero esta revisión no los enlaza automáticamente a la consulta |
| Auditoría de lectura de expedientes | Pendiente; el historial de cambios de la ficha no equivale a registrar cada lectura |

## Uso de lo implementado

En Consultas, selecciona un paciente con una cuenta con permiso Médicos y Ver consultas. Aparece Ficha médica del paciente. Para actualizarla se necesita además Editar consultas. El superusuario conserva acceso. La ficha se muestra también al registrar una consulta; allí aparece el nuevo diagnóstico / impresión clínica.

La ficha empieza en Sin evaluar y no infiere ausencia de alergias. Si se elige Registradas es obligatorio describirlas. En los otros estados, la descripción debe estar vacía; las descripciones previas se conservan en las revisiones. Se guarda la identidad del usuario autenticado, la fecha y una versión. Una edición obsoleta se rechaza para que no borre los cambios de otro usuario.

El diagnóstico se guarda por consulta y se muestra en su expediente al perfil médico. La ficha y el diagnóstico no se incorporan al PDF ni al correo del recetario. No se realizan diagnósticos, recomendaciones de dosis ni comprobaciones automáticas de interacciones.

## Validación

- 228 comprobaciones de agenda y consultas aprobadas, incluidas 21 nuevas sobre ficha y diagnóstico, en una base SQL aislada con correo simulado.
- Compilación de la interfaz para red local aprobada.
- Migración aditiva: tabla de revisiones y campo diagnóstico vacío en las consultas anteriores. Se creó y verificó un respaldo SQL antes de aplicarla; se conservaron los conteos de pacientes y consultas.
- La revisión visual y de flujo con el usuario queda por realizar en la instalación. Se reinició la API para activar la mejora, lo que exige volver a iniciar sesión.

Los siguientes pasos sugeridos son signos vitales adicionales, adjuntos/consentimientos y recetas estructuradas. Las decisiones sobre catálogos clínicos, alcance por especialidad y flujo de facturación necesitan definirse antes de implementarlos.
