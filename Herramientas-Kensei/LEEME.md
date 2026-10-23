# Herramientas de Kensei

Abre KENSEI.cmd o usa el acceso KENSEI - Herramientas del escritorio.

- Servicios: iniciar localmente, iniciar con Internet, comprobar estado, detener Internet o detener Kensei.
- Reportes: crear reportes, editar reportes y editar el recetario. Los diseños y respaldos de cada empresa siguen en la carpeta Reportes del sistema.
- Copias-y-versiones: recuperar una copia, guardar una versión y volver a una versión compatible. Lee y respeta las confirmaciones de cada herramienta.
- Licencias: emisor privado; los archivos nuevos se guardan en licencias-emitidas dentro de esta carpeta. No compartas las herramientas de emisión con clientes.
- Avanzado: configurar la conexión pública o habilitar acceso en red. No son necesarios para el uso diario.
- Internos: configuración y controlador del menú; no contienen contraseñas ni la clave privada de emisión.

La acción Detener Kensei cierra la conexión pública, la pantalla local y la API. Conserva SQL LocalDB y los datos. Los servicios se inician en segundo plano; el menú permite consultar su estado.

Las herramientas internas permanecen en sus rutas de instalación para conservar compatibilidad. No copies esta carpeta sola a otra computadora: la instalación completa y sus dependencias aún deben verificarse en el segundo equipo.