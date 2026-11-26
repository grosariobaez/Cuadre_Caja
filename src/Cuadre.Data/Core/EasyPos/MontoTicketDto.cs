namespace Cuadre.Core.EasyPos;

public record MontoTicketDto : IConCaja
{
    public string? Caja { get; init; }
    public string? Usuario { get; init; }
    public DateTime Fecha { get; init; }
    public string? Ticket { get; init; }
    public decimal Total { get; init; }
}
