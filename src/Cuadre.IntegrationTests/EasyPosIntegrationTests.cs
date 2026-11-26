using Cuadre.Core.EasyPos;
using Cuadre.Data;
using Cuadre.Data.EasyPos;
using Microsoft.Data.SqlClient;

namespace Cuadre.IntegrationTests;

public sealed class EasyPosIntegrationTests
{
    private readonly EasyPosReadOnlyRepository? _repo;
    private readonly ReconciliacionService? _recon;

    public EasyPosIntegrationTests()
    {
        if (!ConexionPruebas.Disponible)
            return;

        _repo = new EasyPosReadOnlyRepository(ConexionPruebas.Cadena!);
        _recon = new ReconciliacionService(_repo);
    }

    [Fact]
    public void Conexion_real_a_EasyPOS_esta_disponible()
    {
        if (_repo is null) return;

        Assert.True(_repo.TablaExiste("TICKET"));
        Assert.True(_repo.TablaExiste("MONTOS_TICKET"));
        Assert.True(_repo.TablaExiste("FORMAS_PAGO_TICKET"));
        Assert.True(_repo.TablaExiste("DESGLOCE_TARJETA"));
        Assert.True(_repo.TablaExiste("DESGLOCE_TRANF"));
        Assert.True(_repo.TablaExiste("USUARIOS"));
    }

    [Fact]
    public void Conciliacion_de_un_dia_real_es_coherente()
    {
        if (_recon is null || ConexionPruebas.Cadena is null) return;

        var dia = DiaConDatos(ConexionPruebas.Cadena);
        if (dia is null)
            return;

        var res = _recon.ReconciliarDia(null, dia.Value, dia.Value.AddDays(1));

        Assert.Equal(res.TotalTickets, res.Tickets.Count);
        Assert.Equal(res.TotalTickets, res.TicketsCuadrados + res.TicketsConDiferencia);

        foreach (var ticket in res.Tickets.Where(t => t.Cuadrada))
        {
            Assert.Equal(0m, ticket.DiferenciaVentas);
            Assert.Equal(0m, ticket.DiferenciaCobro);
        }
    }

    [Fact]
    public void Usuarios_tienen_clave_en_texto_plano_no_hasheada()
    {
        if (ConexionPruebas.Cadena is null) return;

        using var cn = new SqlConnection(ConexionPruebas.Cadena);
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT TOP (5) IDUSUARIO, USU_NOMBRE, USU_CLAVE FROM dbo.USUARIOS WHERE USU_CLAVE IS NOT NULL";
        using var rd = cmd.ExecuteReader();

        var encontrados = 0;
        while (rd.Read())
        {
            var clave = rd.GetString(rd.GetOrdinal("USU_CLAVE"));
            Assert.False(clave.StartsWith("0x", StringComparison.OrdinalIgnoreCase));
            Assert.False(clave.Length > 128, "Clave demasiado larga para ser texto plano");
            encontrados++;
        }

        Assert.True(encontrados > 0, "No se encontraron usuarios con clave en la tabla USUARIOS");
    }

    private static DateTime? DiaConDatos(string cadena)
    {
        using var cn = new SqlConnection(cadena);
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT TOP 1 CAST(FECHA AS DATE) FROM dbo.TICKET ORDER BY FECHA DESC";
        var valor = cmd.ExecuteScalar();
        return valor is DateTime fecha ? fecha : null;
    }
}
