using Cuadre.Core;

namespace Cuadre.Data.Persistencia;

public class DenominacionFondo
{
    public int Id { get; set; }
    public int SesionCajaId { get; set; }
    public decimal ValorDenominacion { get; set; }
    public int Cantidad { get; set; }
    public decimal Importe => Moneda.Redondear(ValorDenominacion * Cantidad);
}

