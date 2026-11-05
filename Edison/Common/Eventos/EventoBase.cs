namespace Common.Eventos;

public abstract record EventoBase
{
    public Guid EventoId { get; init; } = Guid.NewGuid();
    public DateTime Fecha { get; init; } = DateTime.UtcNow;
}
