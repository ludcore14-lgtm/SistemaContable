# Preparación FEL

La pantalla FEL → Conexión y pruebas guarda parámetros por empresa. Permisos por rol: fel.conexion.ver (consulta), fel.conexion.configurar (guardar), fel.conexion.simular (simular). La navegación requiere consulta; asignarla junto a configurar/simular cuando corresponda. No hay ningún conector externo registrado ni envío, consulta o anulación fiscal. Guardar Producción no activa certificación.

## Almacenamiento y despliegue
Configuración en backend/SistemaContable.Api/App_Data/fel/{empresaId}.json (configurable por Fel:DirectorioConfiguracion). Cada archivo guarda usuario y fecha de última modificación. Credenciales cifradas con ASP.NET Core Data Protection y propósito específico por empresa. No se devuelven al navegador. El servidor recibe la credencial solo al guardarla; usar HTTPS para todo despliegue remoto. La cuenta del servicio debe tener acceso exclusivo de escritura a esta carpeta. Respaldar los archivos Y el anillo de claves Data Protection de la cuenta que ejecuta la API; migrar solo los archivos sin las claves impide recuperar credenciales. En varias instancias compartir almacenamiento y anillo de claves antes del despliegue. Cambiar destino/proveedor/ambiente borra la credencial salvo que se proporcione una nueva. No guardar contraseñas de Agencia Virtual.

La API de configuración nunca llama a la URL guardada. No es una API genérica de reenvío HTTP. Los parámetros opcionales permiten preparar empresas aunque el proveedor aún no esté definido.

## API
GET/PUT /api/empresas/{id}/fel: configuración redactada.
GET /api/empresas/{id}/fel/documentos: facturas y notas pendientes de esa empresa.
POST /api/empresas/{id}/fel/simular/{Factura|NotaCredito}/{documentoId}: revisión local, sin cambios en base, UUID ni efectos fiscales. La clave de operación es estable por empresa/documento. El contenido devuelto es un borrador interno, NO el JSON aceptado por ningún certificador ni XML FEL validado.

## Conexión futura
Implementar ICertificadorFel para el proveedor elegido utilizando su documentación real. Mantener credenciales en C#, nunca en React. Antes de registrar el conector: validar sandbox aislado, contratos de firma/certificación, consulta por operación y anulación. Crear persistencia transaccional de operaciones e idempotencia con estados pendiente/en proceso/aceptado/rechazado/indeterminado. Un timeout obliga a consultar antes de repetir; no regenerar clave ni reenviar a ciegas. Conservar XML firmado y certificado, UUID, serie, número, fecha, respuesta redactada y auditoría. Validar UUID/identidad/montos de respuesta antes de actualizar el documento. Aislar pruebas y producción, exigir habilitación explícita por empresa. Revisar reglas SAT vigentes por régimen y tipo DTE: las notas internas no son automáticamente documentos fiscales permitidos. Anulación contable/stock y anulación fiscal requieren coordinación explícita; no marcar anulada fiscal sin aceptación remota. Agregar pruebas de autorización, concurrencia, rechazos, timeouts/reconciliación, certificados y documentos históricos antes de producción.

No se ha implementado un adaptador real ni se declara validación fiscal SAT. La preparación actual no requiere contratar servicios.
