using Cuadre.Core;
using Cuadre.Core.EasyPos;
using Cuadre.Core.Reconciliacion;

namespace Cuadre.Data;

public sealed class ReconciliacionService : IReconciliacionService
{
    private readonly IEasyPosReadOnlyRepository _repo;

    public ReconciliacionService(IEasyPosReadOnlyRepository repo)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
    }

    public ReconciliacionTicket ReconciliarTicket(string caja, DateTime fecha, string ticket, string? idCompania)
    {
        var inicio = fecha.Date;
        var fin = inicio.AddDays(1);

        var lineas = _repo.ObtenerLineasTicket(idCompania, inicio, fin)
            .Where(l => string.Equals(l.Caja, caja, StringComparison.OrdinalIgnoreCase)
                     && string.Equals(l.Ticket, ticket, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var montos = _repo.ObtenerMontosTicket(idCompania, inicio, fin)
            .Where(m => string.Equals(m.Caja, caja, StringComparison.OrdinalIgnoreCase)
                     && string.Equals(m.Ticket, ticket, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var formas = _repo.ObtenerFormasPago(idCompania, inicio, fin)
            .Where(f => string.Equals(f.Caja, caja, StringComparison.OrdinalIgnoreCase)
                     && string.Equals(f.Ticket, ticket, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var tarjetas = _repo.ObtenerDesgloseTarjeta(idCompania, inicio, fin)
            .Where(t => string.Equals(t.Caja, caja, StringComparison.OrdinalIgnoreCase)
                     && string.Equals(t.Ticket, ticket, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var transferencias = _repo.ObtenerDesgloseTransferencia(idCompania, inicio, fin)
            .Where(t => string.Equals(t.Caja, caja, StringComparison.OrdinalIgnoreCase)
                     && string.Equals(t.Ticket, ticket, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return ConstruirTicket(caja, fecha, ticket, idCompania, lineas, montos, formas, tarjetas, transferencias);
    }

    public ReconciliacionDiaria ReconciliarDia(string? idCompania, DateTime inicio, DateTime fin, string? caja = null, string? turno = null)
    {
        var lineas = FiltrarCaja(_repo.ObtenerLineasTicket(idCompania, inicio, fin), caja);
        var montos = FiltrarCaja(_repo.ObtenerMontosTicket(idCompania, inicio, fin), caja);
        var formas = FiltrarCaja(_repo.ObtenerFormasPago(idCompania, inicio, fin), caja);
        var tarjetas = FiltrarCaja(_repo.ObtenerDesgloseTarjeta(idCompania, inicio, fin), caja);
        var transferencias = FiltrarCaja(_repo.ObtenerDesgloseTransferencia(idCompania, inicio, fin), caja);

        var tickets = AgruparTickets(lineas, montos, formas, tarjetas, transferencias);

        var resumen = new List<ReconciliacionResumenMedio>();

        foreach (var grupo in formas.GroupBy(f => NormalizarForma(f.Forma)))
        {
            var medio = grupo.Key;
            var importe = grupo.Sum(f => Moneda.Redondear(f.Pagado - f.Devuelta));
            resumen.Add(new ReconciliacionResumenMedio
            {
                Medio = medio,
                Importe = importe,
                Cuentas = grupo.Count(),
            });
        }

        var ventaBrutaLineas = lineas.Sum(l => l.TotalLinea);
        var ventaRegistrada = montos.Sum(m => m.Total);
        var ventaNetaValidada = ventaRegistrada;

        var cuadrados = tickets.Count(t => t.Cuadrada);

        return new ReconciliacionDiaria
        {
            Empresa = idCompania,
            Fecha = inicio.Date,
            Caja = caja,
            Turno = turno,
            VentaBrutaLineas = Moneda.Redondear(ventaBrutaLineas),
            VentaNetaValidada = ventaNetaValidada,
            VentasAnuladasDevueltas = 0m,
            FormasPago = resumen,
            TotalTickets = tickets.Count,
            TicketsCuadrados = cuadrados,
            TicketsConDiferencia = tickets.Count - cuadrados,
            Tickets = tickets,
        };
    }

    private static IReadOnlyList<T> FiltrarCaja<T>(IReadOnlyList<T> lista, string? caja)
        where T : IConCaja
    {
        if (string.IsNullOrWhiteSpace(caja))
            return lista;

        return lista
            .Where(x => string.Equals(x.Caja, caja, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private static List<ReconciliacionTicket> AgruparTickets(
        IReadOnlyList<TicketLineaDto> lineas,
        IReadOnlyList<MontoTicketDto> montos,
        IReadOnlyList<FormaPagoTicketDto> formas,
        IReadOnlyList<DesgloseTarjetaDto> tarjetas,
        IReadOnlyList<DesgloseTransferenciaDto> transferencias)
    {
        var grupos = new Dictionary<(string Caja, string Ticket), GrupoTicket>();

        GrupoTicket? Agregar(string? caja, string? ticket, DateTime fecha, bool crear)
        {
            if (string.IsNullOrWhiteSpace(caja) || string.IsNullOrWhiteSpace(ticket))
                return null;

            var clave = (caja.ToUpperInvariant(), ticket.ToUpperInvariant());
            if (grupos.TryGetValue(clave, out var existente))
                return existente;

            if (!crear)
                return null;

            var grupo = new GrupoTicket(caja, ticket, fecha.Date);
            grupos[clave] = grupo;
            return grupo;
        }

        foreach (var x in lineas)
            Agregar(x.Caja, x.Ticket, x.Fecha, crear: true)?.Lineas.Add(x);
        foreach (var x in montos)
            Agregar(x.Caja, x.Ticket, x.Fecha, crear: true)?.Montos.Add(x);
        foreach (var x in formas)
            Agregar(x.Caja, x.Ticket, x.Fecha, crear: true)?.Formas.Add(x);
        foreach (var x in tarjetas)
            Agregar(x.Caja, x.Ticket, x.Fecha, crear: false)?.Tarjetas.Add(x);
        foreach (var x in transferencias)
            Agregar(x.Caja, x.Ticket, x.Fecha, crear: false)?.Transferencias.Add(x);

        var resultado = new List<ReconciliacionTicket>(grupos.Count);
        foreach (var g in grupos.Values)
        {
            var idComp = g.Formas.FirstOrDefault()?.IdCompania ?? g.Tarjetas.FirstOrDefault()?.IdCompania;
            resultado.Add(ConstruirTicket(g.Caja, g.TicketFecha, g.Ticket, idComp, g.Lineas, g.Montos, g.Formas, g.Tarjetas, g.Transferencias));
        }
        return resultado;
    }

    private sealed class GrupoTicket
    {
        public GrupoTicket(string caja, string ticket, DateTime fecha)
        {
            Caja = caja;
            Ticket = ticket;
            TicketFecha = fecha;
        }

        public string Caja { get; }
        public string Ticket { get; }
        public DateTime TicketFecha { get; }
        public List<TicketLineaDto> Lineas { get; } = new();
        public List<MontoTicketDto> Montos { get; } = new();
        public List<FormaPagoTicketDto> Formas { get; } = new();
        public List<DesgloseTarjetaDto> Tarjetas { get; } = new();
        public List<DesgloseTransferenciaDto> Transferencias { get; } = new();
    }

    private static ReconciliacionTicket ConstruirTicket(
        string caja, DateTime fecha, string ticket, string? idCompania,
        IReadOnlyList<TicketLineaDto> lineas,
        IReadOnlyList<MontoTicketDto> montos,
        IReadOnlyList<FormaPagoTicketDto> formas,
        IReadOnlyList<DesgloseTarjetaDto> tarjetas,
        IReadOnlyList<DesgloseTransferenciaDto> transferencias)
    {
        var causas = new List<CausaDiferencia>();

        var totalLineas = Moneda.Redondear(lineas.Sum(l => l.TotalLinea));
        var totalRegistrado = Moneda.Redondear(montos.Sum(m => m.Total));

        var totalPagadoBruto = Moneda.Redondear(formas.Where(f => !EsCredito(f)).Sum(f => f.Pagado));
        // La devolución solo aplica al efectivo (EFE). Nunca a tarjeta ni transferencia.
        var totalDevuelta = Moneda.Redondear(formas.Where(f => EsEfectivo(f) && !EsCredito(f)).Sum(f => f.Devuelta));
        var totalPagadoNeto = Moneda.Redondear(totalPagadoBruto - totalDevuelta);

        var efectivoNeto = Moneda.Redondear(formas.Where(f => EsEfectivo(f) && !EsCredito(f)).Sum(f => f.Pagado - f.Devuelta));
        var tarjetasImporte = Moneda.Redondear(formas.Where(f => EsTarjeta(f) && !EsCredito(f)).Sum(f => f.Pagado));
        var transferenciasImporte = Moneda.Redondear(formas.Where(f => EsTransferencia(f) && !EsCredito(f)).Sum(f => f.Pagado));
        var creditoImporte = Moneda.Redondear(formas.Where(f => EsCredito(f)).Sum(f => f.Pagado));
        var otrosImporte = Moneda.Redondear(formas.Where(f => !EsEfectivo(f) && !EsTarjeta(f) && !EsTransferencia(f) && !EsCredito(f)).Sum(f => f.Pagado));

        var diffVentas = Moneda.Redondear(totalRegistrado - totalLineas);
        var diffCobro = Moneda.Redondear(totalPagadoNeto - totalRegistrado);

        if (!Moneda.EsCero(diffVentas))
            causas.Add(new CausaDiferencia { Codigo = "VENTAS_VS_REGISTRADO", Descripcion = "Diferencia entre líneas de TICKET y total registrado en MONTOS_TICKET", Importe = diffVentas });

        if (!Moneda.EsCero(diffCobro))
            causas.Add(new CausaDiferencia { Codigo = "COBRO_VS_REGISTRADO", Descripcion = "El efectivo neto pagado no coincide con el total registrado", Importe = diffCobro });

        var cuadrada = Moneda.EsCero(diffVentas) && Moneda.EsCero(diffCobro) && !causas.Any(c => c.Codigo == "SIN_EXPLICACION");

        return new ReconciliacionTicket
        {
            Caja = caja,
            Usuario = montos.FirstOrDefault()?.Usuario ?? lineas.FirstOrDefault()?.Usuario ?? formas.FirstOrDefault()?.Usuario,
            Fecha = fecha,
            Ticket = ticket,
            IdCompania = idCompania,
            TotalLineas = totalLineas,
            TotalRegistrado = totalRegistrado,
            TotalPagadoBruto = totalPagadoBruto,
            TotalDevuelta = totalDevuelta,
            EfectivoNeto = efectivoNeto,
            Tarjetas = tarjetasImporte,
            Transferencias = transferenciasImporte,
            Credito = creditoImporte,
            Otros = otrosImporte,
            Causas = causas,
            Observacion = cuadrada ? "Ticket cuadrado" : "Ticket con diferencias sin explicar",
        };
    }

    private static bool EsEfectivo(FormaPagoTicketDto f) => string.Equals(f.Forma, "EFE", StringComparison.OrdinalIgnoreCase);
    private static bool EsTarjeta(FormaPagoTicketDto f) => string.Equals(f.Forma, "TAR", StringComparison.OrdinalIgnoreCase);
    private static bool EsTransferencia(FormaPagoTicketDto f) => string.Equals(f.Forma, "TRA", StringComparison.OrdinalIgnoreCase) ||
                                                                 string.Equals(f.Forma, "TRF", StringComparison.OrdinalIgnoreCase) ||
                                                                 string.Equals(f.Forma, "TDE", StringComparison.OrdinalIgnoreCase);
    private static bool EsCredito(FormaPagoTicketDto f) => f.Credito == true || string.Equals(f.Forma, "CRE", StringComparison.OrdinalIgnoreCase);

    private static MedioPago NormalizarForma(string? forma) => forma switch
    {
        var f when string.Equals(f, "EFE", StringComparison.OrdinalIgnoreCase) => MedioPago.Efectivo,
        var f when string.Equals(f, "TAR", StringComparison.OrdinalIgnoreCase) => MedioPago.Tarjeta,
        var f when string.Equals(f, "CRE", StringComparison.OrdinalIgnoreCase) => MedioPago.Credito,
        var f when string.Equals(f, "TRA", StringComparison.OrdinalIgnoreCase) => MedioPago.Transferencia,
        var f when string.Equals(f, "TRF", StringComparison.OrdinalIgnoreCase) => MedioPago.Transferencia,
        var f when string.Equals(f, "TDE", StringComparison.OrdinalIgnoreCase) => MedioPago.Transferencia,
        _ => MedioPago.Otro,
    };
}
