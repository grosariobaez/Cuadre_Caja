namespace Cuadre.Core.EasyPos;

public record DesgloseTransferenciaDto : IConCaja
{
    public string? Caja { get; init; }
    public string? Usuario { get; init; }
    public DateTime Fecha { get; init; }
    public string? Ticket { get; init; }
    public decimal Monto { get; init; }
    public string? Banco { get; init; }
    public string? AutorizadoPor { get; init; }
}
