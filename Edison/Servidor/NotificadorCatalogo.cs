using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text.Json;
using Common.Eventos;

namespace Servidor;

public class NotificadorCatalogo
{
    private static readonly JsonSerializerOptions opcionesJson = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    private readonly ConcurrentDictionary<Guid, WebSocket> clientes = new();
    private readonly SemaphoreSlim lockEnvio = new(1, 1);

    public async Task AtenderAsync(WebSocket socket, CancellationToken token)
    {
        Guid id = Guid.NewGuid();
        clientes[id] = socket;
        try
        {
            byte[] buffer = new byte[1024];
            while ((await socket.ReceiveAsync(buffer, token)).MessageType != WebSocketMessageType.Close)
            {
            }

            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
        }
        catch (Exception e) when (e is WebSocketException or OperationCanceledException)
        {
        }
        finally
        {
            clientes.TryRemove(id, out _);
        }
    }

    public async Task PublicarAsync(VehiculoModificado vehiculo)
    {
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(vehiculo, opcionesJson);

        await lockEnvio.WaitAsync();
        try
        {
            foreach (WebSocket socket in clientes.Values)
            {
                try
                {
                    await socket.SendAsync(json, WebSocketMessageType.Text, true, CancellationToken.None);
                }
                catch (Exception e) when (e is WebSocketException or ObjectDisposedException)
                {
                }
            }
        }
        finally
        {
            lockEnvio.Release();
        }
    }
}