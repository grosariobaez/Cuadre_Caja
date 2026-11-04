using Cuadre.Core;
using Cuadre.Core.EasyPos;
using Microsoft.Data.SqlClient;

namespace Cuadre.Data.EasyPos;

public sealed class EasyPosReadOnlyRepository : IEasyPosReadOnlyRepository
{
    private readonly string _connectionString;

    public EasyPosReadOnlyRepository(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    private SqlConnection CrearConexion() => new SqlConnection(_connectionString);

    public IReadOnlyList<TicketLineaDto> ObtenerLineasTicket(string? idCompania, DateTime inicio, DateTime fin)
    {
        var lista = new List<TicketLineaDto>();
        const string sql = """
            SELECT USUARIO, CAJA, FECHA, TICKET, CANTIDAD, PRECIO
            FROM dbo.TICKET
            WHERE FECHA >= @inicio AND FECHA < @fin
            ORDER BY CAJA, FECHA, TICKET
            """;
        using var cn = CrearConexion();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@inicio", inicio);
        cmd.Parameters.AddWithValue("@fin", fin);
        cn.Open();
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new TicketLineaDto
            {
                Usuario = rd.GetNullableString("USUARIO"),
                Caja = rd.GetNullableString("CAJA"),
                Fecha = rd.GetField<DateTime>("FECHA"),
                Ticket = rd.GetNullableString("TICKET"),
                Cantidad = rd.GetField<decimal>("CANTIDAD"),
                Precio = rd.GetField<decimal>("PRECIO"),
            });
        }
        return lista;
    }

    public IReadOnlyList<MontoTicketDto> ObtenerMontosTicket(string? idCompania, DateTime inicio, DateTime fin)
    {
        var lista = new List<MontoTicketDto>();
        const string sql = """
            SELECT CAJA, USUARIO, FECHA, TICKET, TOTAL, DESCUENTO
            FROM dbo.MONTOS_TICKET
            WHERE FECHA >= @inicio AND FECHA < @fin
            ORDER BY CAJA, FECHA, TICKET
            """;
        using var cn = CrearConexion();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@inicio", inicio);
        cmd.Parameters.AddWithValue("@fin", fin);
        cn.Open();
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new MontoTicketDto
            {
                Caja = rd.GetNullableString("CAJA"),
                Usuario = rd.GetNullableString("USUARIO"),
                Fecha = rd.GetField<DateTime>("FECHA"),
                Ticket = rd.GetNullableString("TICKET"),
                Total = rd.GetField<decimal>("TOTAL"),
                Descuento = rd.GetField<decimal>("DESCUENTO"),
            });
        }
        return lista;
    }

    public IReadOnlyList<FormaPagoTicketDto> ObtenerFormasPago(string? idCompania, DateTime inicio, DateTime fin)
    {
        var lista = new List<FormaPagoTicketDto>();
        const string sql = """
            SELECT CAJA, USUARIO, FECHA, TICKET, FORMA, PAGADO, DEVUELTA, IDCOMPANIA, CREDITO
            FROM dbo.FORMAS_PAGO_TICKET
            WHERE FECHA >= @inicio AND FECHA < @fin
              AND (@idCompania IS NULL OR IDCOMPANIA = @idCompania)
            ORDER BY CAJA, FECHA, TICKET, FORMA
            """;
        using var cn = CrearConexion();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@inicio", inicio);
        cmd.Parameters.AddWithValue("@fin", fin);
        cmd.Parameters.AddWithValue("@idCompania", (object?)idCompania ?? DBNull.Value);
        cn.Open();
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new FormaPagoTicketDto
            {
                Caja = rd.GetNullableString("CAJA"),
                Usuario = rd.GetNullableString("USUARIO"),
                Fecha = rd.GetField<DateTime>("FECHA"),
                Ticket = rd.GetNullableString("TICKET"),
                Forma = rd.GetNullableString("FORMA"),
                Pagado = rd.GetField<decimal>("PAGADO"),
                Devuelta = rd.GetField<decimal>("DEVUELTA"),
                IdCompania = rd.GetNullableString("IDCOMPANIA"),
                Credito = rd.GetNullableBoolean("CREDITO"),
            });
        }
        return lista;
    }

    public IReadOnlyList<DesgloseTarjetaDto> ObtenerDesgloseTarjeta(string? idCompania, DateTime inicio, DateTime fin)
    {
        var lista = new List<DesgloseTarjetaDto>();
        const string sql = """
            SELECT CAJA, USUARIO, FECHA, TICKET, IDTRN1, IDTRN2, IDTRN3,
                   MONTO1, MONTO2, MONTO3, PAGADO_TC, DEVUELTA_EFECTIVO, IDCOMPANIA
            FROM dbo.DESGLOCE_TARJETA
            WHERE FECHA >= @inicio AND FECHA < @fin
              AND (@idCompania IS NULL OR IDCOMPANIA = @idCompania)
            ORDER BY CAJA, FECHA, TICKET
            """;
        using var cn = CrearConexion();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@inicio", inicio);
        cmd.Parameters.AddWithValue("@fin", fin);
        cmd.Parameters.AddWithValue("@idCompania", (object?)idCompania ?? DBNull.Value);
        cn.Open();
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new DesgloseTarjetaDto
            {
                Caja = rd.GetNullableString("CAJA"),
                Usuario = rd.GetNullableString("USUARIO"),
                Fecha = rd.GetField<DateTime>("FECHA"),
                Ticket = rd.GetNullableString("TICKET"),
                IdTrn1 = rd.GetNullableString("IDTRN1"),
                IdTrn2 = rd.GetNullableString("IDTRN2"),
                IdTrn3 = rd.GetNullableString("IDTRN3"),
                Monto1 = rd.GetField<decimal>("MONTO1"),
                Monto2 = rd.GetField<decimal>("MONTO2"),
                Monto3 = rd.GetField<decimal>("MONTO3"),
                PagadoTc = rd.GetField<decimal>("PAGADO_TC"),
                DevueltaEfectivo = rd.GetField<decimal>("DEVUELTA_EFECTIVO"),
                IdCompania = rd.GetNullableString("IDCOMPANIA"),
            });
        }
        return lista;
    }

    public IReadOnlyList<DesgloseTransferenciaDto> ObtenerDesgloseTransferencia(string? idCompania, DateTime inicio, DateTime fin)
    {
        var lista = new List<DesgloseTransferenciaDto>();
        const string sql = """
            SELECT CAJA, USUARIO, FECHA, TICKET, MONTO, BANCO, AUTORIZADO_POR
            FROM dbo.DESGLOCE_TRANF
            WHERE FECHA >= @inicio AND FECHA < @fin
              AND (@idCompania IS NULL OR IDCOMPANIA = @idCompania)
            ORDER BY CAJA, FECHA, TICKET
            """;
        using var cn = CrearConexion();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@inicio", inicio);
        cmd.Parameters.AddWithValue("@fin", fin);
        cmd.Parameters.AddWithValue("@idCompania", (object?)idCompania ?? DBNull.Value);
        cn.Open();
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new DesgloseTransferenciaDto
            {
                Caja = rd.GetNullableString("CAJA"),
                Usuario = rd.GetNullableString("USUARIO"),
                Fecha = rd.GetField<DateTime>("FECHA"),
                Ticket = rd.GetNullableString("TICKET"),
                Monto = rd.GetField<decimal>("MONTO"),
                Banco = rd.GetNullableString("BANCO"),
                AutorizadoPor = rd.GetNullableString("AUTORIZADO_POR"),
            });
        }
        return lista;
    }

    public bool TablaExiste(string nombreTabla)
    {
        const string sql = """
            SELECT COUNT(*)
            FROM INFORMATION_SCHEMA.TABLES
            WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = @nombre
            """;
        using var cn = CrearConexion();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@nombre", nombreTabla);
        cn.Open();
        return (int)cmd.ExecuteScalar()! > 0;
    }
}

internal static class DataReaderExtensions
{
    public static string? GetNullableString(this SqlDataReader rd, string nombre)
    {
        var idx = rd.GetOrdinal(nombre);
        if (rd.IsDBNull(idx)) return null;
        var val = rd.GetValue(idx);
        return Convert.ToString(val, System.Globalization.CultureInfo.InvariantCulture);
    }

    public static bool? GetNullableBoolean(this SqlDataReader rd, string nombre)
    {
        var idx = rd.GetOrdinal(nombre);
        if (rd.IsDBNull(idx)) return null;
        var val = rd.GetValue(idx);
        return Convert.ToBoolean(val, System.Globalization.CultureInfo.InvariantCulture);
    }

    public static T GetField<T>(this SqlDataReader rd, string nombre)
    {
        var idx = rd.GetOrdinal(nombre);
        if (rd.IsDBNull(idx)) return default!;
        var val = rd.GetValue(idx);
        return (T)Convert.ChangeType(val, typeof(T), System.Globalization.CultureInfo.InvariantCulture);
    }
}
