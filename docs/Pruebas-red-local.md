# Pruebas de NEXORA ERP en la red local

Dirección actual: http://192.168.0.21:8080. Misma red Wi-Fi/LAN; el equipo servidor debe permanecer encendido y ambos procesos deben estar activos.

1. Iniciar-API.ps1 inicia la API y SQL local.
2. Iniciar-Nexora-Red.ps1 inicia la página compilada y el puente /api hacia 127.0.0.1:5036. La API y SQL no necesitan exponerse a la red. El cliente usa direcciones relativas, también durante la renovación de sesión.
3. Ejecutar Habilitar-Acceso-Red.cmd y aceptar la elevación de Windows. La regla se limita a node.exe, TCP 8080, IP 192.168.0.21, interfaz Wi-Fi y LocalSubnet; no cambia el perfil de red pública ni desactiva el firewall.
4. Abrir la dirección desde computadoras/tabletas/teléfonos de esa red. Usar los usuarios normales del sistema.

Se publica dist-red, una versión compilada sin fuentes ni servidor de desarrollo. Para actualizar: en frontend/sistema-contable ejecutar npm run build -- --mode red --outDir dist-red. La configuración .env.red usa VITE_API_URL vacío, permitiendo /api en el mismo origen.

La IP puede cambiar por DHCP: reservar 192.168.0.21 en el router o ajustar el lanzador y la regla. Si otros equipos no conectan, revisar que no estén en la red de invitados o que el router no tenga aislamiento entre clientes.

Este acceso HTTP es para pruebas en una red de confianza. La publicación definitiva debe servir HTTPS con un certificado confiable, un servicio permanente y respaldos. No abrir ni redirigir este puerto hacia Internet. Para retirar la regla temporal: Remove-NetFirewallRule -Name NexoraERP-PruebasLAN-8080 (PowerShell administrador). Las fotos se respaldan junto con la carpeta FotosUsuarios y la base de datos.

Verificación realizada desde el servidor: página 200, /api/auth/empresas disponible por el mismo origen y /api/empresas devuelve 401 sin sesión. La prueba desde otro equipo depende de habilitar la regla de firewall con permisos de administrador de Windows.
