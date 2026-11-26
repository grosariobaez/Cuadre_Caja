namespace Cuadre.Core.EasyPos;

public record DesgloseTarjetaDto : IConCaja
{
    public string? Caja { get; init; }
    public string? Usuario { get; init; }
    public DateTime Fecha { get; init; }
    public string? Ticket { get; init; }
    public string? IdTrn1 { get; init; }
    public string? IdTrn2 { get; init; }
    public string? IdTrn3 { get; init; }
    public decimal Monto1 { get; init; }
    public decimal Monto2 { get; init; }
    public decimal Monto3 { get; init; }
    public decimal PagadoTc { get; init; }
    public decimal DevueltaEfectivo { get; init; }
    public string? IdCompania { get; init; }
}
