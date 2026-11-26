namespace Cuadre.Core.EasyPos;

public record TicketLineaDto : IConCaja
{
    public string? Usuario { get; init; }
    public string? Caja { get; init; }
    public DateTime Fecha { get; init; }
    public string? Ticket { get; init; }
    public decimal Cantidad { get; init; }
    public decimal Precio { get; init; }
    public decimal TotalLinea => Moneda.Redondear(Cantidad * Precio);
}
