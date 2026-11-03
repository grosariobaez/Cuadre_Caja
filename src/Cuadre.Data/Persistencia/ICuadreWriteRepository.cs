using Cuadre.Core;

namespace Cuadre.Data.Persistencia;

public interface ICuadreWriteRepository
{
    int AbrirSesion(SesionCaja sesion, IReadOnlyList<DenominacionFondo> denominaciones);
    void RegistrarMovimiento(MovimientoCaja movimiento);
    int GuardarCuadre(Cuadre cuadre);
    Cuadre? ObtenerCuadre(int id);
    IReadOnlyList<Cuadre> ObtenerCuadresPendientes();
    IReadOnlyList<Cuadre> ObtenerCuadresAprobados(DateTime inicio, DateTime fin, string? caja = null);
    void AprobarCuadre(int cuadreId, string aprobadoPor, DateTime fecha);
    void RechazarCuadre(int cuadreId, string aprobadoPor, string motivo);
    bool SesionAbiertaParaCajaTurno(string caja, string turno, DateTime fecha);
    SesionCaja? ObtenerSesionAbierta(string caja, string turno, DateTime fecha);
    IReadOnlyList<DenominacionFondo> ObtenerDenominacionesSesion(int sesionId);
    IReadOnlyList<MovimientoCaja> ObtenerMovimientosSesion(int sesionId);
    void Auditar(string accion, string entidad, string? entidadId, string usuario, string? detalle);
    IReadOnlyList<AuditoriaEntry> ObtenerAuditoria(DateTime inicio, DateTime fin);
}
