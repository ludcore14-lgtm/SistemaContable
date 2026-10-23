> Actualización: ya está disponible la administración autónoma desde cada módulo. Consulta CATALOGO-AUTONOMO.md. Las notas siguientes describen la integración inicial de Agenda.

# Catálogo de reportes por empresa

Cada empresa tiene `Catalogo.json` junto a `Empresa.json`. La API lo lee en cada petición; los cambios no requieren reiniciar ni editar el menú. En Consultas → Reportes pulsa Actualizar catálogo.

Primer reporte: Ferreteria Demo / Consultas / Agenda.frx. Campos: ConsultasPacientes.Paciente, FechaConsulta, Profesional, Motivo. Banda Detalle vinculada a ConsultasPacientes. La API proporciona los datos y los parámetros Empresa, NitEmpresa, TituloReporte, Fecha y Observaciones. El FRX no necesita conexión SQL ni datos incrustados.

Para otro diseño con los mismos datos, copia el FRX en Consultas, cambia su nombre y agrega una entrada al JSON con id único, nombre, modulo Consultas, archivo terminado en .frx, origen ConsultasPacientes y activo true. Guardar un FRX solo no lo registra. Ctrl+S actualiza el diseño que se usará en la próxima generación. Un origen no aprobado no se ejecuta.

Este primer catálogo admite el origen revisado ConsultasPacientes. Una consulta SQL nueva o un módulo nuevo requiere agregar y probar su origen de datos en el servidor, con su permiso mínimo y filtro de empresa. Todavía no hay editor de SQL ni administración del catálogo en la pantalla. No basta cambiar el nombre del origen en el JSON.

ConsultasPacientes equivale al SELECT de pacientes unido con ConsultasAgenda por PacienteId y EmpresaId. No necesita el LEFT JOIN Clientes, porque no usa columnas de esa tabla. Conserva pacientes antiguos sin ClienteId. Usa empresa de la sesión y filtro opcional de fechas inclusivas, con un límite explícito de 10000 filas. No incluye citas pendientes o canceladas del calendario.

Los permisos se comprueban tanto al listar como al generar: consultas.ver. No se muestran rutas, conexiones, contraseñas ni SQL al usuario. El catálogo no permite rutas fuera de la carpeta de la empresa. Consultas SQL y conexiones guardadas accidentalmente en el FRX no se ejecutan al generar desde KENSEI.

Se conserva respaldo del Agenda.frx original en Reportes/Respaldos/CatalogoAgenda_<fecha>. Ese respaldo conserva la conexión del diseñador; protegerlo como archivo de administración.
