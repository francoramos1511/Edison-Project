using System.Net.Sockets;
using System.Text;

namespace Common;

public class NetworkDataHelper
{
    private readonly Socket _socket;
    
    public NetworkDataHelper(Socket socket)
    {
        _socket = socket;
    }

    public byte[] RecibirMensaje(int largo)
    {
        byte[] buffer = new byte[largo];
        int desplazamiento = 0;

        while (desplazamiento < largo)
        {
            int recibidos = _socket.Receive(buffer, desplazamiento, largo - desplazamiento, SocketFlags.None);
            if (recibidos == 0)
                throw new SocketException();
            
            desplazamiento += recibidos;
        }
        
        return buffer;
    }
    
    public void EnviarMensaje(byte[] buffer)
    {
        int largo = buffer.Length;
        int desplazamiento = 0;

        while (desplazamiento < largo)
        {
            int recibidos = _socket.Send(buffer, desplazamiento, largo - desplazamiento, SocketFlags.None);
            if (recibidos == 0)
                throw new SocketException();
            
            desplazamiento += recibidos;
        }
    }

    public void Desconectar()
    {
        _socket.Shutdown(SocketShutdown.Both);
        _socket.Close();
    }

    public void EnviarComando(Comando comando, byte[] datos)
    {
        byte[] bufferComando = Encoding.UTF8.GetBytes(((int)comando).ToString("D2"));
        byte[] bufferLargoDatos = BitConverter.GetBytes(datos.Length);

        EnviarMensaje(bufferComando);
        EnviarMensaje(bufferLargoDatos);
        if (datos.Length > 0)
            EnviarMensaje(datos);
    }

    public void EnviarRespuesta(CodigoResultado codigo, byte[]? datos = null)
    {
        datos ??= Array.Empty<byte>();
        byte[] bufferCodigo = BitConverter.GetBytes((int)codigo);
        byte[] bufferLargoDatos = BitConverter.GetBytes(datos.Length);

        EnviarMensaje(bufferCodigo);
        EnviarMensaje(bufferLargoDatos);
        if (datos.Length > 0)
            EnviarMensaje(datos);
    }

    public (CodigoResultado codigo, byte[] datos) RecibirRespuesta()
    {
        byte[] bufferCodigo = RecibirMensaje(sizeof(int));
        CodigoResultado codigo = (CodigoResultado)BitConverter.ToInt32(bufferCodigo);

        byte[] bufferLargoDatos = RecibirMensaje(sizeof(int));
        int largoDatos = BitConverter.ToInt32(bufferLargoDatos);
        byte[] datos = largoDatos > 0 ? RecibirMensaje(largoDatos) : Array.Empty<byte>();

        return (codigo, datos);
    }
}