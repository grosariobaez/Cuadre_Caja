using System.Windows.Input;
using Cuadre.Core.Auth;
using Cuadre.Wpf.Views;

namespace Cuadre.Wpf.ViewModels;

public class ShellViewModel : ObservableObject
{
    private readonly UsuarioDto _usuario;
    private object _vistaActual = null!;
    public object VistaActual { get => _vistaActual; set => Set(ref _vistaActual, value); }

    public string UsuarioNombre => _usuario.Nombre;
    public string UsuarioRol => _usuario.Rol.ToString();
    public bool PuedeSupervisar => _usuario.Rol == RolUsuario.Supervisor;

    public ICommand IrAperturaCmd { get; }
    public ICommand IrCuadreCmd { get; }
    public ICommand IrSupervisionCmd { get; }
    public ICommand CerrarSesionCmd { get; }

    public event EventHandler? CerrarSesionSolicitada;

    public ShellViewModel(UsuarioDto usuario, object vistaApertura, object vistaCuadre, object vistaSupervision)
    {
        _usuario = usuario;
        IrAperturaCmd = new RelayCommand(_ => VistaActual = vistaApertura);
        IrCuadreCmd = new RelayCommand(_ => VistaActual = vistaCuadre);
        IrSupervisionCmd = new RelayCommand(_ =>
        {
            if (!PuedeSupervisar) return;
            VistaActual = vistaSupervision;
        });
        CerrarSesionCmd = new RelayCommand(_ => CerrarSesionSolicitada?.Invoke(this, EventArgs.Empty));
        VistaActual = vistaApertura;
    }
}
