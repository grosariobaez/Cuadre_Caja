using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using Cuadre.Core;
using Cuadre.Core.Reconciliacion;
using Cuadre.Data;
using Cuadre.Data.Persistencia;

namespace Cuadre.Wpf.ViewModels;

public class CuadreIndividualViewModel : ObservableObject, IDisposable
{
    private readonly IReconciliacionService _recon;
    private readonly ICuadreWriteRepository _writeRepo;
    private int? _sesionId;

    public bool Cargado => _reconciliacion != null;

    private ReconciliacionDiaria? _reconciliacion;
    public ReconciliacionDiaria? Reconciliacion { get => _reconciliacion; private set => Set(ref _reconciliacion, value); }

    private SesionCaja? _sesion;
    public SesionCaja? Sesion { get => _sesion; private set => Set(ref _sesion, value); }

    private string _caja = string.Empty;
    public string Caja { get => _caja; set => Set(ref _caja, value); }

    private string _turno = string.Empty;
    public string Turno { get => _turno; set => Set(ref _turno, value); }

    private DateTime _fecha = DateTime.Today;
    public DateTime Fecha { get => _fecha; set => Set(ref _fecha, value); }

    private string _cajera = string.Empty;
    public string Cajera { get => _cajera; set => Set(ref _cajera, value); }

    private string _recibidoPor = string.Empty;
    public string RecibidoPor { get => _recibidoPor; set => Set(ref _recibidoPor, value); }

    private string _observaciones = string.Empty;
    public string Observaciones { get => _observaciones; set => Set(ref _observaciones, value); }

    public ObservableCollection<DenominacionVm> Conteo { get; } = new();

    public decimal TotalFondo => _sesion?.TotalFondo ?? 0m;

    public decimal EfectivoVentas => Reconciliacion?.EfectivoNeto ?? 0m;

    public decimal TotalEntradas => MovimientosSesion.Where(m => m.Tipo == TipoMovimiento.EntradaExtraordinaria).Sum(m => m.Importe);
    public decimal TotalDesembolsos => MovimientosSesion.Where(m => m.Tipo == TipoMovimiento.Desembolso).Sum(m => m.Importe);
    public decimal TotalRetiros => MovimientosSesion.Where(m => m.Tipo == TipoMovimiento.Retiro).Sum(m => m.Importe);
    public decimal TotalEntregas => MovimientosSesion.Where(m => m.Tipo == TipoMovimiento.EntregaEfectivo).Sum(m => m.Importe);

    public IReadOnlyList<MovimientoCaja> MovimientosSesion { get; private set; } = Array.Empty<MovimientoCaja>();

    public decimal EfectivoEsperado
    {
        get
        {
            var esperado = TotalFondo + EfectivoVentas + TotalEntradas - TotalDesembolsos - TotalRetiros - TotalEntregas;
            return Moneda.Redondear(esperado);
        }
    }

    public decimal EfectivoContado => Moneda.Redondear(Conteo.Sum(d => d.Importe));

    public decimal Diferencia => Moneda.Redondear(EfectivoContado - EfectivoEsperado);

    public TipoDiferencia TipoDiferencia
    {
        get
        {
            if (Moneda.EsCero(Diferencia)) return TipoDiferencia.Ninguna;
            return Diferencia > 0 ? TipoDiferencia.Sobrante : TipoDiferencia.Faltante;
        }
    }

    public string EstadoDiferencia
    {
        get
        {
            return TipoDiferencia switch
            {
                TipoDiferencia.Ninguna => "CUADRADO",
                TipoDiferencia.Sobrante => $"SOBRANTE {Diferencia:C}",
                TipoDiferencia.Faltante => $"FALTANTE {Math.Abs(Diferencia):C}",
                _ => "—"
            };
        }
    }

    public RelayCommand CargarCmd { get; }
    public RelayCommand GuardarCuadreCmd { get; }
    public RelayCommand ImprimirVolanteCmd { get; }

    public CuadreIndividualViewModel(IReconciliacionService recon, ICuadreWriteRepository writeRepo)
    {
        _recon = recon;
        _writeRepo = writeRepo;

        var dens = new[] { 1000m, 500m, 200m, 100m, 50m, 20m, 10m, 5m, 2m, 1m, 0.50m, 0.20m, 0.10m, 0.05m };
        foreach (var v in dens)
            Conteo.Add(new DenominacionVm { Valor = v });

        CargarCmd = new RelayCommand(_ => Cargar(), _ => !string.IsNullOrWhiteSpace(Caja) && !string.IsNullOrWhiteSpace(Turno));
        GuardarCuadreCmd = new RelayCommand(_ => GuardarCuadre(), _ => Cargado && RecibidoPor.Length > 0);
        ImprimirVolanteCmd = new RelayCommand(_ => ImprimirVolante(), _ => Cargado);
    }

    private void Cargar()
    {
        var inicio = Fecha.Date;
        var fin = inicio.AddDays(1);
        Reconciliacion = _recon.ReconciliarDia(null, inicio, fin, caja: Caja, turno: Turno);
        Cajera = Reconciliacion?.Tickets.FirstOrDefault()?.Usuario ?? string.Empty;

        _sesionId = null;
        _sesion = _writeRepo.ObtenerSesionAbierta(Caja, Turno, Fecha);
        _sesionId = _sesion?.Id;

        MovimientosSesion = _sesionId is null
            ? Array.Empty<MovimientoCaja>()
            : _writeRepo.ObtenerMovimientosSesion(_sesionId.Value);

        if (_sesionId is not null)
        {
            var densSesion = _writeRepo.ObtenerDenominacionesSesion(_sesionId.Value);
            for (int i = 0; i < Conteo.Count && i < densSesion.Count; i++)
                Conteo[i].Cantidad = densSesion[i].Cantidad;
        }

        Notificar(nameof(TotalFondo));
        Notificar(nameof(EfectivoVentas));
        Notificar(nameof(TotalEntradas));
        Notificar(nameof(TotalDesembolsos));
        Notificar(nameof(TotalRetiros));
        Notificar(nameof(TotalEntregas));
        Notificar(nameof(EfectivoEsperado));
        Notificar(nameof(EfectivoContado));
        Notificar(nameof(Diferencia));
        Notificar(nameof(EstadoDiferencia));
        GuardarCuadreCmd.RaiseCanExecuteChanged();
        ImprimirVolanteCmd.RaiseCanExecuteChanged();
    }

    private void GuardarCuadre()
    {
        if (!Cargado || _sesionId is null) return;

        var cuadre = new Cuadre.Data.Persistencia.Cuadre
        {
            SesionCajaId = _sesionId.Value,
            FechaCierre = DateTime.Now,
            VentaBrutaLineas = Reconciliacion!.VentaBrutaLineas,
            EfectivoNeto = Reconciliacion.EfectivoNeto,
            Tarjetas = Reconciliacion.Tarjetas,
            Transferencias = Reconciliacion.Transferencias,
            Credito = Reconciliacion.Credito,
            Otros = Reconciliacion.Otros,
            EfectivoEsperado = EfectivoEsperado,
            EfectivoContado = EfectivoContado,
            Observaciones = Observaciones,
            EntregadoPor = Cajera,
            RecibidoPor = RecibidoPor,
            Estado = EstadoCuadre.Pendiente,
        };
        var id = _writeRepo.GuardarCuadre(cuadre);
        _writeRepo.Auditar("CIERRAR_CUADRE", "Cuadre", id.ToString(), Cajera, $"Diferencia={cuadre.Diferencia}");
        Notificar(nameof(Cargado));
    }

    private void ImprimirVolante()
    {
        var texto = GenerarVolante();
        VolanteTexto = texto;
        Notificar(nameof(VolanteTexto));
        ImprimirSolicitado?.Invoke(this, texto);
    }

    public string? VolanteTexto { get; private set; }
    public event EventHandler<string>? ImprimirSolicitado;

    private string GenerarVolante()
    {
        var r = Reconciliacion!;
        var s = _sesion!;
        var lines = new List<string>
        {
            "========================================",
            "      CUADRE DE CAJA — VOLANTE          ",
            "========================================",
            $"Empresa:      {s.Empresa}",
            $"Número:       (por asignar)",
            $"Fecha:        {DateTime.Now:dd/MM/yyyy HH:mm}",
            $"Caja:         {s.Caja}   Turno: {s.Turno}",
            $"Cajera:       {s.Cajera}",
            $"Supervisor:   {s.Supervisor}",
            "----------------------------------------",
            "FONDO INICIAL:",
            $"  Total fondo: {s.TotalFondo:C}",
            "",
            "VENTAS Y FORMAS DE PAGO:",
            $"  Venta bruta (líneas): {r.VentaBrutaLineas:C}",
            $"  Efectivo neto:        {r.EfectivoNeto:C}",
            $"  Tarjetas:             {r.Tarjetas:C}",
            $"  Transferencias:       {r.Transferencias:C}",
            $"  Crédito:              {r.Credito:C}",
            $"  Otros:                {r.Otros:C}",
            "",
            "MOVIMIENTOS:",
            $"  Entradas:   {TotalEntradas:C}",
            $"  Desembolsos:{TotalDesembolsos:C}",
            $"  Retiros:    {TotalRetiros:C}",
            "",
            "EFECTIVO:",
            $"  Esperado:   {EfectivoEsperado:C}",
            $"  Contado:    {EfectivoContado:C}",
            $"  Diferencia: {Diferencia:C}  [{EstadoDiferencia}]",
            "",
            "OBSERVACIONES:",
            $"  {Observaciones}",
            "",
            "ENTREGADO POR: ________________________   (Cajera)",
            "RECIBIDO POR:  ________________________   (Supervisor)",
            "",
            "========================================",
        };
        return string.Join("\n", lines);
    }

    public void Dispose()
    {
    }
}
