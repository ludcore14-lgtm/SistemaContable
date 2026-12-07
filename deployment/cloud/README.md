# Preparación de Kensei para cloud

Este documento describe el estado del repositorio y el despliegue requerido. No contiene credenciales ni ejecuta cambios sobre la base de datos o el sitio publicado.

## Plataforma compatible

Kensei usa una API ASP.NET Core 10 y SQL Server. El backend también utiliza `System.Drawing` en la generación de reportes; Microsoft documenta `System.Drawing.Common` como compatible únicamente con Windows desde .NET 6. Por eso, la ruta de menor riesgo es una VM Windows Server con IIS y el Hosting Bundle de .NET 10, conectada por red privada a SQL Server 2022 o Azure SQL. Para hospedar el API en Linux primero hay que sustituir esa dependencia y validar los reportes en esa plataforma.

InfinityFree puede seguir sirviendo los archivos estáticos del frontend React, pero no el backend ASP.NET Core ni SQL Server. La API y la base deben estar en servicios compatibles.

## Variables de entorno del API

Configura secretos en el administrador del proveedor o en el servicio del proceso, nunca en `appsettings.json`, GitHub ni en este repositorio:

| Variable ASP.NET | Uso |
|---|---|
| `ConnectionStrings__DefaultConnection` | Cadena de conexión SQL Server/Azure SQL con cifrado TLS habilitado. |
| `Jwt__Key` | Clave aleatoria robusta para firmar sesiones. Debe ser estable entre reinicios; al cambiarla se invalidan los tokens existentes. |
| `Cors__AllowedOrigins__0` | Origen HTTPS exacto del frontend, por ejemplo `https://kensei.gt.tc`. |
| `DataProtection__KeysDirectory` | Carpeta persistente, accesible solo por la identidad del servicio. |
| `DataProtection__CertificatePath` | Opcional en Windows de una sola instancia; obligatorio en Linux de producción o si varias instancias comparten el llavero. Certificado PFX fuera del repositorio. |
| `DataProtection__CertificatePassword` | Contraseña del PFX en el almacén de secretos. |
| `Fel__DirectorioConfiguracion` | Carpeta persistente de configuraciones FEL cifradas. |
| `FotosUsuarios__Directorio` | Carpeta persistente de fotos de usuario. |
| `FirmasMedicas__Directorio` | Carpeta persistente de firmas y sellos médicos. |
| `Reportes__Directorio` | Carpeta persistente de catálogos y formatos personalizados de reportes. Debe incluir las plantillas originales de `Reportes/`. |

En Windows, si no se configura `DataProtection__KeysDirectory`, se conserva el llavero actual de `%LOCALAPPDATA%` protegido con DPAPI. En producción Linux, el API ahora falla al iniciar si no se configura una ruta persistente y un certificado con clave privada para proteger el llavero.

## Red y TLS

- Publicar el frontend y el API únicamente por HTTPS con certificados válidos.
- Mantener SQL Server sin puerto público; permitir conexiones solo desde la red privada del API.
- Configurar IIS como proxy del API y limitar sus reglas al origen y métodos necesarios.
- Si se usa Cloudflare, configurar el Worker `tools/Cloudflare-Directorio` con los códigos e identificadores de empresas y el `apiUrl` HTTPS del API cloud. El Worker únicamente publica el directorio de empresas; no almacena ni reenvía las operaciones del ERP.
- Para alojar varias empresas en una instancia compartida, cada entrada del directorio puede apuntar al mismo API cloud; el catálogo y los datos se separan por empresa dentro de Kensei. No crees una entrada pública hasta tener definido el hostname final.
- Los equipos de sucursal necesitan acceso a la URL del API. Para una red aislada se requiere VPN/enlace privado; no se debe exponer SQL Server a las sucursales.
- `tools/ApiPublica.mjs` es una puerta local que reenvía al API del mismo equipo; no es el servidor cloud ni se debe exponer como sustituto del API.

## Migración de datos

1. Confirmar el proveedor, sistema operativo, versión de SQL Server, red privada, almacenamiento persistente y política de respaldos.
2. Preparar un entorno de preproducción separado y desplegar el API publicado para `net10.0`.
3. Crear la base cloud, hacer un respaldo consistente de la base actual y restaurarlo en la base de preproducción. No apuntar Kensei de prueba a la base productiva.
4. Aplicar las migraciones de EF Core en preproducción y revisar la conciliación de ventas, inventario, contabilidad y saldos antes de habilitar usuarios.
5. Copiar las carpetas persistentes configuradas y validar permisos de lectura/escritura. Probar restauración de base y archivos antes del cambio definitivo.
6. Como las credenciales SMTP/FEL existentes están cifradas con las claves de protección locales de Windows, planifica volver a capturarlas en el entorno cloud si el llavero DPAPI no se puede trasladar de forma segura. No copies claves privadas ni credenciales al repositorio.
7. Configurar el Worker del directorio para enviar a la URL cloud, probar inicio de sesión y flujos en preproducción, y planificar ventana, respaldo y reversión antes del cambio de DNS.

Las migraciones de base no se ejecutan automáticamente al arrancar el API. Esto evita que varias instancias modifiquen el esquema simultáneamente; deben aplicarse como paso de despliegue controlado.

## Estado conocido y límites

- `appsettings.json` usa LocalDB como valor de desarrollo y no sirve en cloud.
- El backend está diseñado para SQL Server; no se puede cambiar simplemente a MySQL de InfinityFree.
- El frontend tiene resolución de API por empresa mediante `VITE_DIRECTORY_URL` y Cloudflare Worker.
- Configuración FEL contiene el contrato del conector, pero la certificación FEL aún no tiene un transportista implementado.
- Esta preparación no publica, modifica, migra ni elimina datos del sitio o de la base productiva.
