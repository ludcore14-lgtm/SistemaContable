# Video del login y diagnóstico del acceso HTTPS

Se utiliza el MOV proporcionado por el usuario, convertido sin recomprimir sus fotogramas a MP4 H.264, sin pista de audio y con faststart. Se reproduce en bucle, silenciado y dentro de la página. Si falla la reproducción o se solicita reducir movimiento, se conserva el fondo estático. Se agregó control de pausa/continuación. El servidor de red admite solicitudes Range y Content-Type video/mp4 para Safari/iPhone.

Error de inicio de sesión: admin está activo, no bloqueado y sin intentos fallidos al revisar. El rechazo mostrado es texto Unauthorized, distinto del JSON que devuelve NEXORA cuando las credenciales fallan. El problema coincide con el fallo reportado en cloudflared 2026.10.0, cuya autorización por PIN puede expirar a los pocos segundos:
https://github.com/cloudflare/cloudflared/issues/1752

El cliente distingue ahora ese rechazo de una contraseña incorrecta, muestra explicación y permite volver a verificar el acceso HTTPS. No sigue redirecciones de la API ni reenvía formularios a otro origen. No se cambió la contraseña ni se retiró la protección por correo. Esto mejora el diagnóstico, pero no corrige el fallo externo de expiración.

Alternativa pendiente de autorización: iniciar un nuevo túnel temporal sin el PIN de Cloudflare, conservando HTTPS, usuario/contraseña, permisos y bloqueo por intentos de NEXORA. Cualquier persona que conozca ese nuevo enlace podría ver el login e intentar autenticarse. No activar esta alternativa sin permiso explícito; el enlace nuevo requerirá actualizar la instalación del teléfono.

Verificado: compilación, análisis estático, ocho pruebas del acceso HTTPS y caché, reproducción real de 1280x720, duración 7.5 segundos, bucle, silencio y pausa. HTTP Range devuelve 206 y los dos bytes solicitados. La recuperación del acceso del teléfono sigue pendiente de cambiar el método HTTPS autorizado.
