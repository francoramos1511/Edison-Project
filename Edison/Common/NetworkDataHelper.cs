using System.Net.Sockets;
using System.Text;

namespace Common;

public class NetworkDataHelper
{
    private readonly TcpClient _cliente;
    private readonly NetworkStream _stream;

    public NetworkDataHelper(TcpClient cliente)
    {
        _cliente = cliente;
        _stream = cliente.GetStream();
    }

    public async Task<byte[]> RecibirMensajeAsync(int largo)
    {
        byte[] buffer = new byte[largo];
        int desplazamiento = 0;

        while (desplazamiento < largo)
        {
            int recibidos = await _stream.ReadAsync(buffer, desplazamiento, largo - desplazamiento);
            if (recibidos == 0)
                throw new SocketException();

            desplazamiento += recibidos;
        }

        return buffer;
    }

    public async Task EnviarMensajeAsync(byte[] buffer)
    {
        await _stream.WriteAsync(buffer, 0, buffer.Length);
    }

    public void Desconectar()
    {
        _stream.Close();
        _cliente.Close();
    }

    public async Task EnviarComandoAsync(Comando comando, byte[] datos)
    {
        byte[] bufferComando = Encoding.UTF8.GetBytes(((int)comando).ToString("D2"));
        byte[] bufferLargoDatos = BitConverter.GetBytes(datos.Length);

        await EnviarMensajeAsync(bufferComando);
        await EnviarMensajeAsync(bufferLargoDatos);
        if (datos.Length > 0)
            await EnviarMensajeAsync(datos);
    }

    public async Task EnviarRespuestaAsync(CodigoResultado codigo, byte[]? datos = null)
    {
        datos ??= Array.Empty<byte>();
        byte[] bufferCodigo = BitConverter.GetBytes((int)codigo);
        byte[] bufferLargoDatos = BitConverter.GetBytes(datos.Length);

        await EnviarMensajeAsync(bufferCodigo);
        await EnviarMensajeAsync(bufferLargoDatos);
        if (datos.Length > 0)
            await EnviarMensajeAsync(datos);
    }

    public async Task<(CodigoResultado codigo, byte[] datos)> RecibirRespuestaAsync()
    {
        byte[] bufferCodigo = await RecibirMensajeAsync(sizeof(int));
        CodigoResultado codigo = (CodigoResultado)BitConverter.ToInt32(bufferCodigo);

        byte[] bufferLargoDatos = await RecibirMensajeAsync(sizeof(int));
        int largoDatos = BitConverter.ToInt32(bufferLargoDatos);
        byte[] datos = largoDatos > 0 ? await RecibirMensajeAsync(largoDatos) : Array.Empty<byte>();

        return (codigo, datos);
    }
}
