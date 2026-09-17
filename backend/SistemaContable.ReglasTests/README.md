# Pruebas de asientos y períodos

Ejecutar desde la raíz del repositorio:

```powershell
dotnet run --project backend/SistemaContable.ReglasTests/SistemaContable.ReglasTests.csproj --no-launch-profile
```

Requiere .NET 10 y SQL Server LocalDB (`MSSQLLocalDB`). Es un ejecutable de integración sin paquetes adicionales de pruebas; devuelve un código distinto de cero si falla una comprobación. No se ejecuta con `dotnet test`.

Usa los controladores, servicios, middleware y migraciones reales. Levanta HTTP en un puerto local disponible, crea una base con nombre único `SistemaContable_ReglasTests_<guid>` y la elimina al terminar, incluso ante fallos normales. No lee la conexión de la aplicación ni modifica su base existente. Una interrupción forzada del proceso puede dejar la base temporal pendiente de limpieza.

Comprueba 55 resultados HTTP y condiciones sobre auditoría, anulación, períodos con movimientos, límites decimal(18,2), nulos y longitudes. Las pruebas son secuenciales; no verifican concurrencia entre solicitudes.

Reglas verificadas:

- Un período abierto con asientos, incluidos anulados, no puede cambiar año, mes ni fechas (409); enviar el mismo calendario está permitido.
- Un período cerrado sigue rechazando PUT (409). Cerrar/reabrir mantienen los endpoints PATCH existentes, también con asientos.
- PUT de asiento conserva CreatedBy y CreatedAtUtc. CreatedBy ya no forma parte del DTO de actualización; un campo JSON antiguo con ese nombre se ignora.
- Debe/Haber deben ser no negativos, no superar 9999999999999999.99 y ser representables exactamente con dos decimales. Se rechaza el exceso de precisión (400), sin redondearlo; 1.2300 es válido.
- Se rechazan líneas nulas y textos normalizados que exceden las longitudes de base de datos (400).
- Se conservan los resultados de anulación válida, doble anulación, edición de anulado, período cerrado, motivo/usuario vacío y asiento inexistente.
