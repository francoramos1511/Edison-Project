# Edison - Guía de Docker

## Cómo levantar todo

```
docker compose up --build
```

El `cliente` queda interactivo en la misma terminal (menú de consola). Para correrlo en otra terminal
aparte: `docker compose run --rm cliente`.

> El cliente se conecta al servidor por el nombre del servicio (`IpServidor: servidor`): `SettingsManager`
> lee la variable de entorno y `Cliente.cs` acepta tanto una IP como un nombre de host.

## Imágenes

Multi-stage build en los 6 Dockerfiles (`Dockerfile.servidor`, `.cliente`, `.pagos`, `.estadisticas`,
`.comprobantes`, `.admin`): una etapa `build` con el SDK completo (`mcr.microsoft.com/dotnet/sdk:8.0`, que
restaura y publica) y una etapa `final` liviana que solo copia lo ya publicado (`COPY --from=build`), sin el
SDK. La imagen base de la etapa final depende del tipo de proyecto: `aspnet:8.0` para los que son ASP.NET
Core (`servidor`, `pagos`, `estadisticas`), `runtime:8.0` para los que son consola pura (`cliente`,
`comprobantes`, `admin`), que no necesitan el host web.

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
| Servidor | single-stage (`dotnet build`, el SDK queda en la imagen final) | **1.46 GB** |
| Servidor | multi-stage (`dotnet publish` + `aspnet:8.0` en la etapa final) | **386 MB** |

**~74% más chica (casi 4 veces menos peso)**: la diferencia es básicamente el SDK de .NET, que pesa cerca de
1 GB él solo y hace falta para *compilar* la app pero no para *correrla* — con multi-stage ese peso se queda
en la etapa `build`, intermedia, y nunca llega a la imagen que termina corriendo.

El resto de los servicios, multi-stage desde el mismo cambio, quedaron en un rango similar:

| Servicio | Base imagen final | Tamaño |
|---|---|---|
| Servidor | `aspnet:8.0` | 386 MB |
| ServidorPagos | `aspnet:8.0` | 356 MB |
| ServidorEstadisticas | `aspnet:8.0` | 358 MB |
| Cliente | `runtime:8.0` | 315 MB |
| ServidorComprobantes | `runtime:8.0` | 318 MB |
| ClienteAdmin | `runtime:8.0` | 317 MB |

(Medido con `docker build` / `docker compose build` + `docker images`, .NET 8, Docker Desktop en Mac arm64.)

## Variables de entorno (requerimiento 2 de la letra)

`SettingsManager.LeerConfig(clave)` lee primero la variable de entorno y, si no está, cae a `App.config`:
`Environment.GetEnvironmentVariable(clave) ?? appSettings[clave]`. **Convención acordada**: la variable de
entorno se llama exactamente igual que la clave de `App.config` (`ServidorConfig.ClaveIpServidor`, etc.), así
no hay dos nombres para lo mismo. `App.config` queda como valor por defecto para correr desde el IDE, y en
Docker se pisa con `ENV` (Dockerfile) o `environment` (compose).

| Variable                  | Dónde se usa | Valor en compose |
|----------------------------|--------------|-------------------|
| `IpServidor`               | Servidor     | `0.0.0.0`         |
| `PuertoServidor`           | Servidor     | `6669`            |
| `TiempoDeEsperaDeReserva`  | Servidor     | `5`               |
| `CarpetaComprobantes`      | Servidor     | `/out/Comprobantes` |
| `IpServidor` / `PuertoServidor` | Cliente (para conectarse) | `servidor` / `6669` (nombre del servicio en compose, DNS interno) |
| `IpCliente` / `PuertoCliente`   | Cliente | `0.0.0.0` / `0` |

### Cómo probarlo (con y sin variables)

- **Sin variables** (toma `App.config`): `dotnet run --project Servidor` -> escucha en `0.0.0.0:6669`.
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
string leyendo estas claves con el mismo `SettingsManager` (variable de entorno, sin fallback a `App.config`
porque son nuevas y no existían en la entrega anterior):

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

## Estado

- [x] Multi-stage build en los 6 Dockerfiles, con comparación de tamaños documentada (single-stage 1.46 GB vs multi-stage 386 MB para el Servidor)
- [x] `docker-compose.yml` con Servidor, Cliente y MySQL, `healthcheck` y `depends_on`
- [x] Variables de entorno (requerimiento 2 de la letra), con `App.config` como respaldo
- [x] Volúmenes bind para imágenes y comprobantes, accesibles desde el host (requerimientos 2 y 5)
- [x] `init.sql` montado como inicialización de MySQL
- [x] Probado end-to-end con Servidor + Cliente + MySQL juntos: comprobante visible en
      `./data/comprobantes`, imagen visible en `./data/imagenes`, y los datos en MySQL persistiendo
      entre reinicios de los contenedores
