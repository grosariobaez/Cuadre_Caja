using Cuadre.Core;

namespace Cuadre.Data.Persistencia;

public class MovimientoCaja
{
    public int Id { get; set; }
    public int SesionCajaId { get; set; }
    public TipoMovimiento Tipo { get; set; }
    public decimal Importe { get; set; }
    public string Concepto { get; set; } = string.Empty;
    public string Usuario { get; set; } = string.Empty;
    public DateTime FechaHora { get; set; }
    public string? AutorizadoPor { get; set; }
}

