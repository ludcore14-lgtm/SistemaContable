# Data

`ApplicationDbContext` centraliza el modelo persistente y configura SQL Server. Las fechas de auditoría se completan automáticamente al crear o actualizar entidades.

Para crear la primera migración:

```powershell
dotnet ef migrations add InitialCreate --project SistemaContable.Api
dotnet ef database update --project SistemaContable.Api
```

La cadena de conexión se define en `ConnectionStrings:DefaultConnection`; en entornos reales debe suministrarse mediante configuración segura, no mediante el archivo de configuración.
