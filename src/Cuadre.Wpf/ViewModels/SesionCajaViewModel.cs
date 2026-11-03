using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
    public int Cantidad { get => _cantidad; set => Set(ref _cantidad, value); }
    public decimal Importe => Moneda.Redondear(Valor * Cantidad);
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
    public string Empresa { get => _empresa; set => Set(ref _empresa, value); }

    private DateTime _fechaOperativa = DateTime.Today;
    public DateTime FechaOperativa { get => _fechaOperativa; set => Set(ref _fechaOperativa, value); }

    private string _turno = string.Empty;
    public string Turno { get => _turno; set => Set(ref _turno, value); }

    private string _caja = string.Empty;
    public string Caja { get => _caja; set => Set(ref _caja, value); }

    private string _cajera = string.Empty;
    public string Cajera { get => _cajera; set => Set(ref _cajera, value); }

    private string _supervisor = string.Empty;
    public string Supervisor { get => _supervisor; set => Set(ref _supervisor, value); }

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
            _sesionId = _writeRepo.AbrirSesion(sesion, dens);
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
