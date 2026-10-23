# Respaldos y recuperación de KENSEI

## Crear y conservar

1. Entra como superusuario a Administración → Respaldos y recuperación.
2. Coordina una pausa en los registros y edición de formatos. Pulsa Crear respaldo ahora y espera la confirmación.
3. Descarga el ZIP y guarda una copia en otro disco o equipo protegido. La copia del mismo servidor no protege contra la pérdida de ese equipo.
4. Verificar integridad compara cada archivo con su SHA-256. La creación también ejecuta RESTORE VERIFYONLY con CHECKSUM sobre el respaldo SQL.

El paquete incluye todas las empresas de la base, imágenes y documentos almacenados en SQL, formatos .frx y metadatos .json de Reportes. Excluye respaldos históricos de formatos, código del programa, claves JWT, secretos de configuración y claves DPAPI de Windows. El ZIP no está cifrado: contiene información confidencial. No enviarlo por canales públicos. No hay programación automática ni borrado automático de copias en esta etapa.

Los paquetes se guardan en Respaldos en el equipo servidor (configurable con Respaldos:Directorio). SQL debe tener permiso de escritura y lectura en esa carpeta local. Una instancia remota requiere una carpeta accesible tanto para SQL como para KENSEI; este asistente está preparado para la instalación local actual.

## Comprobar una recuperación

1. En el servidor con .NET 10 y SQL LocalDB iniciado, ejecuta Herramientas-Kensei/Copias-y-versiones/Recuperar-Copia.cmd y pega la ruta completa del ZIP.
2. La herramienta verifica el manifiesto y todos sus archivos, recupera SQL con nombres de archivo nuevos y ejecuta DBCC CHECKDB. No usa REPLACE ni elimina la base original.
3. El resultado aparece en Recuperaciones/KENSEI_Recuperacion_fecha_identificador, con BaseDatos.bak, los archivos SQL, Reportes y Recuperacion.txt. No muevas los archivos SQL mientras la base esté adjunta.
4. Abre la base KENSEI_Recuperacion_… en tu administrador SQL y comprueba las empresas, registros recientes y totales esperados. No registres operaciones reales en esa copia durante la prueba.

Si falla, no se cambia la base activa. Puede quedar una base o carpeta parcial para revisar; no se anuncian como recuperación correcta. La integridad SHA comprueba corrupción accidental, no la procedencia de un paquete: usa solo copias propias de confianza.

## Volver a trabajar con una recuperación

Este paso requiere una ventana de mantenimiento y revisión del responsable. El navegador no reemplaza bases de datos.

1. Haz un respaldo adicional del estado actual y conserva la carpeta Reportes actual.
2. Detén el acceso de red y el API con los scripts Detener correspondientes.
3. Comprueba la base recuperada. En Iniciar-API.ps1, cambia **solo Database=SistemaContableDb** por el nombre exacto de la base recuperada. En la configuración del API cambia Reportes:Directorio por la ruta absoluta a la carpeta Reportes recuperada. No pegues credenciales ni cadenas de conexión en capturas de soporte.
4. Inicia el API y el acceso de red. Revisa Diagnóstico, acceso de usuarios, documentos, catálogos y generación de reportes. Las sesiones anteriores terminan con el reinicio. Si cambiaste de equipo, reconfigura los secretos de instalación y credenciales cifradas que dependan de Windows.
5. Si la validación no pasa, detén el sistema, restablece el nombre de base y ruta de reportes anteriores y reinicia. No borres ninguna de las bases hasta finalizar la validación y conservar copias externas.

La copia SQL y los formatos se capturan consecutivamente. Para consistencia entre ambos, realiza el respaldo durante una pausa de operaciones. Esta función no incluye archivos externos que no estén almacenados en SQL ni en la carpeta Reportes.
