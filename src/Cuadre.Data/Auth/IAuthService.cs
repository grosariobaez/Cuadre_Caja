using Cuadre.Core.Auth;

namespace Cuadre.Data.Auth;

public interface IAuthService
{
    UsuarioDto? Autenticar(string nombreUsuario, string clave);
    bool EstaAutenticado { get; }
    UsuarioDto? UsuarioActual { get; }
    void CerrarSesion();
}
