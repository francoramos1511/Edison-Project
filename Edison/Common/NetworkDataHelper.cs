using System.Net.Sockets;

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
}