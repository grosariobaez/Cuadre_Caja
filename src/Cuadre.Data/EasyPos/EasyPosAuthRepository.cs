using Cuadre.Core.Auth;
using Microsoft.Data.SqlClient;

namespace Cuadre.Data.EasyPos;

public sealed class EasyPosAuthRepository : IAuthRepository
{
    private readonly string _connectionString;

    public EasyPosAuthRepository(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    public UsuarioDto? ValidarUsuario(string nombreUsuario, string clave)
    {
        const string sql = """
            SELECT TOP (1) IDUSUARIO, IDGRUPOUSUARIO, USU_NOMBRE, USU_CLAVE, USU_PRINTERFACTURA
            FROM dbo.USUARIOS
            WHERE USU_NOMBRE = @nombre
            """;
        using var cn = new SqlConnection(_connectionString);
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@nombre", nombreUsuario);
        cn.Open();
        using var rd = cmd.ExecuteReader();
        if (!rd.Read()) return null;

        var claveGuardada = rd.GetNullableString("USU_CLAVE") ?? string.Empty;
        // Comparación directa. Si EasyPOS almacena claves hasheadas, este comparador fallará
        // y el dueño del sistema deberá ajustar la comparación (regla por verificar).
        if (!string.Equals(claveGuardada, clave, StringComparison.Ordinal)) return null;

        var idGrupo = rd.GetInt32(rd.GetOrdinal("IDGRUPOUSUARIO"));
        // MAPEO VERIFICADO: 3 = Cajera, 1 y 8 = Supervisor.
        var rol = idGrupo is 1 or 8 ? RolUsuario.Supervisor : RolUsuario.Cajera;

        return new UsuarioDto
        {
            IdUsuario = rd.GetNullableString("IDUSUARIO") ?? string.Empty,
            IdGrupoUsuario = idGrupo,
            Nombre = rd.GetNullableString("USU_NOMBRE") ?? string.Empty,
            ImpresoraFactura = rd.GetNullableString("USU_PRINTERFACTURA"),
            Rol = rol,
        };
    }
}
