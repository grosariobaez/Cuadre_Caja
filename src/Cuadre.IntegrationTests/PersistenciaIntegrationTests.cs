using Cuadre.Core;
using Cuadre.Data.Persistencia;
using Microsoft.Data.SqlClient;

namespace Cuadre.IntegrationTests;

public sealed class PersistenciaIntegrationTests
{
    [Fact]
    public void Ciclo_completo_sesion_movimientos_y_cuadre()
    {
        if (!ConexionPruebas.Disponible) return;

        var repo = new CuadreWriteRepository(new CuadreConnection(ConexionPruebas.Cadena!));
        var caja = "TST" + Guid.NewGuid().ToString("N")[..8];
        var sesion = new SesionCaja
        {
            Empresa = "EMPRESA_TEST",
            FechaOperativa = DateTime.Today,
            Turno = "TT",
            Caja = caja,
            Cajera = "CAJERA_TEST",
            Supervisor = "SUPERVISOR_TEST",
            FechaApertura = DateTime.Now,
            TotalFondo = 200m,
            Estado = EstadoSesion.Abierta,
            UsuarioId = "1",
        };

        try
        {
            var sesionId = repo.AbrirSesion(sesion, new[]
            {
                new DenominacionFondo { ValorDenominacion = 100m, Cantidad = 2 },
            });

            Assert.True(sesionId > 0);
            Assert.True(repo.SesionAbiertaParaCajaTurno(caja, "TT", sesion.FechaOperativa));

            var denominaciones = repo.ObtenerDenominacionesSesion(sesionId);
            var denominacion = Assert.Single(denominaciones);
            Assert.Equal(100m, denominacion.ValorDenominacion);
            Assert.Equal(2, denominacion.Cantidad);

            Assert.Throws<InvalidOperationException>(() =>
                repo.AbrirSesion(ClonarSesion(sesion), Array.Empty<DenominacionFondo>()));

            repo.RegistrarMovimiento(new MovimientoCaja
            {
                SesionCajaId = sesionId,
                Tipo = TipoMovimiento.Desembolso,
                Importe = 15m,
                Concepto = "Prueba",
                Usuario = "CAJERA_TEST",
                FechaHora = DateTime.Now,
            });

            var movimientos = repo.ObtenerMovimientosSesion(sesionId);
            Assert.Single(movimientos);
            Assert.Equal(15m, movimientos[0].Importe);

            var cuadre = new Cuadre.Data.Persistencia.Cuadre
            {
                SesionCajaId = sesionId,
                FechaCierre = DateTime.Now,
                VentaBrutaLineas = 100m,
                EfectivoNeto = 50m,
                EfectivoEsperado = 235m,
                EfectivoContado = 235m,
                EntregadoPor = "CAJERA_TEST",
                RecibidoPor = "SUPERVISOR_TEST",
                Estado = EstadoCuadre.Pendiente,
            };

            var cuadreId = repo.GuardarCuadre(cuadre);
            Assert.True(cuadreId > 0);
            Assert.False(string.IsNullOrWhiteSpace(cuadre.NumeroCuadre));

            Assert.Throws<InvalidOperationException>(() => repo.GuardarCuadre(new Cuadre.Data.Persistencia.Cuadre
            {
                SesionCajaId = sesionId,
                FechaCierre = DateTime.Now,
                EntregadoPor = "CAJERA_TEST",
                RecibidoPor = "SUPERVISOR_TEST",
                Estado = EstadoCuadre.Pendiente,
            }));

            var pendiente = repo.ObtenerCuadresPendientes().Single(c => c.Id == cuadreId);
            Assert.Equal(caja, pendiente.Caja);

            repo.AprobarCuadre(cuadreId, "SUPERVISOR_TEST", DateTime.Now);

            var aprobados = repo.ObtenerCuadresAprobados(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(1), caja);
            Assert.Contains(aprobados, c => c.Id == cuadreId && c.Caja == caja);
        }
        finally
        {
            LimpiarCaja(ConexionPruebas.Cadena!, caja);
        }
    }

    private static SesionCaja ClonarSesion(SesionCaja origen) => new()
    {
        Empresa = origen.Empresa,
        FechaOperativa = origen.FechaOperativa,
        Turno = origen.Turno,
        Caja = origen.Caja,
        Cajera = origen.Cajera,
        Supervisor = origen.Supervisor,
        FechaApertura = DateTime.Now,
        TotalFondo = origen.TotalFondo,
        Estado = EstadoSesion.Abierta,
        UsuarioId = origen.UsuarioId,
    };

    private static void LimpiarCaja(string cadena, string caja)
    {
        using var cn = new SqlConnection(cadena);
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            DELETE a FROM Cuadre.Auditoria a
            WHERE a.Entidad = 'Cuadre'
              AND a.EntidadId IN (
                  SELECT CAST(c.Id AS NVARCHAR(20))
                  FROM Cuadre.Cuadres c
                  JOIN Cuadre.SesionesCaja s ON s.Id = c.SesionCajaId
                  WHERE s.Caja = @caja);

            DELETE c FROM Cuadre.Cuadres c
            JOIN Cuadre.SesionesCaja s ON s.Id = c.SesionCajaId
            WHERE s.Caja = @caja;

            DELETE m FROM Cuadre.MovimientosCaja m
            JOIN Cuadre.SesionesCaja s ON s.Id = m.SesionCajaId
            WHERE s.Caja = @caja;

            DELETE d FROM Cuadre.DenominacionesFondo d
            JOIN Cuadre.SesionesCaja s ON s.Id = d.SesionCajaId
            WHERE s.Caja = @caja;

            DELETE s FROM Cuadre.SesionesCaja s WHERE s.Caja = @caja;
            """;
        cmd.Parameters.AddWithValue("@caja", caja);
        cmd.ExecuteNonQuery();
    }
}
