using Cuadre.Core.Auth;
using Cuadre.Data.Auth;

namespace Cuadre.Tests;

public sealed class FakeAuthRepository : IAuthRepository
{
    private readonly Dictionary<string, (string clave, int idGrupo)> _usuarios = new(StringComparer.OrdinalIgnoreCase);

    public void Agregar(string nombre, string clave, int idGrupo) => _usuarios[nombre] = (clave, idGrupo);

    public UsuarioDto? ValidarUsuario(string nombreUsuario, string clave)
    {
        if (!_usuarios.TryGetValue(nombreUsuario, out var datos)) return null;
        if (datos.clave != clave) return null;
        return new UsuarioDto
        {
            IdUsuario = "1",
            IdGrupoUsuario = datos.idGrupo,
            Nombre = nombreUsuario,
            Rol = datos.idGrupo is 1 or 8 ? RolUsuario.Supervisor : RolUsuario.Cajera,
        };
    }
}

public class AuthServiceTests
{
    [Fact]
    public void Autentica_usuario_valido_cajera()
    {
        var repo = new FakeAuthRepository();
        repo.Agregar("CAJERA_01", "clave123", 3);
        var auth = new AuthService(repo);

        var u = auth.Autenticar("CAJERA_01", "clave123");

        Assert.NotNull(u);
        Assert.Equal(RolUsuario.Cajera, u.Rol);
        Assert.Equal(3, u.IdGrupoUsuario);
        Assert.True(auth.EstaAutenticado);
        Assert.Same(u, auth.UsuarioActual);
    }

    [Fact]
    public void Autentica_usuario_valido_supervisor_grupo_1()
    {
        var repo = new FakeAuthRepository();
        repo.Agregar("SUP_01", "sup999", 1);
        var auth = new AuthService(repo);

        var u = auth.Autenticar("SUP_01", "sup999");

        Assert.NotNull(u);
        Assert.Equal(RolUsuario.Supervisor, u.Rol);
        Assert.Equal(1, u.IdGrupoUsuario);
    }

    [Fact]
    public void Autentica_usuario_valido_supervisor_grupo_8()
    {
        var repo = new FakeAuthRepository();
        repo.Agregar("SUP_02", "sup999", 8);
        var auth = new AuthService(repo);

        var u = auth.Autenticar("SUP_02", "sup999");

        Assert.NotNull(u);
        Assert.Equal(RolUsuario.Supervisor, u.Rol);
        Assert.Equal(8, u.IdGrupoUsuario);
    }

    [Fact]
    public void Rechaza_clave_incorrecta()
    {
        var repo = new FakeAuthRepository();
        repo.Agregar("CAJERA_01", "clave123", 2);
        var auth = new AuthService(repo);

        Assert.Null(auth.Autenticar("CAJERA_01", "mal"));
        Assert.False(auth.EstaAutenticado);
    }

    [Fact]
    public void Rechaza_usuario_inexistente()
    {
        var repo = new FakeAuthRepository();
        var auth = new AuthService(repo);

        Assert.Null(auth.Autenticar("NOEXISTE", "x"));
    }

    [Fact]
    public void Cerrar_sesion_limpia_usuario()
    {
        var repo = new FakeAuthRepository();
        repo.Agregar("CAJERA_01", "clave123", 2);
        var auth = new AuthService(repo);

        auth.Autenticar("CAJERA_01", "clave123");
        auth.CerrarSesion();

        Assert.False(auth.EstaAutenticado);
        Assert.Null(auth.UsuarioActual);
    }
}
