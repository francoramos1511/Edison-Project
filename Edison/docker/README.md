# Edison - Guía de Docker

## Cómo levantar todo

**0. Descargar el código**: desde el release de la entrega en GitHub
(https://github.com/ArqSis-PDR-2026-2/327396_230508_235976/releases), bajar el archivo **Source code (zip)** y
descomprimirlo. Hace falta tener Docker Desktop instalado y en ejecución.

Todos los comandos se ejecutan desde la carpeta `Edison` que está dentro de la carpeta descomprimida, que es
donde está el `docker-compose.yml`:

```
cd Edison
```

**1. Servidores e infraestructura**, en segundo plano (`-d`), así su salida no ocupa la terminal:

```
docker compose up -d --build mysql rabbitmq servidor pagos estadisticas comprobantes
```

Compose levanta primero MySQL y RabbitMQ y espera a que estén listos (healthchecks) antes de arrancar el
resto. Para ver la salida de un servicio: `docker compose logs -f servidor`.

**2. Clientes**: son interactivos, así que cada uno se ejecuta aparte, en su propia terminal (también desde
la carpeta `Edison`):

```
docker compose run --rm cliente
docker compose run --rm cliente-pagos
docker compose run --rm cliente-admin
```

`cliente` es el Cliente principal (TCP), `cliente-pagos` el Cliente Web de Pagos y `cliente-admin` el Cliente
administrativo. Para tener datos con los que probar, en el Cliente principal se elige la opción 99 (Cargar
datos de prueba).

**3. Detener**: `docker compose down` apaga todo y conserva los datos. Con `docker compose down -v` también se
borran las bases y las colas, y la próxima vez se crean desde cero.

La interfaz de RabbitMQ queda en http://localhost:15672 (usuario y contraseña `guest`).

## Imágenes desde el Cliente principal

El `cliente` tiene dos carpetas del host montadas, así las imágenes se usan sin copiarlas a mano al
contenedor:

| Carpeta en el host (dentro de `Edison`) | En el contenedor | Para qué |
|---|---|---|
| `data/cliente/imagenes` | `/imagenes` | Imágenes para subir al dar de alta o modificar un modelo |
| `data/cliente/descargas` | `/out/ImagenesDescargadas` | Imágenes descargadas al consultar un modelo |

- **Subir**: copiar la imagen a `data/cliente/imagenes` (por ejemplo `auto.jpg`) y, cuando el Cliente pide la
  ruta de la imagen, escribir `/imagenes/auto.jpg`.
- **Descargar**: al consultar un modelo y aceptar descargar su imagen, el Cliente muestra la ruta del
  contenedor (`/out/ImagenesDescargadas/...`); el archivo queda en `data/cliente/descargas` del host.

Las carpetas se crean solas la primera vez que se corre el cliente.

## Pruebas y configuración

- **Archivos del Servidor**: las imágenes que guarda el Servidor quedan en `data/imagenes`, los comprobantes de
  reserva en `data/comprobantes` y los comprobantes de venta en `data/comprobantes-ventas` (dentro de `Edison`).
- **Webhook o polling de pagos**: para probar el polling, en `docker-compose.yml` se cambia
  `WebhookPagosHabilitado` a `"false"` en los servicios `servidor` **y** `pagos`, y se corre
  `docker compose up -d servidor pagos`. Para volver al webhook, se pone `"true"` en los dos y se repite el comando.
- **Varias instancias de Comprobantes**: `docker compose up -d --scale comprobantes=3`. Para volver a una sola:
  `docker compose up -d --scale comprobantes=1`.
- **Postman**: la colección está en `postman/postmanCollection.json` (en Postman, **Import**). Sus URLs apuntan a
  `localhost:5000` (Servidor) y `localhost:5001` (Pagos).

## Ejecutar sin Docker (ejecutables Release)

En la raíz del repositorio están los 7 programas compilados en Release para Windows, cada uno en su carpeta con
su archivo de configuración: `Servidor`, `ServidorPagos`, `ServidorEstadisticas`, `ServidorComprobantes`,
`Cliente`, `ClienteWebPagos` y `ClienteAdmin`. Hace falta tener instalados el **.NET Runtime 8.0** y el
**ASP.NET Core Runtime 8.0** (o el .NET SDK 8.0, que incluye los dos).

**1. MySQL y RabbitMQ** siguen corriendo en Docker. Desde la carpeta `Edison`:

```
docker compose up -d mysql rabbitmq
```

No hay que levantar los demás servicios del compose: usan los mismos puertos que los ejecutables (6669, 5000,
5001 y 5002).

**2. Servidores**: abrir cada uno en su propia consola, **desde su carpeta** (doble clic en el `.exe`, o
`cd Servidor` y después `.\Servidor.exe`). Si se lanzan desde otra carpeta, no encuentran su `appsettings.json`.

- `Servidor\Servidor.exe`
- `ServidorPagos\ServidorPagos.exe`
- `ServidorEstadisticas\ServidorEstadisticas.exe`
- `ServidorComprobantes\ServidorComprobantes.exe`

**3. Clientes**, también cada uno en su consola: `Cliente\Cliente.exe`, `ClienteWebPagos\ClienteWebPagos.exe` y
`ClienteAdmin\ClienteAdmin.exe`. Para tener datos, en el Cliente se elige la opción 99.

**Configuración**: los archivos ya apuntan a `localhost` y no hay que cambiar nada. Para desactivar el webhook de
pagos y probar el polling, se pone `WebhookPagosHabilitado` en `false` en `Servidor\appsettings.json` **y** en
`ServidorPagos\appsettings.json`, y se reinician los dos.

**Archivos que se generan**: las imágenes y los comprobantes de reserva quedan en `Servidor\Imagenes` y
`Servidor\Comprobantes`; los comprobantes de venta, en `ServidorComprobantes\Comprobantes`.

**Detener**: Ctrl+C en cada servidor, y `docker compose down` para MySQL y RabbitMQ.
