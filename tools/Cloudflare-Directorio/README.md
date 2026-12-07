# Directorio público de empresas Kensei

Este Worker solo atiende `GET /api/auth/institucion/{CODIGO}`. Devuelve el identificador, nombre, código y URL HTTPS directa del API de esa empresa. No recibe credenciales y no reenvía peticiones del ERP.

## Configuración

1. En Cloudflare Workers, crea el Worker `kensei-directorio-empresas` desde esta carpeta.
2. En **Settings → Variables and Secrets → Variables**, agrega `DIRECTORY_JSON` como variable de texto. Ejemplo de estructura (reemplaza cada valor por el dato público real de cada servidor):

   ```json
   [
     {"codigo":"NACON","codigoAcceso":"NACON","id":"00000000-0000-4000-8000-000000000001","nombre":"NACON","apiUrl":"https://api-nacon.example.com"},
     {"codigo":"FERRETERIA-DEMO","codigoAcceso":"FERRETERIA-DEMO","id":"00000000-0000-4000-8000-000000000002","nombre":"Ferretería Demo","apiUrl":"https://api-ferreteria.example.com"}
   ]
   ```

3. Publica el Worker con la dirección `workers.dev` que Cloudflare asigna. No agregues rutas para `/api/*`: el Worker debe quedar limitado al directorio.
4. En la compilación del frontend público, define `VITE_DIRECTORY_URL` con el origen HTTPS `workers.dev` del Worker (sin ruta), y conserva `VITE_API_URL` solo como respaldo local.
5. Para cada servidor cliente, publica el API con un hostname HTTPS estable y configura `Cors:AllowedOrigins` para incluir `https://kensei.gt.tc`. El túnel debe terminar directamente en el API local de esa empresa.

El navegador consulta el directorio al resolver una empresa. Después, `VITE_API_URL` no participa en operaciones iniciadas tras seleccionar una empresa: el frontend usa la `apiUrl` HTTPS entregada por el directorio. La respuesta del directorio puede quedar en caché del navegador durante cinco minutos.

## Pruebas

Desde esta carpeta, ejecuta `node --test src/index.test.mjs`.

## Límite de dominio

`workers.dev` no requiere que la cuenta sea dueña de un dominio. Para publicar un Cloudflare Tunnel bajo un hostname propio, la zona DNS debe permitir el proxy de Cloudflare. Un subdominio gratuito administrado por otro proveedor puede no admitir esa delegación; verifica la zona antes de anunciar una URL permanente a los clientes.
