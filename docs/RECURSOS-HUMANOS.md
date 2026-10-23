# Recursos Humanos de KENSEI — Guatemala

## Secciones disponibles

| Sección | Operación |
| --- | --- |
| Departamentos y puestos | Alta, edición, desactivación y relación por empresa. |
| Empleados | Alta, contacto, identificación, ingreso, vinculación con empleados de activos y baja administrativa. |
| Contratos y salarios | Contratos sin cruce de fechas, jornada, sueldo ordinario, bonificación, IGSS y datos de pago; los cambios salariales conservan contratos anteriores. |
| Vacaciones y permisos | Solicitud, aprobación, rechazo, cancelación y reversión de saldo. Devengo anual verificado y ajustes autorizados con motivo. |
| Asistencia | Entrada, salida, descanso y correcciones manuales en hora de Guatemala. |
| Expedientes laborales | PDF/PNG/JPEG hasta 4 MB, tipo y vencimiento; contenido protegido por permiso y empresa. |
| Vacantes y candidatos | Vacantes por puesto y seguimiento manual de postulaciones y entrevistas. |
| Capacitaciones y evaluaciones | Actividades, resultados y puntuación opcional registrada por el responsable. |
| Nómina y prestaciones | Sueldos mensuales/quincenales, aguinaldo, Bono 14 y registro de liquidaciones revisadas. Borrador → Aprobada → Pagada, con referencia y auditoría. |
| Historial | Cambios, responsable, fecha, registro y motivo. |
| Reportes | Personal, permisos/vacaciones, asistencia y detalle de nómina. FRX en Reportes/Empresas/nombre/Recursos Humanos. |

## Roles y acceso

Se crean por empresa **Recursos Humanos** y **RH · Aprobaciones**. No se asignan automáticamente a usuarios existentes.

* Recursos Humanos permite gestión de personal, contratos, documentos y preparación de nómina, incluyendo sus datos salariales. No aprueba nómina.
* RH · Aprobaciones permite consultar/resolver solicitudes y consultar/aprobar nómina y registrar referencia de pago. No edita expedientes ni prepara detalles.
* En Administración → Usuarios, asigna el rol para la empresa correspondiente. Para accesos más limitados, crea un rol personalizado con los permisos `rh.*` necesarios. Los permisos de personal, documentos, contratos y nómina están separados.

El superusuario ve el módulo y puede ejecutar ambos flujos. Todos los registros se filtran por empresa y las relaciones se comprueban en el servidor. La autorización se revisa contra roles y permisos actuales.

## Primer uso

1. Crea departamentos y puestos.
2. Registra un empleado o vincula uno existente en Activos Fijos. El responsable existente conserva su identificador; desde entonces se edita en RH.
3. Registra el contrato. Para un cambio salarial, cierra el anterior el último día que corresponda y crea el nuevo sin superposición.
4. Registra el saldo inicial de vacaciones o devenga años de servicio completos, verificando que no estén ya incluidos en el saldo inicial.
5. Prueba permisos, documentos y asistencia.
6. Prepara una nómina de prueba, revisa cada empleado y sus bases/proyección, aprueba y registra pago únicamente cuando corresponda.

Una baja exige devolver equipos asignados y cerrar contratos. Se conserva el historial. No se crea ni elimina automáticamente una cuenta de acceso de KENSEI al registrar o dar de baja un empleado.

## Cálculos y revisión de nómina

El módulo calcula en GTQ con redondeo de dos decimales. Para sueldos mensuales usa sueldo/30 por días pagados; para una quincena completa usa 15 días. Las quincenas del 16 al fin de mes no usan 16 días aunque el mes tenga 31.

El sueldo, bonificación y contrato provienen del historial. El preparador registra los ingresos variables afectos, descuentos autorizados y bases patronales verificadas. La asistencia no se convierte por sí sola en horas extra ni descuentos; estos requieren revisión.

Se calculan IGSS laboral 4.83% y patronal 10.67% cuando el contrato indica afiliación. El preparador debe comprobar la cuota mínima y base patronal aplicables. IRTRA e INTECAP se seleccionan según afectación del patrono, al 1% cada uno, sin descontarlos al empleado. El incentivo se presenta por separado. El responsable debe comprobar la naturaleza y tratamiento fiscal de conceptos adicionales.

El ISR automático está identificado como **GT-2026**. Usa la proyección anual gravada, el IGSS deducible anual, otras deducciones documentadas, retenciones previas y períodos restantes. Para 2026 se descuentan Q48,000 personales más Q3,024 extraordinarios. La escala es 5% hasta Q300,000 imponibles anuales y Q15,000 más 7% del excedente. Revisa los ingresos de otros patronos, variaciones y retenciones ya realizadas; la sugerencia de sueldo × 12 no sustituye esa revisión. No se aplica automáticamente crédito de IVA anticipado. Otros años se bloquean hasta incorporar la norma que corresponda; la reforma estructural del Decreto 13-2026 entra en 2027.

Aguinaldo usa período iniciado el 1 de diciembre; Bono 14 el 1 de julio. El preparador ingresa el promedio ordinario verificado y los días de servicio que correspondan. La prestación se calcula sobre días/365, limitada a un salario por el año completo. Los excedentes gravados y ajustes se revisan por separado. Los promedios variables no se infieren de un contrato aislado.

**Liquidación** registra los montos y desglose previamente calculados y revisados por el responsable. No decide causal de terminación ni calcula automáticamente indemnizaciones o litigios. Las devoluciones anuales de ISR y escenarios especiales requieren ajustes documentados. Antes de usar una nómina real, concilia una muestra con los cálculos del responsable contable/laboral.

Los detalles deben marcarse revisados antes de aprobar. Una nómina aprobada no se edita; se puede anular si aún no está pagada. Una pagada queda conservada. El registro de pago no envía dinero ni genera automáticamente un asiento contable; las integraciones bancarias, contables y de presentación a SAT/IGSS quedan para la fase de integraciones. No se han implementado biométricos, portal de autoservicio ni préstamos amortizables.

## Vacaciones

El devengo por aniversario verifica año completo, declaración de al menos 150 días computables y mínimo de 15 días hábiles otorgados; registra una sola vez cada año de servicio. Los días computables incluyen ausencias que la ley considere trabajadas y requieren verificación del responsable. Los ajustes iniciales/correcciones conservan motivo. Las solicitudes usan días hábiles declarados: revisa jornada, feriados y descansos del empleado. La aprobación consume saldo y la cancelación de una aprobada lo devuelve sin duplicarlo.

## Fuentes oficiales consultadas el 16/10/2026

* [Código de Trabajo, artículos 130–132](https://www.mintrabajo.gob.gt/doc/normativasDeTrabajo/Codigo-de-Trabajo-Digital.pdf).
* [MINTRAB: aguinaldo](https://mintrabajo.gob.gt/aguinaldo/).
* [MINTRAB: Bono 14](https://mintrabajo.gob.gt/bono-14/).
* [MINTRAB: mínimos 2026 por actividad y circunscripción](https://mintrabajo.gob.gt/salario-minimo/).
* [IGSS: cuotas laborales y patronales](https://www.igssgt.org/wp-content/uploads/2026/05/IGSS-en-cifras-2023.pdf).
* [IGSS: cuota mínima de contribuciones](https://www.igssgt.org/noticias/2022/10/03/el-igss-fija-cuota-minima-de-contribuciones-a-la-seguridad-social/).
* [Congreso: deducción extraordinaria y vigencia del Decreto 13-2026](https://www.congreso.gob.gt/noticias_congreso/16092/2026/4).
* [IRTRA: artículo 12 de su ley](https://irtra.org.gt/wp-content/uploads/2019/04/ley-de-creacion-del-instituto-de-decreto-del-congreso-1528-1554192065-490230464.pdf).
* [INTECAP: reglamento de tasa patronal](https://www.intecap.edu.gt/legislacion/files/Reglam.recaudaci%C3%B3n%20tasa%20patronal%20%28Tasas%20y%20licencias%20varias%29.pdf).

## Instalación y recuperación

La migración AddRecursosHumanos agrega 14 tablas, índices y relaciones de RH; no reemplaza tablas existentes. La copia anterior a RH conserva los datos y formatos previos. Como cambia la huella de la base, Volver-Version bloqueará el regreso automático a una versión previa sin RH: se debe revisar compatibilidad o recuperar aquella base en una copia separada, conservando los datos nuevos. No fuerces el regreso ni borres tablas de RH para pasar el control.

Los respaldos SQL actuales incluyen las tablas y documentos RH. Sus paquetes son confidenciales. Los reportes RH se inicializan una vez por empresa y después siguen el catálogo editable normal; eliminarlos no los vuelve a crear en cada reinicio.

### Febrero y años bisiestos
Los períodos cuentan los días calendario reales, incluido el 29 de febrero. Se aplica la regla gregoriana (2000 bisiesto; 2100 no). Los ingresos y bajas parciales se limitan a sus fechas efectivas y al contrato. Un mes salarial completo conserva base 30 y la segunda quincena completa base 15. Las prestaciones admiten 366 días de servicio, conservan divisor 365 y el tope de un salario anual. El calendario no modifica la tabla ISR validada para 2026.

### Boleta individual y correo
En Nómina/prestaciones, abre una nómina Pagada. Cada empleado tiene Imprimir, Descargar PDF, Enviar boleta por correo y Actualizar estado del envío. La boleta incluye sueldo/prestación, bonificación, extras, IGSS laboral, ISR, otros descuentos, totales, neto, período, referencia y espacio de firma. Los aportes patronales no se descuentan al trabajador.
El formato editable es Reportes/Empresas/<nombre de empresa>/Recursos Humanos/BoletaPago.frx; parte de Originales/Recursos Humanos/BoletaPago.frx. Se conserva cualquier personalización existente. La boleta es un documento individual dentro de la nómina, separado del resumen del catálogo.
Registra el correo en el expediente del empleado y configura la cuenta de correo del operador en Administración. Consultar/imprimir requiere rh.nomina.ver; enviar requiere además rh.nomina.editar. El destinatario es el correo registrado, confirmado antes de enviar. Se adjunta únicamente su boleta, generada en el servidor; no se envía la nómina completa. La cola comprueba permisos y destinatario nuevamente antes de enviar.
El historial distingue Pendiente, Procesando, Enviado, Error y Revisar. Enviado indica aceptación por SMTP, no lectura, entrega garantizada ni firma. Un error permite volver a intentar; Pendiente/Procesando/Enviado/Revisar bloquean duplicados. Ante Revisar, confirma la entrega con el destinatario antes de cualquier reenvío. Los adjuntos pendientes se guardan protegidos y se retiran de la cola al enviarse. No hay envío automático al marcar Pagada.

### Envío masivo por nómina
En una nómina Pagada, usa Enviar todas las boletas y confirma. Cada empleado recibe un mensaje separado con solo su PDF. No se comparten destinatarios ni boletas de otros empleados. Se aplican los mismos permisos y cuenta del operador que en el envío individual. El resultado muestra programadas, omitidas y motivo por empleado. Las boletas enviadas, pendientes, procesando o por revisar se omiten; las que fallaron o no tenían correo válido pueden intentarse otra vez. La operación no envía boletas de otros períodos ni a personal sin detalle en esa nómina. La cola entrega los mensajes en segundo plano; programado no significa entregado.

### Portal, jefe de área y calendario automático
1. Administración → Usuarios: asigna al colaborador RH · Colaborador y al jefe RH · Jefe de área, en su empresa. RH conserva los permisos de solicitudes y de autorización de segunda etapa. Los roles nuevos no se asignan automáticamente a personas.
2. RH → Departamentos y puestos → Jefes, calendario y portal: asigna el usuario jefe de cada departamento. El empleado toma el jefe del departamento de su puesto. No asignes al propio empleado como su jefe; configura su superior.
3. En esa misma sección selecciona cada empleado, vincula su usuario (uno por empleado y empresa) y selecciona lunes a viernes, lunes a sábado o lunes a domingo; también puedes marcar días individualmente. Configura horas ordinarias, hora habitual, descanso y fecha de activación de la jornada automática. La empresa puede operar todos los días; configura los descansos reales de cada empleado.
4. Para vacaciones automáticas configura la fecha desde la que inician los años de servicio a devengar y los días anuales (mínimo 15). Con saldos históricos ya cargados, inicia desde el siguiente aniversario no incluido. Los devengos manuales de un año de servicio evitan que ese mismo año se devengue otra vez. Los ajustes de saldo inicial no identifican años: debes delimitar la fecha de inicio para no duplicarlos.
5. Asuetos: se incluyen los generales del Código, Semana Santa, medios días de diciembre y traslado del 30 de junio. Registra asuetos locales, condiciones particulares o excepciones por fecha. Revisa el calendario aplicable a tu empresa y sus cambios; 0 anula el asueto de esa fecha, 0.5 medio día y 1 día completo.
El devengo se actualiza automáticamente al consultar el portal o solicitudes, o al solicitar/resolver; corresponde a años completos cumplidos con al menos 150 días computables según el calendario asumido y permisos sin goce aprobados. No inventa marcaciones biométricas: RH debe mantener las incidencias y configuración reales para que el cómputo sea correcto. Los devengos ya registrados se conservan; cambiar el calendario no reescribe el historial.
El empleado usa Mi portal y autorizaciones para solicitar vacaciones, permisos o incapacidad. Los días se calculan en el servidor excluyendo descansos y asuetos. Las etapas son Pendiente jefe → Pendiente RH → Aprobada/Rechazada. El jefe registrado autoriza primero y RH autoriza después. La segunda aprobación debe realizarla una persona diferente del solicitante y del jefe. Quien registró una carga por cuenta de otros tampoco puede efectuar su aprobación final de RH; otra persona con el permiso debe revisarla. El saldo de vacaciones se consume solo al aprobar RH y se devuelve al cancelar una solicitud ya aprobada. El empleado puede cancelar mientras está en trámite y consultar todas las respuestas.
Las solicitudes antiguas Pendiente pasan primero por el jefe configurado al resolverse con el flujo nuevo; los días históricos guardados se conservan. Las ya aprobadas no se someten de nuevo a autorización.
Jornada automática: Asistencia muestra horas calculadas según calendario desde su fecha de activación, con contrato vigente y hasta hoy. Las solicitudes aprobadas excluyen presencia y los registros manuales existentes prevalecen. Estos resultados son una vista calculada, no fichajes de entrada/salida ni una prueba de asistencia física. El informe SQL histórico RhAsistencia sigue consultando marcaciones manuales almacenadas; la vista automática está en la pantalla de asistencia.
Horas extras: el empleado las carga en su portal; RH puede capturarlas por formulario o Excel desde Asistencia. Usa la plantilla .xlsx con Codigo, Fecha (aaaa-mm-dd), Horas y Motivo, hasta 500 filas sin fórmulas. La carga es completa o se rechaza indicando fila; los duplicados de empleado/fecha se rechazan. No se aceptan fechas futuras ni más de 12 horas entre ordinarias y extras. Las horas pasan por jefe y RH y se muestran como aprobadas en la vista de jornada. Sus importes se revisan en el detalle de nómina: no se suman ni pagan automáticamente ni generan transferencias.
Referencias: https://www.mintrabajo.gob.gt/doc/normativasDeTrabajo/Codigo-de-Trabajo-Digital.pdf (arts. 126–132), https://dca.gob.gt/noticias-guatemala-diario-centro-america/descanso-largo-en-junio-impulsara-el-turismo-interno-conozca-a-quienes-beneficia-la-medida/ (traslado junio 2026).

### Ubicación de calendarios y jerarquía por empleado
La configuración de horarios y asuetos se encuentra ahora en RH → Asistencia. Ya no contiene un selector de usuarios del sistema. El calendario pertenece al empleado independientemente de si tiene una cuenta.
En Departamentos y puestos, define la jerarquía: 1 Dirección general, 2 Gerencia, 3 Jefatura, 4 Supervisión/coordinación y 5 Operativo/colaborador. Se puede señalar el puesto superior. No se permiten ciclos ni superiores de igual o menor nivel. Los puestos existentes comienzan como Operativo; configura los niveles antes de asignar jefes.
En Empleados → Jefe inmediato y acceso opcional, selecciona al jefe entre los empleados activos que tienen el nivel y puesto superior adecuados. La relación es entre personas de RH, no entre usuarios genéricos. Al cambiar el jefe se actualizan las solicitudes que aún esperan primera autorización y se conserva lo ya autorizado. La jerarquía no concede por sí sola permisos ni acceso a nómina.
Un empleado puede permanecer sin cuenta: RH registra y gestiona sus operaciones. Si requiere presentar solicitudes o autorizar las de su equipo, el superusuario puede habilitar desde su ficha un acceso propio limitado al portal de colaborador o jefe, con una contraseña inicial que cumpla la política. No se crean cuentas automáticamente para todos ni se conceden permisos ERP generales. Las cuentas existentes mantienen sus permisos y no se cambia su contraseña. Los vínculos previos por departamento se conservan para compatibilidad mientras se asigna el jefe inmediato por empleado.
Asuetos: selecciona el año en Asistencia. El calendario nacional se genera automáticamente todos los años con las reglas integradas, incluyendo Semana Santa, traslado de junio y medios días de diciembre. No requiere conexión para calcular los días. Se consulta además Nager.Date para Guatemala, con caché de 24 horas (una hora si falla), como referencia externa. Esta fuente no es una autoridad laboral: sus fechas no reemplazan silenciosamente las reglas locales ni los saldos, pues puede diferir en traslados, alcance y medios días. Las diferencias se muestran para revisión y pueden registrarse mediante una excepción local. El día de la localidad y disposiciones especiales aplicables a la empresa requieren configuración de RH. Cambios legales futuros pueden requerir revisar las reglas integradas.

### Nombres de usuario del portal
Los nuevos accesos de empleado usan primerNombre.primerApellido en minúsculas, sin tildes (José Muñoz → jose.munoz). RH confirma explícitamente esos dos datos al habilitar el acceso; no se intenta adivinar el apellido a partir del nombre completo. Si coincide con una cuenta de cualquier empresa, se agrega un número desde 2: jose.munoz2, jose.munoz3. La reserva se serializa con la creación general de usuarios.
El superusuario puede cambiar una cuenta antigua del portal en Empleados → Jefe inmediato y acceso opcional → Cambiar usuario a nombre y apellido. Se conservan el identificador interno, contraseña, permisos, vínculos y solicitudes. Después se ingresa con el nombre nuevo. No se cambian automáticamente cuentas ya entregadas a empleados. Cuentas con permisos de otros módulos o superusuario no se renombran por esta función.
