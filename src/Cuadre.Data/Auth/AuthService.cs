using Cuadre.Core.Auth;

namespace Cuadre.Data.Auth;

public sealed class AuthService : IAuthService
{
    private readonly IAuthRepository _repo;

    public AuthService(IAuthRepository repo)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
    }

    public bool EstaAutenticado => _usuarioActual is not null;
    public UsuarioDto? UsuarioActual => _usuarioActual;

    private UsuarioDto? _usuarioActual;

    public UsuarioDto? Autenticar(string nombreUsuario, string clave)
    {
        if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrWhiteSpace(clave))
            return null;

        var usuario = _repo.ValidarUsuario(nombreUsuario, clave);
        if (usuario is null) return null;

        _usuarioActual = usuario;
        return usuario;
    }

    public void CerrarSesion() => _usuarioActual = null;
}
