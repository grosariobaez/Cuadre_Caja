using System.Windows.Input;
using Cuadre.Core.Auth;
using Cuadre.Data.Auth;

namespace Cuadre.Wpf.ViewModels;

public class LoginViewModel : ObservableObject
{
    private readonly IAuthService _auth;

    private string _usuario = string.Empty;
    public string Usuario
    {
        get => _usuario;
        set { if (Set(ref _usuario, value)) (IniciarSesionCmd as RelayCommand)?.RaiseCanExecuteChanged(); }
    }

    private string _clave = string.Empty;
    public string Clave
    {
        get => _clave;
        set { if (Set(ref _clave, value)) (IniciarSesionCmd as RelayCommand)?.RaiseCanExecuteChanged(); }
    }

    private string _mensajeError = string.Empty;
    public string MensajeError { get => _mensajeError; set => Set(ref _mensajeError, value); }

    public bool HayError => !string.IsNullOrWhiteSpace(MensajeError);

    public ICommand IniciarSesionCmd { get; }
    public event EventHandler<UsuarioDto>? SesionIniciada;

    public LoginViewModel(IAuthService auth)
    {
        _auth = auth;
        IniciarSesionCmd = new RelayCommand(_ => IntentarLogin(), _ => !string.IsNullOrWhiteSpace(Usuario) && !string.IsNullOrWhiteSpace(Clave));
    }

    private void IntentarLogin()
    {
        MensajeError = string.Empty;
        Notificar(nameof(HayError));

        var usuario = _auth.Autenticar(Usuario, Clave);
        if (usuario is null)
        {
            MensajeError = "Usuario o clave incorrectos.";
            Notificar(nameof(HayError));
            Notificar(nameof(MensajeError));
            return;
        }

        SesionIniciada?.Invoke(this, usuario);
    }
}
