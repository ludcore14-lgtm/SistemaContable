# Primera versión de KENSEI

La versión comercial se mantiene en 1.0.0 durante la preparación. Cada entrega de prueba es inmutable y se identifica como 1.0.0-rc.N, con fecha y huella de archivos. La versión 1.0.0 final se reserva para producción.

La candidata actual es 1.0.0-rc.2. Durante la prueba interna de RC1 se detectó y corrigió la lectura de caracteres españoles en el inicializador. RC1 no debe entregarse a clientes.

## Reportes
Educación imprime, descarga y envía los PDF a través del generador estándar, con los formatos editables SolvenciaEducacion, EstadoCuentaEducacion y ReciboEducacion. Los originales se distribuyen en Reportes/Originales/Educacion y la edición por institución se conserva en su propia carpeta. Se incluyen logo, encabezado, fecha, tabla de importes, pie y numeración comunes.

## Instalador
Constructor: tools/SistemaContable.Instalador/Crear-Paquete.ps1. Requiere compilar la interfaz con API relativa para instalación local, indicar su carpeta mediante -Web y seleccionar una carpeta de salida nueva. SQL Server Express se instala previamente; el paquete incluye los runtimes de aplicación y Node.

La cuenta inicial es kensei como propietario. No hay contraseña predeterminada. El administrador de cada cliente se crea sin acceso global. Las nuevas instituciones requieren su propia licencia.

Actualizar.ps1 valida el paquete, conserva el respaldo y los archivos anteriores, aplica migraciones y preserva configuración, empresa, usuarios, licencia y formatos propios. Se usa durante ventanas de mantenimiento. La recuperación de un cambio de esquema requiere revisar el respaldo; no se intercambian archivos antiguos a ciegas.

## Entrega pendiente
Completar la instalación en la máquina virtual y en el segundo equipo, y comprobar respaldo/recuperación de esa entrega antes de producción. La candidata no sustituye estas pruebas.

## Repositorio
La rama de preparación es preproduccion/1.0.0-rc.1. No se mezcla automáticamente con main. Se excluyen configuraciones privadas, bases, respaldos, paquetes generados, claves privadas y formatos propios de las instituciones.
