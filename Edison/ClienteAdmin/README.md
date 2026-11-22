# ClienteAdmin

Consola administrativa para el personal de EDISON: consume el contrato gRPC de `ServidorEstadisticas`
(`Protos/estadisticas.proto`) para ver estadísticas comerciales, tanto en vivo (CA1) como con filtros (CA2).

## Menú

- **1. Ver estadísticas en vivo de un modelo** (CA1) — pide un modelo y abre el stream
  `ObtenerEstadisticasModelo`. Muestra primero el estado actual y después cada actualización que llega en
  tiempo real (sin volver a consultar), hasta que el usuario presiona Enter.
- **2. Ver estadísticas generales** (CA2) — pide dos filtros opcionales (texto que contenga el modelo,
  mínimo de ventas acreditadas; vacío = sin filtro) y llama a `ObtenerEstadisticasGenerales`, trayendo el
  ranking de modelos y los totales (recalculados sobre el subconjunto filtrado si se filtró algo).
- **3. Salir**.

## Cancelación del stream (CA1)

El stream de CA1 no se cierra solo (es "en vivo" para siempre), así que hay que poder volver al menú sin
matar el proceso. Se usa un `CancellationTokenSource` por consulta: una tarea en background queda esperando
un `Console.ReadLine()` y, cuando el usuario presiona Enter, cancela el token. Ese mismo token se pasa tanto
a la llamada gRPC como a `ReadAllAsync`, así que la cancelación viaja hasta el servidor (que la recibe como
`context.CancellationToken` y dispara el `finally`/`Desuscribirse` que ya tenía `EstadisticasGrpcService`,
liberando el canal del lado del servidor). Del lado del cliente, esa cancelación se manifiesta como
`RpcException` con `StatusCode.Cancelled`, y se atrapa puntualmente para volver al menú sin mostrar error.
Cualquier otro `RpcException` (por ejemplo el servidor caído) se atrapa aparte y se muestra como mensaje,
tanto en CA1 como en CA2, para que un fallo de comunicación nunca tire abajo la consola.

## Configuración

`appsettings.json` (variable de entorno la pisa, mismo mecanismo que el resto del sistema):

| Variable | Uso |
|---|---|
| `EstadisticasGrpcUrl` | URL del servidor gRPC de `ServidorEstadisticas` (local: `http://localhost:5002`; en Docker Compose: `http://estadisticas:5002`, por el nombre del servicio en la red interna) |

## Decisiones de diseño

- **Contrato compartido sin acoplar proyectos**: en vez de agregar una referencia de proyecto a
  `ServidorEstadisticas` (que traería de rebote todas sus dependencias, incluyendo RabbitMQ y el acceso a
  MySQL), `ClienteAdmin.csproj` referencia el mismo `.proto` por ruta relativa
  (`<Protobuf Include="..\ServidorEstadisticas\Protos\estadisticas.proto" GrpcServices="Client" />`), así el
  contrato tiene una única fuente de verdad pero el código generado del lado del cliente es independiente.
  Como contrapartida, en la imagen Docker (`Dockerfile.admin`) hay que copiar ese `.proto` explícitamente,
  porque el contexto de build no tiene la estructura de carpetas del repo local.
- **`ConfiguracionExtensions` duplicado, no compartido**: existe la misma extensión `LeerObligatoria` en
  `Mensajeria`, pero traerla como referencia metería `RabbitMQ.Client` en un proyecto que no publica ni
  consume eventos. Se optó por una copia local chica en vez de esa dependencia transitiva innecesaria.
