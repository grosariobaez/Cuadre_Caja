using Microsoft.Data.SqlClient;

namespace Cuadre.Data.Persistencia;

public sealed class CuadreConnection : IDisposable
{
    private readonly string _connectionString;

    public CuadreConnection(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    public SqlConnection Crear() => new SqlConnection(_connectionString);

    public void Dispose() { }
}

