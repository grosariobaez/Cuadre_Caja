using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Windows.Input;
using Cuadre.Core;
using Cuadre.Data;
using Cuadre.Data.Persistencia;

namespace Cuadre.Wpf.ViewModels;

public class DenominacionVm : ObservableObject
{
    public decimal Valor { get; init; }
    private int _cantidad;
    public int Cantidad
    {
        get => _cantidad;
        set
        {
            if (Set(ref _cantidad, value))
            {
                Notificar(nameof(Importe));
                ImporteCambiado?.Invoke(this, EventArgs.Empty);
            }
        }
    }
    public decimal Importe => Moneda.Redondear(Valor * Cantidad);

    public event EventHandler? ImporteCambiado;
}

public class MovimientoVm : ObservableObject
{
    public TipoMovimiento Tipo { get; init; }
    private decimal _importe;
    public decimal Importe { get => _importe; set => Set(ref _importe, value); }
    public string Concepto { get; set; } = string.Empty;
    public string? AutorizadoPor { get; set; }
}

public class SesionCajaViewModel : ObservableObject, IDisposable
{
    private readonly ICuadreWriteRepository _writeRepo;
    private readonly IEasyPosReadOnlyRepository _easyPos;
    private int? _sesionId;

    public bool SesionAbierta => _sesionId.HasValue;

    private string _empresa = string.Empty;
    public string Empresa { get => _empresa; set { if (Set(ref _empresa, value)) AbrirSesionCmd.RaiseCanExecuteChanged(); } }

    private DateTime _fechaOperativa = DateTime.Today;
    public DateTime FechaOperativa { get => _fechaOperativa; set { if (Set(ref _fechaOperativa, value)) AbrirSesionCmd.RaiseCanExecuteChanged(); } }

    private string _turno = string.Empty;
    public string Turno { get => _turno; set { if (Set(ref _turno, value)) AbrirSesionCmd.RaiseCanExecuteChanged(); } }

    private string _caja = string.Empty;
    public string Caja { get => _caja; set { if (Set(ref _caja, value)) AbrirSesionCmd.RaiseCanExecuteChanged(); } }

    private string _cajera = string.Empty;
    public string Cajera { get => _cajera; set { if (Set(ref _cajera, value)) AbrirSesionCmd.RaiseCanExecuteChanged(); } }

    private string _supervisor = string.Empty;
    public string Supervisor { get => _supervisor; set { if (Set(ref _supervisor, value)) AbrirSesionCmd.RaiseCanExecuteChanged(); } }

    public ObservableCollection<DenominacionVm> Denominaciones { get; } = new();
    public ObservableCollection<MovimientoVm> Movimientos { get; } = new();

    public decimal TotalFondo => Moneda.Redondear(Denominaciones.Sum(d => d.Importe));

    public RelayCommand AbrirSesionCmd { get; }
    public RelayCommand AgregarDenominacionCmd { get; }
    public RelayCommand QuitarDenominacionCmd { get; }
    public RelayCommand AgregarMovimientoCmd { get; }
    public RelayCommand GuardarMovimientoCmd { get; }

    private MovimientoVm? _movimientoSeleccionado;
    private int _tipoMovimientoIndex;

    public MovimientoVm? MovimientoSeleccionado { get => _movimientoSeleccionado; set => Set(ref _movimientoSeleccionado, value); }
    public int TipoMovimientoSeleccionadoIndex { get => _tipoMovimientoIndex; set => Set(ref _tipoMovimientoIndex, value); }

    public SesionCajaViewModel(ICuadreWriteRepository writeRepo, IEasyPosReadOnlyRepository easyPos)
    {
        _writeRepo = writeRepo;
        _easyPos = easyPos;

        var denominacionesBase = new[] { 1000m, 500m, 200m, 100m, 50m, 20m, 10m, 5m, 2m, 1m, 0.50m, 0.20m, 0.10m, 0.05m };
        foreach (var v in denominacionesBase)
            Denominaciones.Add(new DenominacionVm { Valor = v });

        AbrirSesionCmd = new RelayCommand(_ => AbrirSesion(), _ => !SesionAbierta && PuedeAbrir());
        AgregarDenominacionCmd = new RelayCommand(_ => Denominaciones.Add(new DenominacionVm { Valor = 0 }), _ => !SesionAbierta);
        QuitarDenominacionCmd = new RelayCommand(d => { if (d is DenominacionVm den) Denominaciones.Remove(den); }, _ => !SesionAbierta && Denominaciones.Count > 1);

        AgregarMovimientoCmd = new RelayCommand(_ =>
        {
            var tipo = TipoMovimientoSeleccionadoIndex switch
            {
                0 => TipoMovimiento.Desembolso,
                1 => TipoMovimiento.Retiro,
                2 => TipoMovimiento.EntradaExtraordinaria,
                _ => TipoMovimiento.EntregaEfectivo,
            };
            var nuevo = new MovimientoVm { Tipo = tipo, Importe = 0, Concepto = string.Empty };
            Movimientos.Add(nuevo);
            MovimientoSeleccionado = nuevo;
        }, _ => SesionAbierta);

        GuardarMovimientoCmd = new RelayCommand(_ => GuardarMovimiento(), _ => SesionAbierta && MovimientoSeleccionado is { Importe: > 0 } && !string.IsNullOrWhiteSpace(MovimientoSeleccionado?.Concepto));

        Denominaciones.CollectionChanged += Denominaciones_CollectionChanged;
    }

    private void Denominaciones_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null)
            foreach (DenominacionVm denominacion in e.NewItems)
                denominacion.ImporteCambiado += OnDenominacionCambiada;

        if (e.OldItems is not null)
            foreach (DenominacionVm denominacion in e.OldItems)
                denominacion.ImporteCambiado -= OnDenominacionCambiada;

        OnDenominacionCambiada(sender, EventArgs.Empty);
    }

    private void OnDenominacionCambiada(object? sender, EventArgs e)
    {
        Notificar(nameof(TotalFondo));
        AbrirSesionCmd.RaiseCanExecuteChanged();
    }

    private bool PuedeAbrir()
    {
        return !string.IsNullOrWhiteSpace(Empresa) &&
               !string.IsNullOrWhiteSpace(Turno) &&
               !string.IsNullOrWhiteSpace(Caja) &&
               !string.IsNullOrWhiteSpace(Cajera) &&
               !string.IsNullOrWhiteSpace(Supervisor) &&
               TotalFondo > 0;
    }

    private void AbrirSesion()
    {
        if (SesionAbierta) return;
        if (!_writeRepo.SesionAbiertaParaCajaTurno(Caja, Turno, FechaOperativa))
        {
            var sesion = new SesionCaja
            {
                Empresa = Empresa,
                FechaOperativa = FechaOperativa,
                Turno = Turno,
                Caja = Caja,
                Cajera = Cajera,
                Supervisor = Supervisor,
                FechaApertura = DateTime.Now,
                TotalFondo = TotalFondo,
                Estado = EstadoSesion.Abierta,
                UsuarioId = Cajera,
            };
            var dens = Denominaciones.Select(d => new DenominacionFondo
            {
                ValorDenominacion = d.Valor,
                Cantidad = d.Cantidad,
            }).ToList();

            try
            {
                _sesionId = _writeRepo.AbrirSesion(sesion, dens);
            }
            catch (InvalidOperationException)
            {
                // Otra instancia abrió la misma caja/turno entre la verificación y el insert.
                _sesionId = _writeRepo.ObtenerSesionAbierta(Caja, Turno, FechaOperativa)?.Id;
            }
        }
        else
        {
            var existente = _writeRepo.ObtenerSesionAbierta(Caja, Turno, FechaOperativa);
            _sesionId = existente?.Id;
        }
        Notificar(nameof(SesionAbierta));
        Notificar(nameof(TotalFondo));
        GuardarMovimientoCmd.RaiseCanExecuteChanged();
        AgregarMovimientoCmd.RaiseCanExecuteChanged();
    }

    private void GuardarMovimiento()
    {
        if (_sesionId is null || MovimientoSeleccionado is null) return;

        var movimiento = new MovimientoCaja
        {
            SesionCajaId = _sesionId.Value,
            Tipo = MovimientoSeleccionado.Tipo,
            Importe = MovimientoSeleccionado.Importe,
            Concepto = MovimientoSeleccionado.Concepto,
            Usuario = Cajera,
            FechaHora = DateTime.Now,
            AutorizadoPor = MovimientoSeleccionado.AutorizadoPor,
        };
        _writeRepo.RegistrarMovimiento(movimiento);
        MovimientoSeleccionado = null;
        GuardarMovimientoCmd.RaiseCanExecuteChanged();
    }

    public void Dispose()
    {
    }
}
