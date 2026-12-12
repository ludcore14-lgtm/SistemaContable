# Integración de pedidos de tienda con otros sistemas

Kensei expone un conector REST v1 para que una tienda web, marketplace u otro ERP consulte artículos publicados y registre pedidos en la empresa correspondiente. El transporte es de servidor a servidor por HTTPS; no pongas la clave en código JavaScript del navegador, aplicaciones móviles ni repositorios.

## Activación y clave

1. En Kensei abre **Ventas → Tienda, ofertas e integraciones**.
2. Guarda un nombre para identificar el sistema y habilita la conexión.
3. Genera la clave y cópiala. Kensei solo conserva su huella criptográfica y no vuelve a mostrar el valor.
4. Guarda la clave como secreto en el servidor del sistema que se conecta. Si se pierde, genera una nueva; la anterior quedará invalidada.

## Seguridad de las solicitudes

Incluye `Authorization: Bearer <CLAVE>` en cada solicitud. La API solo ofrece artículos activos que estén publicados en la tienda y sean para venta. Los precios y ofertas vigentes se calculan dentro de Kensei. No se permite enviar un precio propio.

## Consultar catálogo

`GET https://<API-KENSEI>/api/integraciones/tienda/v1/catalogo`

Respuesta: versión, moneda predeterminada y artículos con código, imagen, precio de lista, precio vigente, categoría y datos de oferta cuando aplique.

## Registrar un pedido

`POST https://<API-KENSEI>/api/integraciones/tienda/v1/pedidos`

Encabezados: `Authorization: Bearer <CLAVE>` y `Content-Type: application/json`.

```json
{
  "referencia": "WEB-ORDEN-1042",
  "cliente": {
    "nombre": "Cliente de ejemplo",
    "correo": "cliente@ejemplo.com",
    "telefono": "5555-0101"
  },
  "direccionEntrega": "Zona 1, Ciudad de Guatemala",
  "moneda": "GTQ",
  "lineas": [
    { "codigo": "SKU-001", "cantidad": 2 }
  ]
}
```

Usa una referencia externa única por pedido. Si la conexión reintenta la misma referencia, Kensei devuelve el pedido ya creado sin duplicarlo. El precio y los descuentos se recalculan con el catálogo de Kensei.

Los pedidos externos quedan **pendientes de revisión** en **Ventas → Pedidos de tienda**. El conector no factura, cobra ni descuenta inventario automáticamente. El personal revisa disponibilidad y procesa el pedido con los flujos de Kensei.

Respuestas habituales: `201` pedido recibido, `200` repetición idempotente, `400` solicitud inválida, `401` clave inválida o desactivada, `409` artículo o moneda no disponibles.

## Ofertas

En **Tienda, ofertas e integraciones** crea una oferta porcentual dirigida a un artículo o categoría para una fecha y hora de inicio y fin. La tienda muestra el precio anterior y el precio descontado mientras esté vigente. El servidor vuelve a calcular el descuento cuando recibe el pedido; al vencer la oferta, se usa automáticamente el precio regular del artículo.

## Consideraciones de disponibilidad

El conector no depende de licencias de usuarios de Kensei. Requiere que la API de la empresa esté disponible por HTTPS. InfinityFree solo sirve el frontend estático; no ejecuta la API ASP.NET ni su base SQL.
