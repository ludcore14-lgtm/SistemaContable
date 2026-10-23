# Versiones de KENSEI y regreso al programa anterior

## Tres protecciones distintas

* Git/GitHub conserva el código fuente y su historial de cambios.
* Herramientas-Kensei/Copias-y-versiones/Guardar-Version.cmd conserva una aplicación ya compilada, su pantalla y configuración de archivos para esta computadora. Crea también una copia de datos/reportes.
* Administración → Respaldos y recuperación conserva la base y los formatos. Volver a un programa anterior no devuelve automáticamente los datos a una fecha pasada.

## Guardar una versión antes de actualizar

1. Valida los módulos y coordina una pausa de registros y edición de formatos.
2. Abre Herramientas-Kensei/Copias-y-versiones/Guardar-Version.cmd en C:\Proyectos\SistemaContable. Espera a que confirme el nombre de la versión.
3. Las versiones se guardan en Versiones/nombre con la API compilada, Web, servidor de red y Manifest.json. El manifiesto registra las sumas SHA-256 y la huella de tablas/migraciones de la base.
4. Conserva una copia externa protegida de Versiones/nombre y del ZIP indicado como RespaldoDatos en el manifiesto. Las versiones contienen configuración local; no subirlas a GitHub ni compartirlas públicamente.

La primera copia se llama estable_20261016. Los snapshots locales no incluyen el historial ni el código fuente: eso corresponde a Git. Tampoco incluyen secretos del almacén de usuario de .NET, las claves DPAPI de Windows ni node/.NET. Son para volver a ejecutar en esta instalación, no un instalador para otro equipo. La configuración FEL permanece en la carpeta original de la API.

## Regresar a una versión

1. Cierra las operaciones de los usuarios y abre Herramientas-Kensei/Copias-y-versiones/Volver-Version.cmd.
2. Escribe el nombre que aparece en la lista. Se verifica el contenido del paquete y se compara la base y su huella de tablas/migraciones.
3. Si la estructura es diferente, se bloquea la operación. No se eliminan migraciones ni se reemplaza la base; revisar compatibilidad o recuperar el respaldo de esa fecha en una base separada.
4. Si coincide, escribe VOLVER. Se guarda otra versión de rescate y un respaldo de datos, se detienen los servicios y se cambia la versión seleccionada.
5. El programa se inicia en segundo plano. Inicia sesión de nuevo y comprueba diagnóstico, registros recientes, totales y reportes. Si el arranque del API falla se restablece la selección anterior; revisa también el acceso de red.

La igualdad de la huella no demuestra compatibilidad de reglas de negocio: una actualización puede interpretar valores de otra forma sin cambiar tablas. Valida estos casos antes de permitir registros. Los datos, formatos personalizados y sus catálogos actuales permanecen en sus carpetas originales. Si una versión necesita formatos anteriores, recupera los del respaldo correspondiente en una carpeta aparte y revísalos antes de sustituirlos.

## Desarrollo y versiones nuevas

Iniciar-API e Iniciar-Nexora-Red leen Instalacion/Activa.json cuando hay una versión seleccionada. En ese modo ejecutan la copia guardada sin recompilarla. Cambiar el código fuente no modifica esa copia.

Para preparar una actualización desde el código durante mantenimiento, detén API/red, mueve Instalacion/Activa.json a un nombre de resguardo si existe, compila el backend y frontend, reinicia sin versión seleccionada, valida y ejecuta Guardar-Version. Conserva la versión estable anterior. Nunca edites directamente los archivos de Versiones: el verificador rechazará archivos cambiados o añadidos.

Esta entrega aporta copias de aplicación y selección de versiones en la instalación actual. Aún no es un instalador distribuible, una actualización automática ni un servicio de Windows con arranque al encender.
