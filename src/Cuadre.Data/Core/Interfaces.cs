using Cuadre.Core.EasyPos;
using Cuadre.Core.Reconciliacion;

namespace Cuadre.Core;

public interface IEasyPosReadOnlyRepository
{
    IReadOnlyList<TicketLineaDto> ObtenerLineasTicket(string? idCompania, DateTime inicio, DateTime fin);
    IReadOnlyList<MontoTicketDto> ObtenerMontosTicket(string? idCompania, DateTime inicio, DateTime fin);
    IReadOnlyList<FormaPagoTicketDto> ObtenerFormasPago(string? idCompania, DateTime inicio, DateTime fin);
    IReadOnlyList<DesgloseTarjetaDto> ObtenerDesgloseTarjeta(string? idCompania, DateTime inicio, DateTime fin);
    IReadOnlyList<DesgloseTransferenciaDto> ObtenerDesgloseTransferencia(string? idCompania, DateTime inicio, DateTime fin);
    bool TablaExiste(string nombreTabla);
}

public interface IReconciliacionService
{
    ReconciliacionTicket ReconciliarTicket(string caja, DateTime fecha, string ticket, string? idCompania);
    ReconciliacionDiaria ReconciliarDia(string? idCompania, DateTime inicio, DateTime fin, string? caja = null, string? turno = null);
}
