# Frontend SistemaContable

React + TypeScript + Vite. Conserva la administración de empresas e incorpora el plan de cuentas por empresa.

## Consulta de asientos

La pestaña Asientos permite seleccionar empresa, buscar por número/concepto/referencia y filtrar por estado o fechas inclusivas. Ver detalle consulta el endpoint individual y muestra líneas, cuentas, totales, creador, fechas de auditoría y motivo/usuario de anulación. El botón Nuevo asiento permite registrar movimientos; la edición y la anulación desde la interfaz quedan para otro bloque.

Usa GET /api/empresas/{empresaId}/asientos-contables y GET /api/empresas/{empresaId}/asientos-contables/{id}, además de los catálogos existentes. Los importes Debe/Haber se preservan como texto al leer JSON y se suman con centavos enteros (BigInt), incluso en el máximo decimal(18,2). Los totales de anulados son históricos; no se presentan como saldos vigentes. No se asume una moneda.

La lista se carga completa y los filtros se aplican localmente, de acuerdo con el contrato actual del backend. Las cuatro pruebas de importes están incluidas en npm test, junto con las seis pruebas existentes del árbol.

## Ejecutar

Desde frontend/sistema-contable, instala las dependencias con npm ci si hace falta y ejecuta npm run dev. Copia .env.example a .env.local para cambiar VITE_API_URL (por defecto http://localhost:5036). El origen del frontend debe estar permitido en Cors:AllowedOrigins del backend.

## Archivos y bloques

1. src/api/client.ts centraliza fetch, errores HTTP, cancelación y respuestas 204. empresas.ts y cuentas.ts contienen las rutas y operaciones.
2. src/features/empresas/EmpresasPage.tsx conserva el registro, edición y desactivación de empresas.
3. src/features/cuentas/types.ts define el contrato: id, empresaId, cuentaPadreId, codigo, nombre, tipo y activa. El tipo se envía como texto según JsonStringEnumConverter del backend.
4. src/features/cuentas/tree.ts ordena y construye las filas jerárquicas desde la lista del API. La búsqueda conserva ancestros; el selector de padre excluye la propia cuenta y sus descendientes.
5. CuentasPage.tsx carga empresas y reinicia el espacio de cuentas al cambiar de empresa. CuentaWorkspace.tsx administra carga, creación, edición, reactivación y desactivación, con búsqueda y expansión.
6. src/App.tsx agrega navegación entre empresas y cuentas. App.css incluye estilos adaptables.

## API utilizada

GET /api/empresas
GET y POST /api/empresas/{empresaId}/cuentas-contables
PUT y DELETE /api/empresas/{empresaId}/cuentas-contables/{id}

DELETE desactiva; no elimina. Las nuevas cuentas se crean activas. Para reactivar, edita una cuenta inactiva y elige Reactivar al guardar. El backend mantiene la validación definitiva.

Se corrigió la ubicación de los atributos GET por id en CuentasContablesController: estaban asociados al método jerárquico y ObtenerPorId quedaba sin ruta. Reinicia el backend para cargar esa corrección, necesaria para CreatedAtAction al crear.

## Verificación

npm run build
npm run lint
npm test

Las seis pruebas del árbol usan el ejecutor nativo de Node (Node 24 recomendado). Cubren orden, niveles, búsqueda con ancestros, contracción, estado y ciclos. Las pruebas no modifican la base de datos.

## Nuevo asiento

Selecciona una empresa activa y pulsa Nuevo asiento. El formulario carga períodos abiertos y cuentas activas sin subcuentas. Ingresa fecha dentro del período, número manual único por empresa, concepto y al menos dos líneas. Cada línea admite un importe positivo solo en Debe o Haber. Se admiten punto o coma decimal, máximo dos decimales y el rango decimal(18,2); no se admiten separadores de miles. Los totales se calculan con centavos enteros y los números JSON se envían sin conversión a punto flotante.

Guardar requiere un asiento válido y cuadrado; bloquea envíos simultáneos. Una respuesta exitosa agrega el asiento al listado y abre su detalle. Los errores conservan el formulario. El backend vuelve a validar el período, la empresa, las cuentas y el número. Registrado por es opcional y declarado manualmente; no representa identidad autenticada. Cancelar solicita descartar los datos cuando el formulario tiene cambios.

Verificación de este bloque: build y lint correctos, 17 pruebas automatizadas aprobadas. Flujo visual de alta exitosa y rechazo 409 con conservación de datos verificado contra API simulada temporal. La prueba integrada con LocalDB no pudo ejecutarse porque la instancia no inició; no se crearon movimientos en la base del usuario. Las nuevas pruebas están en src/features/asientos/crear.test.mjs.
