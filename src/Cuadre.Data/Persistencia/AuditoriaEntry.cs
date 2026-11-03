namespace Cuadre.Data.Persistencia;

public class AuditoriaEntry
{
    public int Id { get; set; }
    public string Accion { get; set; } = string.Empty;
    public string Entidad { get; set; } = string.Empty;
    public string? EntidadId { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public DateTime FechaHora { get; set; }
    public string? Detalle { get; set; }
}
