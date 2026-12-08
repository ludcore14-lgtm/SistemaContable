# Reglas de trabajo para Kensei

- Al terminar cada cambio solicitado, compilar y validar localmente las partes modificadas.
- Publicar el frontend actualizado en InfinityFree y actualizar el código fuente en GitHub.
- Si el cambio modifica la API, publicar también la API en el servidor cloud configurado y aplicar cualquier migración requerida mediante el procedimiento de despliegue.
- Antes de subir el frontend, confirmar que el build usa el directorio público y las URL HTTPS de API de producción. Nunca publicar un build que apunte a `localhost`.
- Verificar la versión en el sitio después de publicar. Si falta una dirección, credencial o servicio remoto, completar lo que sí sea posible y reportar con claridad qué publicación quedó pendiente y qué dato técnico falta.
- No incluir secretos, certificados privados, respaldos, bases de datos, ni carpetas `dist-*` generadas en commits de GitHub.
