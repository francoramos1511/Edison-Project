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

Una sola etapa cada una (`Dockerfile.servidor`, `Dockerfile.cliente`), imagen base `mcr.microsoft.com/dotnet/sdk:8.0`,
sin multi-stage build (restricción de la letra). `.dockerignore` excluye `bin/`, `obj/` y los archivos de IDE
para no arrastrar binarios compilados en otra plataforma al contexto de build.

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

## Qué falta acá (no bloquea a nadie, se completa en orden)

- [ ] Sumar el servicio `mysql` al compose + `healthcheck` + `depends_on` (después de que `feature/mysql`
      tenga el `init.sql` y la cadena de conexión definidos)
- [ ] Montar `init.sql` como volumen de inicialización de MySQL
- [x] Confirmar y descomentar la variable/volumen de comprobantes
- [ ] Probar el circuito completo end-to-end con `docker compose up`
