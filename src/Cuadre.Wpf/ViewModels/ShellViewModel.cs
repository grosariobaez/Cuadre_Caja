using System.Windows.Input;
using Cuadre.Wpf.Views;

namespace Cuadre.Wpf.ViewModels;

public class ShellViewModel : ObservableObject
{
    private object _vistaActual = null!;
    public object VistaActual { get => _vistaActual; set => Set(ref _vistaActual, value); }

    public ICommand IrAperturaCmd { get; }
    public ICommand IrCuadreCmd { get; }
    public ICommand IrSupervisionCmd { get; }

    public ShellViewModel(object vistaApertura, object vistaCuadre, object vistaSupervision)
    {
        IrAperturaCmd = new RelayCommand(_ => VistaActual = vistaApertura);
        IrCuadreCmd = new RelayCommand(_ => VistaActual = vistaCuadre);
        IrSupervisionCmd = new RelayCommand(_ => VistaActual = vistaSupervision);
        VistaActual = vistaApertura;
    }
}
