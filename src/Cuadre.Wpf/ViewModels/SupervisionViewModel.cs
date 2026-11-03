using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using Cuadre.Core;
using Cuadre.Data;
using Cuadre.Data.Persistencia;

namespace Cuadre.Wpf.ViewModels;

public class CuadreResumenVm
{
    public int Id { get; set; }
    public string NumeroCuadre { get; set; } = string.Empty;
    public string Caja { get; set; } = string.Empty;
    public DateTime FechaCierre { get; set; }
    public string Cajera { get; set; } = string.Empty;
    public decimal VentaBruta { get; set; }
    public decimal EfectivoEsperado { get; set; }
    public decimal EfectivoContado { get; set; }
    public decimal Diferencia => Moneda.Redondear(EfectivoContado - EfectivoEsperado);
    public decimal Tarjetas { get; set; }
    public decimal Transferencias { get; set; }
    public decimal Desembolsos { get; set; }
    public EstadoCuadre Estado { get; set; }
    public string? AprobadoPor { get; set; }
}

public class SupervisionViewModel : ObservableObject, IDisposable
{
    private readonly ICuadreWriteRepository _writeRepo;

    public ObservableCollection<CuadreResumenVm> Pendientes { get; } = new();
    public ObservableCollection<CuadreResumenVm> Aprobados { get; } = new();

    private DateTime _fechaInicio = DateTime.Today.AddDays(-7);
    public DateTime FechaInicio { get => _fechaInicio; set => Set(ref _fechaInicio, value); }

    private DateTime _fechaFin = DateTime.Today.AddDays(1);
    public DateTime FechaFin { get => _fechaFin; set => Set(ref _fechaFin, value); }

    private string _filtroCaja = string.Empty;
    public string FiltroCaja { get => _filtroCaja; set => Set(ref _filtroCaja, value); }

    private string _supervisor = string.Empty;
    public string Supervisor { get => _supervisor; set => Set(ref _supervisor, value); }

    private string _motivoRechazo = string.Empty;
    public string MotivoRechazo { get => _motivoRechazo; set => Set(ref _motivoRechazo, value); }

    private CuadreResumenVm? _seleccionado;
    public CuadreResumenVm? Seleccionado { get => _seleccionado; set => Set(ref _seleccionado, value); }

    public decimal TotalVentas => Aprobados.Sum(a => a.VentaBruta);
    public decimal TotalEfectivoEsperado => Aprobados.Sum(a => a.EfectivoEsperado);
    public decimal TotalEfectivoContado => Aprobados.Sum(a => a.EfectivoContado);
    public decimal TotalDiferencia => Moneda.Redondear(TotalEfectivoContado - TotalEfectivoEsperado);
    public decimal TotalTarjetas => Aprobados.Sum(a => a.Tarjetas);
    public decimal TotalTransferencias => Aprobados.Sum(a => a.Transferencias);
    public decimal TotalDesembolsos => Aprobados.Sum(a => a.Desembolsos);

    public RelayCommand CargarPendientesCmd { get; }
    public RelayCommand CargarAprobadosCmd { get; }
    public RelayCommand AprobarCmd { get; }
    public RelayCommand RechazarCmd { get; }
    public RelayCommand GenerarReporteCmd { get; }

    public string? ReporteTexto { get; private set; }
    public event EventHandler<string>? ImprimirReporteSolicitado;

    public SupervisionViewModel(ICuadreWriteRepository writeRepo)
    {
        _writeRepo = writeRepo;

        CargarPendientesCmd = new RelayCommand(_ => CargarPendientes());
        CargarAprobadosCmd = new RelayCommand(_ => CargarAprobados());
        AprobarCmd = new RelayCommand(_ => Aprobar(), _ => Seleccionado != null && !string.IsNullOrWhiteSpace(Supervisor));
        RechazarCmd = new RelayCommand(_ => Rechazar(), _ => Seleccionado != null && !string.IsNullOrWhiteSpace(Supervisor) && !string.IsNullOrWhiteSpace(MotivoRechazo));
        GenerarReporteCmd = new RelayCommand(_ => GenerarReporte(), _ => Aprobados.Count > 0);
    }

    private void CargarPendientes()
    {
        Pendientes.Clear();
        foreach (var c in _writeRepo.ObtenerCuadresPendientes())
        {
            Pendientes.Add(new CuadreResumenVm
            {
                Id = c.Id,
                NumeroCuadre = c.NumeroCuadre,
                Caja = string.Empty, // no disponible en Cuadre, se podría join
                FechaCierre = c.FechaCierre,
                Cajera = c.EntregadoPor,
                VentaBruta = c.VentaBrutaLineas,
                EfectivoEsperado = c.EfectivoEsperado,
                EfectivoContado = c.EfectivoContado,
                Tarjetas = c.Tarjetas,
                Transferencias = c.Transferencias,
                Desembolsos = 0m, // no disponible directamente
                Estado = c.Estado,
                AprobadoPor = c.AprobadoPor,
            });
        }
        Notificar(nameof(Pendientes));
    }

    private void CargarAprobados()
    {
        Aprobados.Clear();
        var caja = string.IsNullOrWhiteSpace(FiltroCaja) ? null : FiltroCaja;
        foreach (var c in _writeRepo.ObtenerCuadresAprobados(FechaInicio, FechaFin, caja))
        {
            Aprobados.Add(new CuadreResumenVm
            {
                Id = c.Id,
                NumeroCuadre = c.NumeroCuadre,
                Caja = string.Empty,
                FechaCierre = c.FechaCierre,
                Cajera = c.EntregadoPor,
                VentaBruta = c.VentaBrutaLineas,
                EfectivoEsperado = c.EfectivoEsperado,
                EfectivoContado = c.EfectivoContado,
                Tarjetas = c.Tarjetas,
                Transferencias = c.Transferencias,
                Desembolsos = 0m,
                Estado = c.Estado,
                AprobadoPor = c.AprobadoPor,
            });
        }
        Notificar(nameof(Aprobados));
        Notificar(nameof(TotalVentas));
        Notificar(nameof(TotalEfectivoEsperado));
        Notificar(nameof(TotalEfectivoContado));
        Notificar(nameof(TotalDiferencia));
        Notificar(nameof(TotalTarjetas));
        Notificar(nameof(TotalTransferencias));
        Notificar(nameof(TotalDesembolsos));
        GenerarReporteCmd.RaiseCanExecuteChanged();
    }

    private void Aprobar()
    {
        if (Seleccionado is null || string.IsNullOrWhiteSpace(Supervisor)) return;
        _writeRepo.AprobarCuadre(Seleccionado.Id, Supervisor, DateTime.Now);
        CargarPendientes();
        CargarAprobados();
        Seleccionado = null;
        Notificar(nameof(Seleccionado));
    }

    private void Rechazar()
    {
        if (Seleccionado is null || string.IsNullOrWhiteSpace(Supervisor) || string.IsNullOrWhiteSpace(MotivoRechazo)) return;
        _writeRepo.RechazarCuadre(Seleccionado.Id, Supervisor, MotivoRechazo);
        CargarPendientes();
        Seleccionado = null;
        Notificar(nameof(Seleccionado));
    }

    private void GenerarReporte()
    {
        var lines = new List<string>
        {
            "========================================",
            "     CONSOLIDADO DE SUPERVISIÓN         ",
            "========================================",
            $"Fecha:        {DateTime.Now:dd/MM/yyyy HH:mm}",
            $"Supervisor:   {Supervisor}",
            $"Rango:        {FechaInicio:dd/MM/yyyy} - {FechaFin:dd/MM/yyyy}",
            $"Caja:         {(string.IsNullOrWhiteSpace(FiltroCaja) ? "TODAS" : FiltroCaja)}",
            "----------------------------------------",
            $"Cuadres aprobados: {Aprobados.Count}",
            $"Venta bruta total:   {TotalVentas:C}",
            $"Efectivo esperado:   {TotalEfectivoEsperado:C}",
            $"Efectivo contado:    {TotalEfectivoContado:C}",
            $"Diferencia total:    {TotalDiferencia:C}",
            $"Tarjetas:            {TotalTarjetas:C}",
            $"Transferencias:      {TotalTransferencias:C}",
            $"Desembolsos:         {TotalDesembolsos:C}",
            "----------------------------------------",
            "DETALLE POR CUADRE:",
        };
        foreach (var c in Aprobados)
        {
            lines.Add($"  {c.NumeroCuadre,-14} {c.FechaCierre:dd/MM/yyyy} {c.Cajera,-12} {c.VentaBruta:C} {c.EfectivoContado:C} {c.Diferencia:C}");
        }
        lines.Add("========================================");
        ReporteTexto = string.Join("\n", lines);
        Notificar(nameof(ReporteTexto));
        ImprimirReporteSolicitado?.Invoke(this, ReporteTexto);
    }

    public void Dispose()
    {
    }
}
