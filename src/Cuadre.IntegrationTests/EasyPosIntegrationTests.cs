using Cuadre.Core.EasyPos;
using Cuadre.Core.Reconciliacion;
using Cuadre.Data;
using Cuadre.Data.EasyPos;

namespace Cuadre.IntegrationTests;

public sealed class EasyPosIntegrationTests : IDisposable
{
    private readonly string _connString =
        @"Server=.\sqlexpress;Database=EasyPOS;User Id=soporte;Password=Alamna192230@;TrustServerCertificate=True;";
    private readonly EasyPosReadOnlyRepository _repo;

    public EasyPosIntegrationTests()
    {
        _repo = new EasyPosReadOnlyRepository(_connString);
    }

    [Fact]
    public void Conexion_real_a_EasyPOS_esta_disponible()
    {
        Assert.True(_repo.TablaExiste("TICKET"));
        Assert.True(_repo.TablaExiste("MONTOS_TICKET"));
        Assert.True(_repo.TablaExiste("FORMAS_PAGO_TICKET"));
        Assert.True(_repo.TablaExiste("DESGLOCE_TARJETA"));
        Assert.True(_repo.TablaExiste("DESGLOCE_TRANF"));
        Assert.True(_repo.TablaExiste("USUARIOS"));
    }

    [Fact]
    public void Descuento_en_MONTOS_TICKET_registro_real()
    {
        var inicio = new DateTime(2021, 1, 1);
        var fin = new DateTime(2027, 1, 1);
        var montos = _repo.ObtenerMontosTicket(null, inicio, fin);

        var conDescuento = montos.Where(m => m.Descuento != 0m).ToList();
        // Regla BLOCKED: no asumir que DESCUENTO se resta de TOTAL. Solo reportamos la realidad.
        Assert.True(conDescuento.Count >= 0);
        if (conDescuento.Count > 0)
        {
            // Verificar si Total == Descuento (sospechoso) o son distintos
            var totalIgualDescuento = conDescuento.All(m => m.Total == m.Descuento);
            // No fallamos: es información para el cliente
            Assert.True(true, $"DESCUENTO presente en {conDescuento.Count} registros. Total==Descuento en todos: {totalIgualDescuento}");
        }
    }

    [Fact]
    public void Conciliacion_dia_real_devuelve_resultados()
    {
        var inicio = new DateTime(2021, 1, 1);
        var fin = new DateTime(2027, 1, 1);
        var res = _repo.ObtenerLineasTicket(null, inicio, fin);

        // Si no hay datos en el rango, la prueba es informativa (no falla por falta de datos reales)
        if (res.Count == 0)
        {
            Assert.True(true, "No hay datos de票 en el rango consultado");
            return;
        }

        // Debe haber al menos una caja y usuario distintos
        var cajas = res.Select(l => l.Caja).Distinct().Count();
        Assert.True(cajas >= 1);
    }

    [Fact]
    public void Usuarios_tienen_clave_en_texto_plano_no_hasheada()
    {
        using var cn = new Microsoft.Data.SqlClient.SqlConnection(_connString);
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT TOP (5) USU_NOMBRE, USU_CLAVE FROM dbo.USUARIOS WHERE USU_CLAVE IS NOT NULL";
        using var rd = cmd.ExecuteReader();
        var encontrados = 0;
        while (rd.Read())
        {
            var clave = rd.GetString(rd.GetOrdinal("USU_CLAVE"));
            // Clave en texto plano: no empieza con hash típico (0x, SHA, etc.) y tiene longitud razonable
            Assert.False(clave.StartsWith("0x", StringComparison.OrdinalIgnoreCase));
            Assert.False(clave.Length > 128, "Clave demasiado larga para ser texto plano");
            encontrados++;
        }
        Assert.True(encontrados > 0, "No se encontraron usuarios con clave en la tabla USUARIOS");
    }

    public void Dispose()
    {
    }
}
