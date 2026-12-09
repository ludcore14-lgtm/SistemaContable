# Tienda en línea Kensei

## Alcance de esta versión

La ruta pública `/tienda/{CODIGO-DE-EMPRESA}` ofrece búsqueda, imágenes y precios de artículos publicados, carrito, creación/ingreso de una cuenta de comprador y envío de pedidos. El comprador se guarda en `TiendaClientes`, separado de `Usuarios`; no recibe acceso al ERP ni consume licencias. El pedido se guarda en `PedidosTienda`, asociado a la empresa, al comprador y a los identificadores/códigos de los artículos.

La empresa publica un artículo desde **Inventarios → Artículos → Editar → Publicar en tienda en línea**. Solo se exponen artículos activos de tipo **Venta**, marcados para tienda y con precio disponible. El pedido queda en **Ventas → Pedidos de tienda** para revisión. En esta primera versión, confirmar la solicitud no genera una factura, no cobra y no descuenta existencias. El personal debe registrar la venta por el flujo comercial de Kensei.

## API pública

Todas las rutas se prefijan por la puerta HTTPS de la institución y `/api/tienda/{codigo}`:

- `GET /catalogo`: catálogo público filtrado por artículos publicados.
- `POST /clientes`: crea una cuenta de tienda y devuelve un token temporal de 30 días.
- `POST /sesion`: inicia sesión de comprador y devuelve el token.
- `DELETE /sesion`: revoca el token actual.
- `POST /pedidos`: requiere `Authorization: Bearer {token}`. Acepta moneda, dirección y líneas con `articuloId` y `cantidad`; los precios se vuelven a consultar en el servidor.

El sobre del pedido conserva empresa, número, moneda, total, dirección, estado y líneas JSON con IDs y códigos de artículo. Ese contrato desacoplado sirve como base para conectores de otros ERP. Cada conector necesitará mapear artículos/clientes y estados al API concreto del ERP elegido; no se declara una conexión a un proveedor externo hasta configurar y validar sus credenciales y contrato API.

## Límites pendientes para una tienda de producción

No incluye pasarela de pago, verificación de correo, cálculo de envío, confirmación automática de stock, reserva de existencias, creación automática de factura/FEL ni adaptadores externos activos. Para habilitarlos se requieren proveedor de pagos, reglas de entrega, decisiones de reserva compartida entre cajas/bodegas y la documentación/credenciales del ERP externo.
