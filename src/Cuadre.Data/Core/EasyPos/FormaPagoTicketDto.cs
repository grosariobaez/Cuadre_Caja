namespace Cuadre.Core.EasyPos;

public record FormaPagoTicketDto : IConCaja
{
    public string? Caja { get; init; }
    public string? Usuario { get; init; }
    public DateTime Fecha { get; init; }
    public string? Ticket { get; init; }
    public string? Forma { get; init; }
    public decimal Pagado { get; init; }
    public decimal Devuelta { get; init; }
    public string? IdCompania { get; init; }
    public bool? Credito { get; init; }
}
