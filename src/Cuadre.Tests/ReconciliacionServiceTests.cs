using Cuadre.Core;
using Cuadre.Core.EasyPos;
using Cuadre.Core.Reconciliacion;
using Cuadre.Data;

namespace Cuadre.Tests;

public sealed class FakeEasyPosRepository : IEasyPosReadOnlyRepository
{
    private readonly List<TicketLineaDto> _lineas = new();
    private readonly List<MontoTicketDto> _montos = new();
    private readonly List<FormaPagoTicketDto> _formas = new();
    private readonly List<DesgloseTarjetaDto> _tarjetas = new();
    private readonly List<DesgloseTransferenciaDto> _transferencias = new();

    public void AgregarLinea(TicketLineaDto dto) => _lineas.Add(dto);
    public void AgregarMonto(MontoTicketDto dto) => _montos.Add(dto);
    public void AgregarForma(FormaPagoTicketDto dto) => _formas.Add(dto);
    public void AgregarTarjeta(DesgloseTarjetaDto dto) => _tarjetas.Add(dto);
    public void AgregarTransferencia(DesgloseTransferenciaDto dto) => _transferencias.Add(dto);

    private static bool EnRango(DateTime fecha, DateTime inicio, DateTime fin) =>
        fecha >= inicio && fecha < fin;

    public IReadOnlyList<TicketLineaDto> ObtenerLineasTicket(string? idCompania, DateTime inicio, DateTime fin) =>
        _lineas.Where(l => EnRango(l.Fecha, inicio, fin) && (idCompania == null || true)).ToList();

    public IReadOnlyList<MontoTicketDto> ObtenerMontosTicket(string? idCompania, DateTime inicio, DateTime fin) =>
        _montos.Where(m => EnRango(m.Fecha, inicio, fin)).ToList();

    public IReadOnlyList<FormaPagoTicketDto> ObtenerFormasPago(string? idCompania, DateTime inicio, DateTime fin) =>
        _formas.Where(f => EnRango(f.Fecha, inicio, fin) && (idCompania == null || f.IdCompania == idCompania)).ToList();

    public IReadOnlyList<DesgloseTarjetaDto> ObtenerDesgloseTarjeta(string? idCompania, DateTime inicio, DateTime fin) =>
        _tarjetas.Where(t => EnRango(t.Fecha, inicio, fin) && (idCompania == null || t.IdCompania == idCompania)).ToList();

    public IReadOnlyList<DesgloseTransferenciaDto> ObtenerDesgloseTransferencia(string? idCompania, DateTime inicio, DateTime fin) =>
        _transferencias.Where(t => EnRango(t.Fecha, inicio, fin)).ToList();

    public bool TablaExiste(string nombreTabla) => true;
}

public static class DatosPrueba
{
    public static readonly DateTime Fecha = new DateTime(2026, 1, 15, 10, 30, 0);

    public static TicketLineaDto Linea(string caja, string ticket, decimal cantidad, decimal precio, string? usuario = "CAJERA_01") =>
        new() { Usuario = usuario, Caja = caja, Fecha = Fecha, Ticket = ticket, Cantidad = cantidad, Precio = precio };

    public static MontoTicketDto Monto(string caja, string ticket, decimal total, decimal descuento = 0, string? usuario = "CAJERA_01") =>
        new() { Caja = caja, Usuario = usuario, Fecha = Fecha, Ticket = ticket, Total = total, Descuento = descuento };

    public static FormaPagoTicketDto Forma(string caja, string ticket, string forma, decimal pagado, decimal devuelta = 0, bool? credito = null, string? idCompania = "EMP_1") =>
        new() { Caja = caja, Usuario = "CAJERA_01", Fecha = Fecha, Ticket = ticket, Forma = forma, Pagado = pagado, Devuelta = devuelta, IdCompania = idCompania, Credito = credito };
}

public class ReconciliacionServiceTests
{
    private ReconciliacionService Servicio(FakeEasyPosRepository repo) => new(repo);

    [Fact]
    public void Ticket_efectivo_cuadrado()
    {
        var repo = new FakeEasyPosRepository();
        repo.AgregarLinea(DatosPrueba.Linea("C1", "T1", 1, 100m));
        repo.AgregarMonto(DatosPrueba.Monto("C1", "T1", 100m));
        repo.AgregarForma(DatosPrueba.Forma("C1", "T1", "EFE", 100m));

        var r = Servicio(repo).ReconciliarTicket("C1", DatosPrueba.Fecha, "T1", "EMP_1");

        Assert.True(r.Cuadrada);
        Assert.Equal(100m, r.TotalLineas);
        Assert.Equal(100m, r.TotalRegistrado);
        Assert.Equal(100m, r.EfectivoNeto);
        Assert.Equal(0m, r.Tarjetas);
        Assert.Equal(0m, r.DiferenciaCobro);
        Assert.Empty(r.Causas);
    }

    [Fact]
    public void Ticket_tarjeta_cuadrado()
    {
        var repo = new FakeEasyPosRepository();
        repo.AgregarLinea(DatosPrueba.Linea("C1", "T2", 1, 250m));
        repo.AgregarMonto(DatosPrueba.Monto("C1", "T2", 250m));
        repo.AgregarForma(DatosPrueba.Forma("C1", "T2", "TAR", 250m));

        var r = Servicio(repo).ReconciliarTicket("C1", DatosPrueba.Fecha, "T2", "EMP_1");

        Assert.True(r.Cuadrada);
        Assert.Equal(250m, r.Tarjetas);
        Assert.Equal(0m, r.EfectivoNeto);
        Assert.Empty(r.Causas);
    }

    [Fact]
    public void Ticket_transferencia_cuadrado()
    {
        var repo = new FakeEasyPosRepository();
        repo.AgregarLinea(DatosPrueba.Linea("C1", "T3", 1, 500m));
        repo.AgregarMonto(DatosPrueba.Monto("C1", "T3", 500m));
        repo.AgregarForma(DatosPrueba.Forma("C1", "T3", "TRA", 500m));

        var r = Servicio(repo).ReconciliarTicket("C1", DatosPrueba.Fecha, "T3", "EMP_1");

        Assert.True(r.Cuadrada);
        Assert.Equal(500m, r.Transferencias);
        Assert.Empty(r.Causas);
    }

    [Fact]
    public void Ticket_pagos_mixtos_cuadrado()
    {
        var repo = new FakeEasyPosRepository();
        repo.AgregarLinea(DatosPrueba.Linea("C1", "T4", 1, 100m));
        repo.AgregarMonto(DatosPrueba.Monto("C1", "T4", 100m));
        repo.AgregarForma(DatosPrueba.Forma("C1", "T4", "EFE", 60m));
        repo.AgregarForma(DatosPrueba.Forma("C1", "T4", "TAR", 40m));

        var r = Servicio(repo).ReconciliarTicket("C1", DatosPrueba.Fecha, "T4", "EMP_1");

        Assert.True(r.Cuadrada);
        Assert.Equal(60m, r.EfectivoNeto);
        Assert.Equal(40m, r.Tarjetas);
        Assert.Empty(r.Causas);
    }

    [Fact]
    public void Ticket_con_vuelta_efectivo_cuadrado()
    {
        var repo = new FakeEasyPosRepository();
        repo.AgregarLinea(DatosPrueba.Linea("C1", "T5", 1, 100m));
        repo.AgregarMonto(DatosPrueba.Monto("C1", "T5", 100m));
        repo.AgregarForma(DatosPrueba.Forma("C1", "T5", "EFE", 110m, devuelta: 10m));

        var r = Servicio(repo).ReconciliarTicket("C1", DatosPrueba.Fecha, "T5", "EMP_1");

        Assert.True(r.Cuadrada);
        Assert.Equal(100m, r.EfectivoNeto); // 110 pagado - 10 devuelta
        Assert.Equal(110m, r.TotalPagadoBruto);
        Assert.Equal(10m, r.TotalDevuelta);
        Assert.Empty(r.Causas);
    }

    [Fact]
    public void Ticket_pago_mixtos_devuelta_solo_en_efectivo_cuadrado()
    {
        var repo = new FakeEasyPosRepository();
        repo.AgregarLinea(DatosPrueba.Linea("C1", "T10", 1, 200m));
        repo.AgregarMonto(DatosPrueba.Monto("C1", "T10", 200m));
        // Efectivo con devolución, tarjeta sin devolución. Neto total = 150 + 50 = 200.
        repo.AgregarForma(DatosPrueba.Forma("C1", "T10", "EFE", 160m, devuelta: 10m));
        repo.AgregarForma(DatosPrueba.Forma("C1", "T10", "TAR", 50m));

        var r = Servicio(repo).ReconciliarTicket("C1", DatosPrueba.Fecha, "T10", "EMP_1");

        Assert.True(r.Cuadrada);
        Assert.Equal(150m, r.EfectivoNeto); // 160 pagado - 10 devuelta
        Assert.Equal(50m, r.Tarjetas);
        Assert.Equal(210m, r.TotalPagadoBruto); // 160 + 50
        Assert.Equal(10m, r.TotalDevuelta); // solo del efectivo
        Assert.Empty(r.Causas);
    }

    [Fact]
    public void Ticket_pago_mixtos_transferencia_sin_devuelta_cuadrado()
    {
        var repo = new FakeEasyPosRepository();
        repo.AgregarLinea(DatosPrueba.Linea("C1", "T11", 1, 200m));
        repo.AgregarMonto(DatosPrueba.Monto("C1", "T11", 200m));
        repo.AgregarForma(DatosPrueba.Forma("C1", "T11", "EFE", 100m));
        repo.AgregarForma(DatosPrueba.Forma("C1", "T11", "TRA", 100m));

        var r = Servicio(repo).ReconciliarTicket("C1", DatosPrueba.Fecha, "T11", "EMP_1");

        Assert.True(r.Cuadrada);
        Assert.Equal(100m, r.EfectivoNeto);
        Assert.Equal(100m, r.Transferencias);
        Assert.Empty(r.Causas);
    }

    [Fact]
    public void Ticket_tarjeta_con_devuelta_no_resta_efectivo()
    {
        var repo = new FakeEasyPosRepository();
        repo.AgregarLinea(DatosPrueba.Linea("C1", "T12", 1, 90m));
        repo.AgregarMonto(DatosPrueba.Monto("C1", "T12", 90m));
        // Tarjeta con devolución (dato anómalo): la devolución no se resta del pagado neto.
        repo.AgregarForma(DatosPrueba.Forma("C1", "T12", "TAR", 100m, devuelta: 10m));

        var r = Servicio(repo).ReconciliarTicket("C1", DatosPrueba.Fecha, "T12", "EMP_1");

        Assert.False(r.Cuadrada);
        Assert.Equal(0m, r.EfectivoNeto);
        Assert.Equal(100m, r.Tarjetas);
        Assert.Equal(10m, r.DiferenciaCobro); // 100 pagado neto - 90 registrado
    }

    [Fact]
    public void Ticket_venta_a_credito_no_es_efectivo()
    {
        var repo = new FakeEasyPosRepository();
        repo.AgregarLinea(DatosPrueba.Linea("C1", "T6", 1, 200m));
        repo.AgregarMonto(DatosPrueba.Monto("C1", "T6", 200m));
        repo.AgregarForma(DatosPrueba.Forma("C1", "T6", "CRE", 200m, credito: true));

        var r = Servicio(repo).ReconciliarTicket("C1", DatosPrueba.Fecha, "T6", "EMP_1");

        Assert.Equal(0m, r.EfectivoNeto);
        Assert.Equal(200m, r.Credito);
        // Crédito no es efectivo recibido: no cuadra con el registrado en efectivo
        Assert.False(r.Cuadrada);
        Assert.Contains(r.Causas, c => c.Codigo == "COBRO_VS_REGISTRADO");
    }

    [Fact]
    public void Ticket_con_descuento_genera_diferencia_pendiente()
    {
        var repo = new FakeEasyPosRepository();
        repo.AgregarLinea(DatosPrueba.Linea("C1", "T7", 1, 100m));
        repo.AgregarMonto(DatosPrueba.Monto("C1", "T7", 90m, descuento: 10m));
        repo.AgregarForma(DatosPrueba.Forma("C1", "T7", "EFE", 90m));

        var r = Servicio(repo).ReconciliarTicket("C1", DatosPrueba.Fecha, "T7", "EMP_1");

        Assert.Equal(-10m, r.DiferenciaVentas); // 90 registrado - 100 líneas
        Assert.False(r.Cuadrada);
        Assert.Contains(r.Causas, c => c.Codigo == "DESCUENTO_PENDIENTE_VALIDAR");
    }

    [Fact]
    public void Ticket_varias_lineas_suma_correcta()
    {
        var repo = new FakeEasyPosRepository();
        repo.AgregarLinea(DatosPrueba.Linea("C1", "T8", 2, 10m)); // 20
        repo.AgregarLinea(DatosPrueba.Linea("C1", "T8", 3, 20m)); // 60
        repo.AgregarMonto(DatosPrueba.Monto("C1", "T8", 80m));
        repo.AgregarForma(DatosPrueba.Forma("C1", "T8", "EFE", 80m));

        var r = Servicio(repo).ReconciliarTicket("C1", DatosPrueba.Fecha, "T8", "EMP_1");

        Assert.Equal(80m, r.TotalLineas);
        Assert.True(r.Cuadrada);
    }

    [Fact]
    public void Ticket_diferencia_entre_tablas_no_cuadrado()
    {
        var repo = new FakeEasyPosRepository();
        repo.AgregarLinea(DatosPrueba.Linea("C1", "T9", 1, 100m));
        repo.AgregarMonto(DatosPrueba.Monto("C1", "T9", 110m)); // registrado supera a líneas
        repo.AgregarForma(DatosPrueba.Forma("C1", "T9", "EFE", 110m));

        var r = Servicio(repo).ReconciliarTicket("C1", DatosPrueba.Fecha, "T9", "EMP_1");

        Assert.Equal(10m, r.DiferenciaVentas);
        Assert.False(r.Cuadrada);
        Assert.Contains(r.Causas, c => c.Codigo == "VENTAS_VS_REGISTRADO");
    }

    [Fact]
    public void Resumen_diario_agrega_por_caja_y_medios()
    {
        var repo = new FakeEasyPosRepository();
        // Caja 1: efectivo 100 + tarjeta 50
        repo.AgregarLinea(DatosPrueba.Linea("C1", "D1", 1, 100m));
        repo.AgregarMonto(DatosPrueba.Monto("C1", "D1", 100m));
        repo.AgregarForma(DatosPrueba.Forma("C1", "D1", "EFE", 100m));
        repo.AgregarLinea(DatosPrueba.Linea("C1", "D2", 1, 50m));
        repo.AgregarMonto(DatosPrueba.Monto("C1", "D2", 50m));
        repo.AgregarForma(DatosPrueba.Forma("C1", "D2", "TAR", 50m));
        // Caja 2: transferencia 200
        repo.AgregarLinea(DatosPrueba.Linea("C2", "D3", 1, 200m));
        repo.AgregarMonto(DatosPrueba.Monto("C2", "D3", 200m));
        repo.AgregarForma(DatosPrueba.Forma("C2", "D3", "TRA", 200m));

        var res = Servicio(repo).ReconciliarDia("EMP_1", DatosPrueba.Fecha.Date, DatosPrueba.Fecha.Date.AddDays(1));

        Assert.Equal(3, res.TotalTickets);
        Assert.Equal(3, res.TicketsCuadrados);
        Assert.Equal(350m, res.VentaBrutaLineas);
        Assert.Equal(100m, res.EfectivoNeto);
        Assert.Equal(50m, res.Tarjetas);
        Assert.Equal(200m, res.Transferencias);
    }

    [Fact]
    public void Resumen_diario_filtro_por_caja()
    {
        var repo = new FakeEasyPosRepository();
        repo.AgregarLinea(DatosPrueba.Linea("C1", "F1", 1, 100m));
        repo.AgregarMonto(DatosPrueba.Monto("C1", "F1", 100m));
        repo.AgregarForma(DatosPrueba.Forma("C1", "F1", "EFE", 100m));
        repo.AgregarLinea(DatosPrueba.Linea("C2", "F2", 1, 50m));
        repo.AgregarMonto(DatosPrueba.Monto("C2", "F2", 50m));
        repo.AgregarForma(DatosPrueba.Forma("C2", "F2", "EFE", 50m));

        var res = Servicio(repo).ReconciliarDia("EMP_1", DatosPrueba.Fecha.Date, DatosPrueba.Fecha.Date.AddDays(1), caja: "C1");

        Assert.Single(res.Tickets);
        Assert.Equal(100m, res.EfectivoNeto);
    }

    [Fact]
    public void Fechas_2021_y_2026_no_se_mezclan()
    {
        var repo = new FakeEasyPosRepository();
        var f2021 = new DateTime(2021, 1, 10);
        repo.AgregarLinea(DatosPrueba.Linea("C1", "OLD", 1, 100m) with { Fecha = f2021 });
        repo.AgregarMonto(DatosPrueba.Monto("C1", "OLD", 100m) with { Fecha = f2021 });
        repo.AgregarForma(DatosPrueba.Forma("C1", "OLD", "EFE", 100m) with { Fecha = f2021 });

        var res = Servicio(repo).ReconciliarDia("EMP_1", DatosPrueba.Fecha.Date, DatosPrueba.Fecha.Date.AddDays(1));

        Assert.Empty(res.Tickets);
    }
}
