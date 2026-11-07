# ServidorEstadisticas

Escucha eventos de dominio por RabbitMQ y lleva estadísticas comerciales por modelo y generales (SEC1, SEC2
de la letra), y las expone por gRPC para el cliente administrativo (CA1, CA2).

## Qué escucha

Cola `estadisticas` (ya declarada por `RutasEventos`, exchange `edison.eventos`), suscripta a:
- `reserva.confirmada` → `RegistrarReservaConfirmadaAsync`
- `venta.registrada` → `RegistrarVentaAsync`

`ConsumidorEstadisticasHost` (`BackgroundService`) abre la conexión con `ConexionRabbitMQ` y arranca
`ConsumidorEstadisticas` (hereda de `Mensajeria.ConsumidorBase`, que hace el ack/nack: un JSON inválido se descarta y cualquier
otro error vuelve a la cola para reintentarse).

## Esquema (`Database/init.sql`, base `edison_estadisticas`)

- **`estadisticas_modelo`**: un contador por modelo (`cantidad_reservas_confirmadas`,
  `cantidad_ventas_acreditadas`, `total_facturado`). Se actualiza con `INSERT ... ON DUPLICATE KEY UPDATE`,
  así la primera vez que aparece un modelo se crea la fila sola.
- **`eventos_procesados`**: guarda el `EventoId` de cada evento ya aplicado. RabbitMQ entrega "al menos una
  vez", así que un evento se puede reentregar (por ejemplo si el proceso se cae justo después de procesarlo
  pero antes de hacer ack). Antes de aplicar el efecto de un evento, se intenta insertar su id acá; si ya
  estaba, se ignora el evento sin tocar los contadores.

El chequeo de "evento nuevo" y la actualización del contador van en la **misma transacción**: si se corta a
mitad de camino, no queda un estado a medio aplicar.

## Consultas

- `ObtenerPorModeloAsync(modelo)` → SEC1. Devuelve `null` si el modelo todavía no tuvo ninguna reserva ni
  venta (no hay fila en `estadisticas_modelo`).
- `ObtenerGeneralesAsync()` → SEC2. Trae todos los modelos ordenados por `cantidad_ventas_acreditadas`
  descendente (ranking), y calcula el total de ventas y la facturación general sumando esa misma lista.
  **Supuesto**: el ranking es por cantidad de ventas, no por facturación.

## Configuración

`appsettings.json` (variables de entorno la pisan, mismo mecanismo que el resto del sistema):

| Variable | Uso |
|---|---|
| `DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USER`, `DB_PASSWORD` | Conexión a MySQL (`FabricaDeConexiones`) |
| `RABBITMQ_HOST`, `RABBITMQ_PORT`, `RABBITMQ_USER`, `RABBITMQ_PASSWORD` | Conexión a RabbitMQ (`ConexionRabbitMQ`) |

## Contrato gRPC (CA1, CA2)

Definido en `Protos/estadisticas.proto`, servicio `EstadisticasGrpc`. Kestrel está configurado en
`Http2` (`Program.cs`) en el puerto 5002, sin TLS (h2c con *prior knowledge*), porque gRPC solo corre sobre
HTTP/2. No se usa `Http1AndHttp2`: sin TLS no hay negociación ALPN y Kestrel baja ese endpoint a HTTP/1.1
solamente, con lo que las llamadas gRPC fallan con `HTTP_1_1_REQUIRED`. El `/health` sigue respondiendo,
pero también por HTTP/2 (`curl --http2-prior-knowledge http://localhost:5002/health`).

- **`ObtenerEstadisticasModelo(ModeloRequest) returns (stream EstadisticaModeloResponse)`** — CA1, la
  consulta en vivo de un modelo puntual. Manda primero un snapshot con el estado actual (en cero si el
  modelo no tuvo movimientos todavía) y después se queda abierto: cada vez que `ConsumidorEstadisticas`
  procesa un evento que toca ese modelo, `NotificadorEstadisticasEnVivo` empuja la actualización y el
  servidor la reenvía por el mismo stream, sin que el cliente tenga que volver a pedir nada. Es *push*, no
  *polling*: se apoya en `System.Threading.Channels` — cada llamada en curso se suscribe con un canal propio,
  y se desuscribe automáticamente (vía `context.CancellationToken`) cuando el cliente corta la conexión, para
  no acumular canales huérfanos.
- **`ObtenerEstadisticasGenerales(FiltroGeneralesRequest) returns (EstadisticasGeneralesResponse)`** — CA2,
  unaria. Filtros opcionales (`optional` de proto3, con sus flags `HasModeloContiene`/`HasMinimoVentas`):
  `modelo_contiene` (substring, case-insensitive) y `minimo_ventas`. Se filtra en memoria sobre lo que ya
  trae `ObtenerGeneralesAsync` (el conjunto es chico, un modelo por fila). **Los totales
  (`cantidad_total_ventas`, `facturacion_general`) se recalculan sobre el subconjunto filtrado**, no sobre el
  total global del negocio — si el admin filtra, se asume que quiere ver los totales de lo que está mirando.

**Supuesto de tipos**: `total_facturado`/`facturacion_general` se mandan como `double` porque protobuf no
tiene un tipo `decimal` nativo; para montos de venta en este contexto la pérdida de precisión de `double` es
irrelevante en la práctica.

## Decisión de diseño: `ConexionRabbitMQ` y `LeerObligatoria` se movieron a `Mensajeria`

Antes vivían adentro de `Servidor`, pensadas solo para el publisher. Como ahora cualquier servicio que
consuma eventos las necesita, se movieron al proyecto compartido `Mensajeria` en vez de duplicar el código.
De paso, `ConexionRabbitMQ` dejó de tener el nombre de cliente de RabbitMQ hardcodeado (`"edison-servidor"`)
y ahora lo recibe por parámetro, así cada servicio se identifica distinto en los logs de RabbitMQ
(`ServidorEstadisticas` usa `"edison-estadisticas"`).
