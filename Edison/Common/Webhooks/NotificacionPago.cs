using System.Security.Cryptography;
using System.Text;

namespace Common.Webhooks;

public record NotificacionPago(int IdPago, int IdReserva, decimal Monto, DateTime Fecha);

public static class FirmaWebhook
{
    public const string Header = "X-Firma";

    public static string Calcular(string cuerpo, string secreto)
    {
        return Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secreto), Encoding.UTF8.GetBytes(cuerpo)));
    }
}