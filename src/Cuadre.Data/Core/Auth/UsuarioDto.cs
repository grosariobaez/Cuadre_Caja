namespace Cuadre.Core.Auth;

public enum RolUsuario { Cajera, Supervisor }

public sealed class UsuarioDto
{
    public string IdUsuario { get; init; } = string.Empty;
    public int IdGrupoUsuario { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? ImpresoraFactura { get; init; }
    public RolUsuario Rol { get; init; } = RolUsuario.Cajera;
}

public interface IAuthRepository
{
    UsuarioDto? ValidarUsuario(string nombreUsuario, string clave);
}
