# Edison - Guía de Docker

## Cómo levantar todo

```
docker compose up --build
```

El `cliente` queda interactivo en la misma terminal (menú de consola). Para correrlo en otra terminal
aparte: `docker compose run --rm cliente`.

> **Estado actual (20/10):** con `docker compose up --build` el **servidor** levanta y queda escuchando
> correctamente (probado). El **cliente** todavía no se conecta dentro del compose: `SettingsManager`
> hoy solo lee `App.config`, así que ignora el `IpServidor: servidor` de este archivo y usa el valor
> hardcodeado `127.0.0.1` de `Cliente/App.config` — dentro de su propio contenedor eso no resuelve al
> servidor. Esto se resuelve solo cuando `feature/config-env` (tarea 3.1) mergee a `develop`; no hay nada
> para arreglar acá. Para confirmar que la red de Docker en sí funciona mientras tanto:
> ```
> docker compose exec cliente bash -c 'exec 3<>/dev/tcp/servidor/6669 && echo CONECTA || echo NO-CONECTA'
> ```

## Imágenes

Una sola etapa cada una (`Dockerfile.servidor`, `Dockerfile.cliente`), imagen base `mcr.microsoft.com/dotnet/sdk:8.0`,
sin multi-stage build (restricción de la letra). `.dockerignore` excluye `bin/`, `obj/` y los archivos de IDE
para no arrastrar binarios compilados en otra plataforma al contexto de build.

## Variables de entorno (requerimiento 2 de la letra)

`SettingsManager` va a leer primero la variable de entorno y, si no está, cae a `App.config`
(tarea 3.1, Maca). **Propuesta**: que la variable de entorno se llame exactamente igual que la clave que ya
usamos hoy en `App.config` (`ServidorConfig.ClaveIpServidor`, etc.) — así no hay dos nombres distintos para
lo mismo y `SettingsManager.LeerConfig(clave)` queda en una sola línea:
`Environment.GetEnvironmentVariable(clave) ?? ConfigurationManager.AppSettings[clave]`.

Con esa convención, las variables que ya puedo fijar en `docker-compose.yml` son:

| Variable                  | Dónde se usa | Valor en compose |
|----------------------------|--------------|-------------------|
| `IpServidor`               | Servidor     | `0.0.0.0`         |
| `PuertoServidor`           | Servidor     | `6669`            |
| `TiempoDeEsperaDeReserva`  | Servidor     | `5`               |
| `IpServidor` / `PuertoServidor` | Cliente (para conectarse) | `servidor` / `6669` (nombre del servicio en compose, DNS interno) |
| `IpCliente` / `PuertoCliente`   | Cliente | `0.0.0.0` / `0` |

**Pendiente de confirmar con el equipo** (no es decisión mía sola):
- Nombre de la variable para la carpeta de comprobantes (`feature/cancelacion-reservas`, tarea 2.4) — propongo
  `CarpetaComprobantes`, mismo patrón que las de arriba. Queda comentado en `docker-compose.yml` hasta que
  Franco confirme el nombre real que usa en el código.
- Variables de conexión a MySQL (`feature/mysql`, tarea 4.2) — las agrega Maca cuando defina la cadena de conexión.

## Volúmenes (requerimiento 2 de la letra: acceso a imágenes desde el host)

El Servidor guarda las imágenes de modelos en una carpeta relativa `Imagenes` (`AccionesMenu.CarpetaImagenes`),
relativa al directorio de trabajo del proceso. Como el `Dockerfile.servidor` deja el `WORKDIR` final en `/out`,
esa carpeta queda en `/out/Imagenes` dentro del contenedor. `docker-compose.yml` la monta como bind mount a
`./data/imagenes` en el host, así las imágenes quedan accesibles desde la máquina host sin entrar al contenedor.

Mismo mecanismo va a aplicar a los comprobantes del requerimiento 5 una vez que `feature/cancelacion-reservas`
defina esa carpeta (ver tabla de arriba).

## Qué falta acá (no bloquea a nadie, se completa en orden)

- [ ] Sumar el servicio `mysql` al compose + `healthcheck` + `depends_on` (después de que `feature/mysql`
      tenga el `init.sql` y la cadena de conexión definidos)
- [ ] Montar `init.sql` como volumen de inicialización de MySQL
- [ ] Confirmar y descomentar la variable/volumen de comprobantes
- [ ] Probar el circuito completo end-to-end con `docker compose up`
