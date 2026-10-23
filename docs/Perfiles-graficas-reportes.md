# Perfiles, gráficas y reportes

Crear usuario abre directamente el formulario. Editar está disponible en cada fila, incluida la cuenta administradora. Las asignaciones de roles continúan en Accesos. La cuenta SuperUsuario no se puede desactivar ni convertir en usuario común.

Mi perfil se abre desde la esquina superior derecha. Cada usuario puede guardar o quitar su fotografía; el administrador también puede hacerlo desde Editar usuario. PNG, JPEG y WebP, máximo 2 MB. Las rutas validan el usuario actual y los permisos vigentes. Las fotos se guardan por ID global de usuario (una misma foto en sus empresas), fuera de la carpeta pública, y se sirven únicamente mediante la API autenticada. El directorio predeterminado es %LOCALAPPDATA%/SistemaContable/FotosUsuarios, configurable con FotosUsuarios:Directorio. Incluir esta carpeta en los respaldos y conservarla al mover el servicio a otro equipo o cuenta de Windows.

Las gráficas inician en el mes actual de Guatemala y permiten elegir día, semana (lunes a domingo), mes o año y una fecha de referencia. Día muestra el día elegido; semana y mes distribuyen por día; año distribuye por mes. Se excluyen documentos anulados y movimientos de otras empresas. Los importes requieren los permisos correspondientes. Las tarjetas de hoy y mes mantienen sus períodos explícitos.

Los reportes imprimibles existentes incorporan el logo actual de la empresa seleccionada. Se incluye tanto al imprimir como al crear el PDF adjunto a un correo. Si no hay imagen configurada, se conserva el encabezado de texto.

Verificación: pruebas aisladas de límites de fechas, anulaciones, empresas, permisos y fotografías; revisión visual del formulario directo, edición del administrador, carga de imagen y selector mensual/anual.
