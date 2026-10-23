# Registrar reportes desde KENSEI

Como SuperUsuario, entra en el módulo → Reportes → Administrar reportes.

1. Selecciona Nuevo reporte. Escribe identificador, nombre visible y módulo. El archivo se propone como Identificador.frx.
2. Escribe el SELECT y el nombre de su fuente (por ejemplo Datos). En Tablas y columnas disponibles encontrarás el esquema habilitado.
3. Si usas parámetros SQL como @Desde o @Hasta, agrégalos con nombre, etiqueta, tipo y obligatoriedad. EmpresaId es automático y no se declara como parámetro editable.
4. Completa los valores de prueba y pulsa Probar consulta. Se muestran hasta 50 filas, las columnas y los permisos mínimos necesarios.
5. Puedes cargar un FRX de hasta 6 MB, indicar un archivo existente en la carpeta del módulo o dejarlo sin cargar para que KENSEI cree un formato inicial con su diseño y las columnas del SELECT. Hasta seis columnas usa papel vertical; de siete a doce, horizontal. Para más columnas carga un diseño propio.
6. Selecciona permisos adicionales si se necesitan y guarda. El reporte aparecerá en su módulo para quienes tengan todos los permisos requeridos. No hay que modificar el menú ni reiniciar la aplicación.

Ejemplo de reporte nuevo de clientes:

```sql
SELECT Codigo, Nombre, Identificacion, Telefono
FROM dbo.Clientes
ORDER BY Nombre;
```

El filtro de empresa se aplica dentro de cada tabla, antes de JOIN, filtros y agregaciones, incluso si omites WHERE EmpresaId. No escribas un identificador fijo. No es posible cambiar la empresa mediante los parámetros de generación. Los detalles contables se filtran por su asiento propietario.

Ejemplo de consultas con fechas opcionales:

```sql
SELECT p.Nombre AS Paciente, q.Fecha AS FechaConsulta,
       q.Profesional, q.Motivo
FROM dbo.PacientesConsulta p
JOIN dbo.ConsultasAgenda q ON q.PacienteId = p.Id
WHERE (@Desde IS NULL OR q.Fecha >= @Desde)
  AND (@Hasta IS NULL OR q.Fecha <= @Hasta)
ORDER BY q.Fecha DESC, p.Nombre;
```

Declara Desde y Hasta como Fecha. Para un FRX propio con fuente Datos, sus campos serán [Datos.Paciente], [Datos.FechaConsulta], [Datos.Profesional] y [Datos.Motivo]. Los alias SQL deben ser únicos, empezar por una letra y usar letras ASCII, números o guion bajo, sin espacios.

## Personalización

Descargar formato actual entrega el FRX editable. En el equipo donde está instalado el sistema también puedes usar Herramientas-Kensei/Reportes/Editar-Reporte.cmd; los reportes nuevos aparecen por empresa y módulo. El asistente lee la consulta registrada y prepara la conexión del diseñador con autenticación Windows y sus parámetros. Ctrl+S actualiza el diseño si trabajas en el archivo de la carpeta del sistema. Si editas una copia descargada, cárgala de nuevo desde Administrar reportes.

La consulta utilizada por KENSEI es la registrada en la pantalla, no una conexión o un SELECT incrustado en el FRX. Para cambiar los datos del reporte, actualiza la consulta en Administrar reportes. La vista previa del diseñador utiliza el SQL con los permisos de tu sesión Windows; la generación de KENSEI aplica siempre sus filtros de empresa y permisos.

Los formatos personalizados admiten objetos de texto, imágenes incrustadas, formas, líneas, tablas y bandas. Para generar en el servidor usa referencias simples a campos y parámetros. No se ejecutan conexiones ni scripts del FRX. No se admiten expresiones C# avanzadas, archivos externos o subreportes en los formatos personalizados; los formatos originales integrados conservan su mecanismo actual.

## Permisos y límites

- Solo el SuperUsuario puede administrar formatos y consultas. Los usuarios normales no reciben SQL, rutas ni configuración del catálogo.
- Los permisos mínimos proceden de las tablas utilizadas y se comprueban al listar y al generar. Los permisos adicionales se suman; no sustituyen a los mínimos.
- Solo se admiten tablas de negocio habilitadas, SELECT, JOIN, subconsultas, UNION, agrupaciones y funciones comunes. No se admiten CTE, hints, fuentes externas, funciones definidas por el usuario ni instrucciones de escritura. Seguridad y correo no están expuestos. Una tabla o función nueva requiere revisión antes de habilitarla.
- Máximo 15 parámetros, 20 000 caracteres de SQL, 10 000 filas de resultado, 20 MB de datos y 20 segundos por consulta. Reduce el rango o selecciona menos columnas cuando sea necesario.
- Desactivar un reporte lo retira del catálogo sin borrar su diseño. Actualizar configuración permite recargar la versión del catálogo si otro administrador realizó cambios.
- Antes de reemplazar se guardan copias de Catalogo.json y del FRX en Reportes/Empresas/<empresa>/Respaldos/Catalogo/<fecha>. Se valida la entrada antes de guardar y se comprueba la versión para evitar sobrescribir cambios simultáneos.

Agenda continúa funcionando con el origen integrado ConsultasPacientes. Para una variante autónoma puedes crear un nuevo reporte SQL sin cambiar el existente. Esta función no modifica registros de negocio ni requiere migraciones de la base.
