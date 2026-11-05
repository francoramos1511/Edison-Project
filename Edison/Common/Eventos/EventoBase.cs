namespace Common.Eventos;

// Datos que llevan todos los eventos que se publican en RabbitMQ.
// EventoId identifica cada evento en forma única: si un consumidor recibe dos veces
// el mismo EventoId (por ejemplo, después de un reintento), sabe que es un duplicado.
public abstract record EventoBase
{
    public Guid EventoId { get; init; } = Guid.NewGuid();
    public DateTime Fecha { get; init; } = DateTime.UtcNow;
}
