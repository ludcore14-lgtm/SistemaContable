# Entrega Kensei — 20 de octubre de 2026

Se activó la versión `estable_20261020_chat_propietario`, con respaldo previo verificado. La interfaz pública se actualizó en kensei.gt.tc; promoción y demo permanecen en sus carpetas.

## Propietario y chat

El usuario propietario será `kensei`. Falta que el propietario elija la contraseña en el asistente local Configurar-propietario-Kensei. La cuenta todavía no existe hasta completar ese asistente. No se incluye una contraseña predeterminada.

El propietario puede entrar en las empresas, atender soporte y no consume cupo. Los administradores de clientes conservan su alcance empresarial. El chat interno es privado entre participantes de la misma empresa; soporte es independiente. Acceso desde el menú izquierdo «Mensajes y soporte» y junto a la campana; no hay burbuja flotante derecha.

El chat almacena mensajes en la base de ESTA instalación. Las instalaciones independientes no envían mensajes a un servidor central. Antes de vender soporte remoto para equipos separados se necesita definir ese acceso o un servicio central. No debe exponerse la base de datos para conseguirlo.

Horario acordado: lunes a viernes, 09:00–16:00 Guatemala. Fuera de horario, emergencias por caída total del sistema, según disponibilidad. Correcciones y ajustes pequeños incluidos; nuevos procesos, módulos e integraciones se cotizan.

## Instalador para VM o segundo equipo

El ZIP está en Descargas: KENSEI-Instalador-20261020-win-x64.zip (aproximadamente 185 MiB). Copiarlo completo a la memoria USB. Extraer en una ruta corta, por ejemplo C:\KenseiInstalador. Leer LEEME.txt y ejecutar Instalar.cmd con la cuenta habitual de Windows.

Requiere Windows x64 y Microsoft SQL Server Express LocalDB instalado previamente; LocalDB se obtiene desde Microsoft según el enlace incluido en LEEME.txt. .NET y Node van incluidos. El paquete crea una empresa y una base nuevas; no lleva datos actuales, secretos del propietario ni emisor privado de licencias. Cada empresa nueva necesita activar su licencia firmada antes de registrar operaciones.

Se comprobó en el equipo de origen: integridad, instalación, inicio, empresa aislada, login, alcance del administrador, consulta de licencia, chat de soporte y web. La base temporal se retiró al terminar. No se ha ejecutado aún en la VM ni en el equipo externo.

En el destino: instalar, iniciar sesión, comprobar licencia, generar un PDF, crear un respaldo y reiniciar Windows para comprobar el inicio automático. Registrar cualquier fallo antes de cargar datos reales.

## Copias y recuperación

Se creó la tarea «Kensei - Respaldo diario», todos los días a las 16:30, con la sesión de Windows iniciada. Si se pierde ese horario, intentará ejecutarse cuando vuelva a estar disponible. Se probó la creación de un ZIP verificado en C:\Proyectos\SistemaContable\Respaldos.

La tarea solo guarda copias locales. Falta elegir una carpeta externa autorizada y comprobar su copia y recuperación. No se han enviado respaldos a servicios de nube.

Ante un fallo: detener nuevas operaciones, conservar el respaldo y los registros; recuperar primero en una base NUEVA con las herramientas de recuperación; comprobar integridad, empresas, conteos y reportes; solo después planificar el cambio de conexión. No sobrescribir la base en uso ni borrar respaldos por antigüedad automáticamente.

## Versiones y próximos cambios

La versión anterior se conserva. La nueva migración añade propietario y tablas de chat. Volver a una versión anterior requiere comprobar compatibilidad del esquema; no basta con cambiar el acceso directo. Un retorno completo puede requerir recuperar el respaldo previo en otra base y revisar las operaciones posteriores.

Comprobaciones de esta fase: 38 de chat, 74 de seguridad, 36 de cuentas por empresa y 33 de licencias, todas satisfactorias. No se han repetido las pruebas funcionales de todos los módulos, ya realizadas según el usuario.

Precios propuestos de óptica: Q350 mensuales de lista; negociación hasta Q300; Q250 para clientes VIP/de confianza. El importe de instalación, alojamiento y alcance comercial final siguen por definir. Contrato pendiente por decisión del propietario.

Para las reuniones de óptica, registrar antes de modificar: problema actual, ejemplo ficticio, resultado esperado, empresas afectadas, reporte afectado y criterio de aceptación. Aún no se han recibido esos cambios.