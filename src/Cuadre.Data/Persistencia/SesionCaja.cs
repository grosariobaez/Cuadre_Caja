using Cuadre.Core;

namespace Cuadre.Data.Persistencia;

public enum EstadoSesion { Abierta, Cerrada }

public class SesionCaja
{
    public int Id { get; set; }
    public string Empresa { get; set; } = string.Empty;
    public DateTime FechaOperativa { get; set; }
    public string Turno { get; set; } = string.Empty;
    public string Caja { get; set; } = string.Empty;
    public string Cajera { get; set; } = string.Empty;
    public string Supervisor { get; set; } = string.Empty;
    public DateTime FechaApertura { get; set; }
    public decimal TotalFondo { get; set; }
    public EstadoSesion Estado { get; set; } = EstadoSesion.Abierta;
    public string? UsuarioId { get; set; }
}

