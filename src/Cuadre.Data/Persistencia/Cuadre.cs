using Cuadre.Core;

namespace Cuadre.Data.Persistencia;

public class Cuadre
{
    public int Id { get; set; }
    public int SesionCajaId { get; set; }
    public string? Caja { get; set; }
    public string NumeroCuadre { get; set; } = string.Empty;
    public DateTime FechaCierre { get; set; }
    public decimal VentaBrutaLineas { get; set; }
    public decimal EfectivoNeto { get; set; }
    public decimal Tarjetas { get; set; }
    public decimal Transferencias { get; set; }
    public decimal Credito { get; set; }
    public decimal Otros { get; set; }
    public decimal EfectivoEsperado { get; set; }
    public decimal EfectivoContado { get; set; }
    public decimal Diferencia => Moneda.Redondear(EfectivoContado - EfectivoEsperado);
    public TipoDiferencia TipoDiferencia { get; set; }
    public string? Observaciones { get; set; }
    public string EntregadoPor { get; set; } = string.Empty;
    public string RecibidoPor { get; set; } = string.Empty;
    public EstadoCuadre Estado { get; set; } = EstadoCuadre.Pendiente;
    public DateTime? FechaAprobacion { get; set; }
    public string? AprobadoPor { get; set; }
}

