# Correo por usuario, calendario y presentación

El Superusuario configura cada cuenta en Administración → Correo por usuario seleccionando un usuario activo de la empresa. El usuario normal no puede consultar ni editar credenciales, probar conexiones o iniciar autorizaciones. Puede consultar sus propios envíos en Administración → Envíos por correo. No se devuelven contraseñas ni tokens en las respuestas. Las credenciales y adjuntos pendientes se cifran con ASP.NET Data Protection; en Windows las claves se guardan bajo `%LOCALAPPDATA%/SistemaContable/CorreoKeys`, protegidas con DPAPI del usuario del servidor. Debe respaldarse la base junto con estas claves y conservar la identidad Windows del servicio. Al trasladar el sistema a otra máquina o usuario, reconectar las cuentas; no basta restaurar la base para descifrar las claves DPAPI.

## Proveedores
- Gmail: SMTP con STARTTLS 587 y contraseña de aplicación cuando la cuenta de Google lo permite; no se implementó OAuth de Google.
- Outlook / Microsoft 365: servidor smtp-mail.outlook.com para direcciones personales Outlook/Hotmail/Live/MSN y smtp.office365.com para Microsoft 365. OAuth mediante device flow de una aplicación pública registrada en Microsoft Entra. Configurar Client ID, permiso delegado `https://outlook.office.com/SMTP.Send`, `offline_access`, permitir flujo de cliente público y SMTP autenticado para la cuenta. El consentimiento y políticas del administrador pueden impedirlo. No se usa contraseña básica para Outlook.
- SMTP: servidor, puerto, usuario y contraseña; STARTTLS obligatorio o TLS directo. No existe modo sin cifrado ni bypass de certificados.

Documentación: https://support.google.com/accounts/answer/185833 y https://learn.microsoft.com/en-us/exchange/client-developer/legacy-protocols/how-to-authenticate-an-imap-pop-smtp-application-by-using-oauth .

Guardar configuración no envía un mensaje. Probar conexión conecta y autentica sin enviar. El envío real se inicia únicamente al confirmar el formulario. Los documentos en ModalOperacion con `.reporte-imprimible` incluyen Enviar por correo. El navegador genera un PDF A4 de hasta 10 MB usando html2pdf; su diseño puede variar respecto del diálogo nativo de impresión. Los libros contables incorporan el mismo botón junto a Imprimir / Guardar PDF.

## Recordatorios
En el detalle del día del calendario, Programar recordatorio permite elegir destinatario, mensaje, fecha y hora de Guatemala. Es un recordatorio programado por evento o movimiento; no se crean correos masivos automáticamente para todas las deudas. Pagos y cobros utilizan los saldos actuales y los permisos vigentes antes de enviar. Los eventos cancelados/completados se omiten; si cambió la versión, el envío pasa a Revisar para programarlo con los nuevos datos.

El servicio consulta la cola cada 30 segundos mientras el API está encendido. Un servidor apagado no envía correos; al arrancar procesa pendientes vencidos. Los errores no se reintentan automáticamente. Si se interrumpe un estado Procesando, pasa a Revisar después de diez minutos; comprobar la entrega antes de reenviar, pues SMTP no garantiza exactamente una entrega ante cortes de conexión. Historial por usuario, estados Pendiente/Procesando/Enviado/Error/Revisar/Cancelado y cancelación de pendientes. No hay SMS, sincronización con calendarios externos ni notificaciones push.

## Presentación
Menú e ítems con lucide-react, animación al abrir/cerrar submenús y al entrar a módulos/ventanas. Respeta prefers-reduced-motion y no anima impresión. Imagen de empresa PNG/JPEG/WebP de hasta 2 MB en Administración → Empresas; modificación solo por Superusuario, lectura para miembros de la empresa. Se muestra junto al nombre de empresa. No altera automáticamente el diseño de todos los comprobantes existentes.

Dashboard: columna izquierda con ventas y cobros y derecha con compras y pagos; gráficas circulares separadas de Ventas y Compras con distribución mensual de los últimos doce meses; total, selección en leyenda y estado sin movimientos. Mantiene los permisos y definiciones de importes GTQ del resumen anterior.

## Verificación
Pruebas en SQL temporal: cifrado, cuentas separadas, TLS, destinatarios, adjunto inválido, programación, cancelación, permisos y simulación de transporte sin envío externo. El PDF se generó y se guardó en la cola temporal desde el navegador. Faltan conexión y entrega real con cuentas que proporcione el usuario. Migración AddCorreoImagenEmpresa crea solamente tres tablas, con respaldo COPY_ONLY/CHECKSUM verificado y comparación de contabilidad, inventario y activos.
