# NEXORA como PWA

El sistema existente se puede instalar desde el navegador, sin otra base de datos ni otro servidor de aplicación. Los usuarios conservan sus roles y permisos. En teléfonos, la entrada predeterminada es **Consultas móviles**; en escritorio sigue siendo Inicio. También se encuentra en Principal.

## Consultas móviles

Ventas, compras, cuentas por cobrar, pagos, producción, eventos del calendario, citas, pacientes e historial/recetario. Cada tarjeta requiere el permiso de consulta del módulo. Esta pantalla utiliza solo GET y no modifica registros. El menú habitual sigue disponible, con las acciones autorizadas de cada usuario.

Los resultados se pueden filtrar. Compras y pagos consultan páginas de 50 registros del servidor; su búsqueda corresponde a la página cargada. Agenda permite elegir el mes. Los demás listados se consultan desde los servicios existentes y se muestran en páginas de 20 registros. No se ha duplicado la lógica de negocio.

## Instalar

Se requiere una publicación mediante HTTPS para instalar en teléfonos. HTTP en la red local permite probar la vista, pero no activa normalmente la instalación. localhost es una excepción para pruebas en el equipo de desarrollo.

- Android: Chrome → menú → Instalar aplicación / Añadir a pantalla de inicio.
- iPhone: Safari → Compartir → Añadir a pantalla de inicio.
- Abrir el icono NEXORA y entrar con la empresa y usuario habituales.

**Instalar NEXORA** en la aplicación abre el diálogo si el navegador lo ofrece; en otros casos muestra las instrucciones. Puede no aparecer si ya está instalada.

## Conexión, sesión y actualizaciones

Solo se guardan la pantalla neutra Sin conexión, el manifiesto y los iconos públicos. No se guardan respuestas de la API, fotos, documentos, tokens ni datos financieros o clínicos para uso sin conexión. No hay operaciones pendientes que se envíen automáticamente al reconectar. La sesión conserva su cierre habitual por inactividad; recargar puede requerir iniciar sesión nuevamente.

Una actualización espera la acción explícita del usuario. Guardar primero los cambios: actualizar recarga la aplicación. La instalación no incorpora notificaciones push con la aplicación cerrada; siguen disponibles los avisos y recordatorios que ya ofrece el sistema.

## Compilar y servir

Desde frontend/sistema-contable: `npm run build -- --mode red --outDir dist-red`.
El servidor tools/ServidorRed.mjs sirve esa carpeta y envía /api al backend local. Respuestas de API: Cache-Control no-store. Servir sw.js sin caché HTTP y manifest.webmanifest como application/manifest+json. Publicar frontend y API bajo el mismo origen HTTPS.

La publicación HTTPS todavía debe configurarse. No se ha abierto un túnel público ni comprado hosting. Una prueba gratuita mediante Cloudflare Tunnel requiere revisar quién tendrá acceso antes de exponer datos reales. La computadora y API tienen que estar encendidas si allí se mantiene el servicio.

## Validación

Compilación y revisión estática; pruebas automatizadas del service worker, exclusión de API/autorización/POST/documentos, limpieza limitada a su propio caché e iconos. Prueba de consulta de ventas, pacientes y recetario con datos aislados y ancho de 390 px. Android e iPhone físicos y la instalación mediante un origen HTTPS público quedan pendientes de prueba.
