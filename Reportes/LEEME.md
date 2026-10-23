> **Actualización de integración (15/10/2026):** los 21 formatos ya están conectados a datos del servidor. Impresión, descarga y correo utilizan el FRX de la empresa, con respaldo original como alternativa. Los resúmenes se abren en Ventas → Reporte de ventas y Compras → Reporte de compras. El kárdex utiliza las fechas y el artículo consultados. El catálogo dinámico para dar de alta futuros reportes SQL continúa pendiente. Las descripciones de preparación que aparecen más abajo corresponden a la etapa anterior.

# Reportes de KENSEI

Esta es la carpeta central de formatos editables de FastReport.

```text
Reportes/
  Originales/
    Consultas/Recetario.frx
    Ventas/
    Compras/
    Inventarios/
    Contabilidad/
    Produccion/
    ActivosFijos/
    Agenda/
  Empresas/
    Ferreteria Demo/
      Empresa.txt
      Consultas/Recetario.frx
      Ventas/
      Compras/
      Inventarios/
      Contabilidad/
      Produccion/
      ActivosFijos/
      Agenda/
      Respaldos/Consultas/
  Respaldos/
    Migracion_fecha/
```

- **Originales:** diseños base, sin personalizaciones de empresas.
- **Empresas:** formatos personalizados. Las carpetas muestran el nombre de la empresa. `Empresa.json` conserva su vínculo interno; no lo elimines ni cambies su Id. Puedes cambiar el nombre de la carpeta conservando ese archivo.
- **Respaldos de empresa:** versiones previas de sus formatos, separadas por módulo. El acceso al editor genera un respaldo antes de abrir.
- **Respaldos/Migracion:** copia completa verificada de la organización anterior, conservada para recuperación; no es una carpeta de formatos activos.

Para editar el recetario ejecuta **Herramientas-Kensei/Reportes/Editar-Recetario.cmd** desde `C:\Proyectos\SistemaContable`. Selecciona la empresa, edita y guarda con Ctrl+S. La próxima impresión, descarga o generación para correo utilizará ese formato, sin recompilar.

El recetario está integrado con KENSEI. También hay 17 formatos editables preparados con datos ficticios de vista previa; todavía falta conectarlos a los datos reales. Los reportes actuales del sistema siguen funcionando como antes. Para abrir cualquiera, ejecuta Herramientas-Kensei/Reportes/Editar-Reporte.cmd o usa los accesos separados por módulo en Reportes/Accesos. Consulta FORMATOS.md para ver el inventario y su estado.

Guía detallada: `C:\Proyectos\SistemaContable\docs\Recetario-FastReport.md`.
