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

> El cliente se conecta al servidor por el nombre del servicio (`IpServidor: servidor`): `SettingsManager`
> lee la variable de entorno y `Cliente.cs` acepta tanto una IP como un nombre de host.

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

## Imágenes

Multi-stage build en los 7 Dockerfiles (`Dockerfile.servidor`, `.cliente`, `.pagos`, `.estadisticas`,
`.comprobantes`, `.admin`, `.clientepagos`): una etapa `build` con el SDK completo (`mcr.microsoft.com/dotnet/sdk:8.0`, que
restaura y publica) y una etapa `final` liviana que solo copia lo ya publicado (`COPY --from=build`), sin el
SDK. La imagen base de la etapa final depende del tipo de proyecto: `aspnet:8.0` para los que son ASP.NET
Core (`servidor`, `pagos`, `estadisticas`), `runtime:8.0` para los que son consola pura (`cliente`,
`comprobantes`, `admin`, `clientepagos`), que no necesitan el host web.

`.dockerignore` excluye `bin/`, `obj/` y los archivos de IDE para no arrastrar binarios compilados en otra
plataforma al contexto de build.

**Un detalle no obvio**: la etapa final mantiene `WORKDIR /out` (en vez del más típico `/app`), porque
`docker-compose.yml` monta los volúmenes de persistencia justo ahí (`./data/comprobantes:/out/Comprobantes`,
`./data/imagenes:/out/Imagenes`) y el Servidor lee `CarpetaComprobantes` como ruta relativa al directorio
de trabajo del proceso — si el WORKDIR cambiara, la app escribiría en un directorio que no está montado y
se perdería la persistencia.

### Comparación single-stage vs multi-stage (requerimiento 2 de la letra)

`Dockerfile.servidor.singlestage` es una copia de la versión vieja (una sola etapa, con `dotnet build`, sin
descartar el SDK de la imagen final), conservada solo para medir la diferencia:

| Imagen | Build | Tamaño |
|---|---|---|
| Servidor | single-stage (`dotnet build`, el SDK queda en la imagen final) | **959 MB** |
| Servidor | multi-stage (`dotnet publish` + `aspnet:8.0` en la etapa final) | **236 MB** |

**~75% más chica (unas 4 veces menos peso)**: la diferencia es básicamente el SDK de .NET, que pesa cerca de
1 GB él solo y hace falta para *compilar* la app pero no para *correrla* — con multi-stage ese peso se queda
en la etapa `build`, intermedia, y nunca llega a la imagen que termina corriendo.

El resto de los servicios, multi-stage desde el mismo cambio, quedaron en un rango similar:

| Servicio | Base imagen final | Tamaño |
|---|---|---|
| Servidor | `aspnet:8.0` | 236 MB |
| ServidorPagos | `aspnet:8.0` | 221 MB |
| ServidorEstadisticas | `aspnet:8.0` | 222 MB |
| Cliente | `runtime:8.0` | 195 MB |
| ServidorComprobantes | `runtime:8.0` | 197 MB |
| ClienteAdmin | `runtime:8.0` | 196 MB |
| ClienteWebPagos | `runtime:8.0` | 196 MB |

(Medido con `docker build` / `docker compose build` + `docker images`, .NET 8, Docker Desktop en Windows x86_64.)

## Variables de entorno (requerimiento 2 de la letra)

**Convención acordada**: la variable de entorno se llama exactamente igual que la clave del archivo de
configuración, así no hay dos nombres para lo mismo. El archivo queda como valor por defecto para correr desde
el IDE, y en Docker se pisa con `ENV` (Dockerfile) o `environment` (compose).

- **Servidor** (pasó de `App.config` a `appsettings.json` en esta entrega) **y los proyectos nuevos** (`pagos`,
  `estadisticas`, `comprobantes`, `admin`, `clientepagos`): `IConfiguration` con `appsettings.json`, pisable con variables de entorno del mismo nombre.
- **Cliente TCP** (`cliente`): `SettingsManager.LeerConfig(clave)` lee primero la variable de entorno y, si no
  está, cae a `App.config`: `Environment.GetEnvironmentVariable(clave) ?? appSettings[clave]`.

| Variable                  | Dónde se usa | Valor en compose |
|----------------------------|--------------|-------------------|
| `IpServidor`               | Servidor     | `0.0.0.0`         |
| `PuertoServidor`           | Servidor     | `6669`            |
| `TiempoDeEsperaDeReserva`  | Servidor     | `5`               |
| `CarpetaComprobantes`      | Servidor     | `/out/Comprobantes` |
| `PagosUrl`                 | Servidor (API web, polling) | `http://pagos:5001` |
| `WebhookPagosSecreto`      | Servidor y Pagos (firma HMAC del webhook) | `edison-secreto-webhook-pagos` (en Pagos, desde su `appsettings.json`) |
| `WebhookPagosHabilitado`   | Servidor y Pagos | `true` (con `false` Pagos no avisa y el Servidor consulta por polling) |
| `IntervaloPollingPagos`    | Servidor (segundos entre consultas si el webhook está desactivado) | `10` |
| `WebhookPagosUrl`          | Pagos | `http://servidor:5000/api/webhooks/pagos` |
| `IpServidor` / `PuertoServidor` | Cliente (para conectarse) | `servidor` / `6669` (nombre del servicio en compose, DNS interno) |
| `IpCliente` / `PuertoCliente`   | Cliente | `0.0.0.0` / `0` |
| `EstadisticasGrpcUrl`      | ClienteAdmin | `http://estadisticas:5002` |
| `ServidorUrl`              | ClienteWebPagos | `http://servidor:5000` |

`WebhookPagosHabilitado` tiene que valer lo mismo en Servidor y Pagos: si Pagos lo tiene en `false` y el
Servidor en `true`, nadie avisa de los pagos acreditados.

### Cómo probarlo (con y sin variables)

- **Sin variables** (toma `appsettings.json`): `dotnet run --project Servidor` -> escucha en `0.0.0.0:6669`.
- **Con variables**: en bash `PuertoServidor=7000 dotnet run --project Servidor`, en PowerShell
  `$env:PuertoServidor="7000"; dotnet run --project Servidor` -> escucha en `7000`. El cliente igual:
  `PuertoServidor=7000 dotnet run --project Cliente`.
- **En Docker**: `docker compose exec servidor printenv | grep -E "Servidor|Reserva|Comprobantes"` muestra
  los valores que está usando el contenedor.

## Volúmenes (requerimiento 2 de la letra: acceso a imágenes desde el host)

El Servidor guarda las imágenes de modelos en una carpeta relativa `Imagenes` (`AccionesMenu.CarpetaImagenes`),
relativa al directorio de trabajo del proceso. Como el `Dockerfile.servidor` deja el `WORKDIR` final en `/out`,
esa carpeta queda en `/out/Imagenes` dentro del contenedor. `docker-compose.yml` la monta como bind mount a
`./data/imagenes` en el host, así las imágenes quedan accesibles desde la máquina host sin entrar al contenedor.

Los comprobantes del requerimiento 5 usan el mismo mecanismo: `CarpetaComprobantes=/out/Comprobantes` montada
en `./data/comprobantes`.

## Cliente: espera activa al Servidor

Que el *contenedor* del Servidor haya arrancado no significa que el `TcpListener` ya esté escuchando
(`dotnet` todavía tiene que levantar el runtime y correr `Main`). Si el Cliente depende solo de que el
contenedor arrancó, se conecta antes de tiempo y falla con "No se pudo conectar al servidor" — nos pasó
al probarlo.

La solución no podía ser un `healthcheck` del Servidor al estilo del de MySQL (ver más abajo), porque un
`healthcheck` corre para siempre mientras el contenedor esté vivo: abriría una conexión TCP real al puerto
cada pocos segundos, y nuestro protocolo no distingue eso de un cliente real — el Servidor loguea y numera
cualquier conexión aceptada ("Se conectó el cliente N, yaay"), así que terminaríamos con clientes fantasma
sin parar ensuciando la consola (lo probamos y pasó exactamente eso).

Por eso la espera se resolvió en el `ENTRYPOINT` de `Dockerfile.cliente` en lugar del `docker-compose.yml`:
antes de lanzar `dotnet Cliente.dll`, un loop de shell reintenta conectarse crudo a `$IpServidor:$PuertoServidor`
(el mismo truco `/dev/tcp` que usa el healthcheck de MySQL) hasta que el puerto responde, y recién ahí arranca
la app real. Pasa una sola vez al inicio del contenedor, no en bucle eterno, así que no genera conexiones
fantasma.

## Base de datos (MySQL)

El servicio `mysql` (imagen oficial `mysql:8.4`) corre dentro del mismo `docker-compose.yml`. El Servidor
se conecta a través de `FabricaDeConexiones` (`Dominio/Database/Conexiones.cs`), que arma el connection
string leyendo estas claves de `IConfiguration` (`appsettings.json`, pisable con variables de entorno):

| Variable       | Valor en compose |
|----------------|-------------------|
| `DB_HOST`      | `mysql` (nombre del servicio, DNS interno) |
| `DB_PORT`      | `3306` |
| `DB_NAME`      | `edison` |
| `DB_USER`      | `edison` |
| `DB_PASSWORD`  | `edison` |

**Inicialización**: `Dominio/Database/init.sql` se monta en `/docker-entrypoint-initdb.d/init.sql`, la ruta
que la imagen oficial de MySQL ejecuta automáticamente la primera vez que arranca con el volumen de datos
vacío. Crea las tablas (`usuarios`, `sesiones`, `modelos`, `reservas`, `acciones_de_usuario`) con sus foreign
keys; no carga datos de prueba (esos se siguen cargando desde el cliente, opción 99, igual que antes).
Con el mismo mecanismo se montan `docker/mysql/bases-servicios.sql` (crea `edison_pagos` y
`edison_estadisticas`), `ServidorEstadisticas/Database/init.sql` y `ServidorPagos/Database/init.sql`.

**Si el volumen ya existía** de antes de agregar un servicio, esos scripts no corren y faltan sus tablas (por
ejemplo, Pagos falla con `Table 'edison_pagos.reservas' doesn't exist`). Se arregla sin perder datos corriendo
el script a mano (`Get-Content ServidorPagos/Database/init.sql -Raw | docker compose exec -T mysql mysql -uedison -pedison`
en PowerShell, o `docker compose exec -T mysql mysql -uedison -pedison < ServidorPagos/Database/init.sql` en
bash), o borrando el volumen con `docker compose down -v`.

**Por qué `depends_on` con `condition: service_healthy`**: el Servidor arranca mucho más rápido que MySQL
(que tarda unos segundos en inicializar y correr el `init.sql`), así que si el Servidor intentara conectarse
de entrada fallaría. El `healthcheck` (`mysqladmin ping`) hace que Compose espere a que MySQL esté realmente
listo antes de levantar el Servidor.

**Persistencia**: los datos quedan en el volumen con nombre `mysql-data`, no en un bind mount — sobreviven a
`docker compose down` y a reiniciar los contenedores, pero no están pensados para abrirse desde el host (si
hace falta inspeccionarlos: `docker compose exec mysql mysql -uedison -pedison edison`). Para arrancar de
cero: `docker compose down -v` (el `-v` borra también el volumen con nombre).

## Servicio de estadísticas comerciales (SEC1, SEC2)

`estadisticas` (puerto 5002, base `edison_estadisticas`) escucha eventos de RabbitMQ y lleva contadores por
modelo y generales (SEC1, SEC2), y los expone por gRPC al cliente administrativo (CA1, CA2). No necesita
bind mount: todo lo que persiste queda en MySQL. Detalle completo de diseño en
`ServidorEstadisticas/README.md`.

| Variable | Valor en compose |
|---|---|
| `DB_HOST` / `DB_PORT` / `DB_NAME` / `DB_USER` / `DB_PASSWORD` | `mysql` / `3306` / `edison_estadisticas` / `edison` / `edison` |
| `RABBITMQ_HOST` / `RABBITMQ_PORT` / `RABBITMQ_USER` / `RABBITMQ_PASSWORD` | `rabbitmq` / `5672` / `guest` / `guest` |

Igual que el Servidor principal, este servicio es ASP.NET Core y lee la configuración con `IConfiguration`
(`appsettings.json`, pisable con variables de entorno).

**gRPC**: Kestrel está en `Http2` (h2c, sin TLS) en el puerto 5002, que sirve el servicio `EstadisticasGrpc`
y también `/health` (solo por HTTP/2: `curl --http2-prior-knowledge`). No se usa `Http1AndHttp2` porque sin
TLS Kestrel lo reduce a HTTP/1.1 y gRPC deja de funcionar. `ObtenerEstadisticasModelo`
es streaming (CA1, consulta en vivo de un modelo); `ObtenerEstadisticasGenerales` es unaria con filtros
opcionales (CA2).

## Pagos y confirmación de ventas (SGP, SP3)

`pagos` (puerto 5001, base `edison_pagos`) registra y procesa pagos por REST (`/api/pagos`). Cuando un pago se
acredita, lo notifica al Servidor con un webhook firmado (HMAC-SHA256 en el header `X-Firma`, con reintentos y
backoff exponencial). El Servidor lo recibe en `POST /api/webhooks/pagos`: verifica la firma (401 si no
coincide), convierte la reserva en venta y publica `venta.registrada`. Si el mismo pago llega dos veces
responde 200 "ya procesado" sin generar otra venta. Con `WebhookPagosHabilitado=false` el webhook se desactiva
y el Servidor consulta Pagos cada `IntervaloPollingPagos` segundos.

## Cliente web de pagos (CWP1 a CWP4)

`cliente-pagos` es una aplicación de consola (`ClienteWebPagos`) que usa la API REST del Servidor
(`ServidorUrl`): login/logout con JWT (stateless, el token solo vive en el cliente), catálogo, catálogo en
tiempo real por WebSocket (`/ws/catalogo`), reservas propias, solicitud de pago y estado de los pagos. No
necesita esperar al Servidor en el `ENTRYPOINT` como el `cliente` TCP: no se conecta hasta que el usuario elige
una opción, y si el Servidor no responde la opción avisa y el menú sigue.

## Estado

- [x] Multi-stage build en los 7 Dockerfiles, con comparación de tamaños documentada (single-stage 959 MB vs multi-stage 236 MB para el Servidor)
- [x] `docker-compose.yml` con Servidor, Cliente y MySQL, `healthcheck` y `depends_on`
- [x] Variables de entorno (requerimiento 2 de la letra), con `appsettings.json` (o `App.config` en el Cliente TCP) como respaldo
- [x] Webhook de pagos firmado, con polling como alternativa configurable
- [x] Cliente web de pagos como proyecto de consola, con su servicio en el compose
- [x] Volúmenes bind para imágenes y comprobantes, accesibles desde el host (requerimientos 2 y 5), tanto en el Servidor como en el Cliente principal
- [x] `init.sql` montado como inicialización de MySQL
- [x] Probado end-to-end con Servidor + Cliente + MySQL juntos: comprobante visible en
      `./data/comprobantes`, imagen visible en `./data/imagenes`, y los datos en MySQL persistiendo
      entre reinicios de los contenedores
