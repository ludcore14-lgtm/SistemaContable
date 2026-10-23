# Guardar el código de KENSEI en GitHub

El proyecto ya tiene Git y un remoto origin configurado hacia https://github.com/ludcore14-lgtm/SistemaContable.git, en la rama main. No necesitas crear otro repositorio ni ejecutar git init. Esta guía no sube archivos automáticamente.

## Antes de la primera subida de estos cambios

1. En GitHub verifica que el repositorio sea privado y que solo las personas autorizadas tengan acceso.
2. Guarda una versión local con Herramientas-Kensei/Copias-y-versiones/Guardar-Version.cmd y una copia externa de los datos.
3. Revisa los archivos que vas a versionar y su contenido. Excluye bases, respaldos, logs, resultados de pruebas con datos reales, empresas, FRX de clientes, claves, tokens y contraseñas.
4. Los appsettings.json y appsettings.Development.json ya están rastreados. Revisa ambos y también el historial. Un .gitignore no retira un archivo rastreado ni elimina datos de commits anteriores.

Para dejar de rastrear el archivo local de desarrollo sin borrarlo del disco, cuando hayas revisado el cambio:

```powershell
git rm --cached -- backend/SistemaContable.Api/appsettings.Development.json
```

Si contiene secretos que ya fueron subidos, hay que revocarlos/rotarlos y tratar el historial antes de publicar otra vez. Mantén appsettings.json como configuración compartida sin secretos y guarda los valores reales en el almacén de secretos de .NET, variables del entorno o archivos locales excluidos. No modifiques una clave activa sin planificar su efecto sobre sesiones y credenciales cifradas.

## Subir cambios revisados desde una terminal en la carpeta del proyecto

```powershell
git status --short
git diff --stat
```

Agrega los archivos concretos ya revisados. Por ejemplo, para una corrección puntual:

```powershell
git add -- ruta/del/archivo-revisado
git diff --cached --stat
git diff --cached
git commit -m "Describe la mejora realizada"
git push origin main
```

Reemplaza la ruta de ejemplo por una ruta real. No agregues todo sin revisar; el proyecto tiene muchos cambios locales acumulados. Si GitHub solicita acceso, usa el inicio de sesión del administrador de credenciales de Git o GitHub Desktop, nunca pegues tu contraseña o un token en la URL del remoto.

Si la subida se rechaza porque hay cambios remotos, detente y revisa esos cambios; no utilices push --force como solución.

## Marcar una versión estable

Después de subir y probar el código correspondiente, elige un número nuevo; este es un ejemplo, no una etiqueta ya creada:

```powershell
git tag -a v1.0.0 -m "Primera versión estable validada"
git push origin v1.0.0
```

En GitHub abre Releases → Draft a new release, selecciona la etiqueta y describe las mejoras y validaciones. Las releases se apoyan en etiquetas de Git y permiten identificar un punto concreto del código.

El ZIP automático de código de GitHub no incluye tu base de datos, secretos ni una instalación lista para ejecutar. No adjuntes nuestras carpetas Versiones o Respaldos a una release: contienen información privada. Un instalador público requiere un paquete limpio sin configuración ni datos del cliente.

Documentación oficial:

* [Subir código local](https://docs.github.com/en/migrations/importing-source-code/using-the-command-line-to-import-source-code/adding-locally-hosted-code-to-github)
* [Qué son las releases](https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases)
* [Administrar releases](https://docs.github.com/en/repositories/releasing-projects-on-github/managing-releases-in-a-repository)
