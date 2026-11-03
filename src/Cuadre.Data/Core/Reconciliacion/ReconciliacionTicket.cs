namespace Cuadre.Core.Reconciliacion;

public record CausaDiferencia
{
    public string Codigo { get; init; } = string.Empty;
    public string Descripcion { get; init; } = string.Empty;
    public decimal Importe { get; init; }
}

public record ReconciliacionTicket
{
    public string? Caja { get; init; }
    public string? Usuario { get; init; }
    public DateTime Fecha { get; init; }
    public string? Ticket { get; init; }
    public string? IdCompania { get; init; }
    public decimal TotalLineas { get; init; }
    public decimal TotalRegistrado { get; init; }
    public decimal DiferenciaVentas => Moneda.Redondear(TotalRegistrado - TotalLineas);
    public decimal TotalPagadoBruto { get; init; }
    public decimal TotalDevuelta { get; init; }
    public decimal TotalPagadoNeto => Moneda.Redondear(TotalPagadoBruto - TotalDevuelta);
    public decimal EfectivoNeto { get; init; }
    public decimal Tarjetas { get; init; }
    public decimal Transferencias { get; init; }
    public decimal Credito { get; init; }
    public decimal Otros { get; init; }
    public decimal DiferenciaCobro => Moneda.Redondear(TotalPagadoNeto - TotalRegistrado);
    public bool Cuadrada => Moneda.EsCero(DiferenciaVentas) && Moneda.EsCero(DiferenciaCobro) && Causas.All(c => c.Codigo != "SIN_EXPLICACION");
    public IReadOnlyList<CausaDiferencia> Causas { get; init; } = Array.Empty<CausaDiferencia>();
    public string? Observacion { get; init; }
}

public record ReconciliacionResumenMedio { public MedioPago Medio { get; init; } public decimal Importe { get; init; } public int Cuentas { get; init; } }

public record ReconciliacionDiaria
{
    public string? Empresa { get; init; } public DateTime Fecha { get; init; } public string? Caja { get; init; } public string? Turno { get; init; } public string? Cajera { get; init; }
    public decimal VentaBrutaLineas { get; init; } public decimal Descuentos { get; init; } public decimal VentaNetaValidada { get; init; } public decimal VentasAnuladasDevueltas { get; init; }
    public IReadOnlyList<ReconciliacionResumenMedio> FormasPago { get; init; } = Array.Empty<ReconciliacionResumenMedio>();
    public decimal EfectivoNeto => FormasPago.FirstOrDefault(f => f.Medio == MedioPago.Efectivo)?.Importe ?? 0m;
    public decimal Tarjetas => FormasPago.FirstOrDefault(f => f.Medio == MedioPago.Tarjeta)?.Importe ?? 0m;
    public decimal Transferencias => FormasPago.FirstOrDefault(f => f.Medio == MedioPago.Transferencia)?.Importe ?? 0m;
    public decimal Credito => FormasPago.FirstOrDefault(f => f.Medio == MedioPago.Credito)?.Importe ?? 0m;
    public decimal Otros => FormasPago.FirstOrDefault(f => f.Medio == MedioPago.Otro)?.Importe ?? 0m;
    public int TotalTickets { get; init; } public int TicketsCuadrados { get; init; } public int TicketsConDiferencia { get; init; }
    public IReadOnlyList<ReconciliacionTicket> Tickets { get; init; } = Array.Empty<ReconciliacionTicket>();
}
