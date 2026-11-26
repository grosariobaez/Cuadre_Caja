using System.Globalization;
using Cuadre.Core;
using Microsoft.Data.SqlClient;

namespace Cuadre.Data.Persistencia;

public sealed class CuadreWriteRepository : ICuadreWriteRepository
{
    private readonly CuadreConnection _conn;

    public CuadreWriteRepository(CuadreConnection conn)
    {
        _conn = conn ?? throw new ArgumentNullException(nameof(conn));
        EnsureSchema();
    }

    private void EnsureSchema()
    {
        using var cn = _conn.Crear();
        cn.Open();

        using (var schemaCmd = cn.CreateCommand())
        {
            schemaCmd.CommandText =
                "IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = N'Cuadre') EXEC('CREATE SCHEMA Cuadre');";
            schemaCmd.ExecuteNonQuery();
        }

        const string script = """
            IF OBJECT_ID(N'Cuadre.SesionesCaja', N'U') IS NULL
            CREATE TABLE Cuadre.SesionesCaja (
              Id INT IDENTITY(1,1) PRIMARY KEY,
              Empresa NVARCHAR(100) NOT NULL,
              FechaOperativa DATETIME2 NOT NULL,
              Turno NVARCHAR(50) NOT NULL,
              Caja NVARCHAR(50) NOT NULL,
              Cajera NVARCHAR(100) NOT NULL,
              Supervisor NVARCHAR(100) NOT NULL,
              FechaApertura DATETIME2 NOT NULL,
              TotalFondo DECIMAL(18,2) NOT NULL,
              Estado INT NOT NULL,
              UsuarioId NVARCHAR(100) NULL
            );
            IF OBJECT_ID(N'Cuadre.DenominacionesFondo', N'U') IS NULL
            CREATE TABLE Cuadre.DenominacionesFondo (
              Id INT IDENTITY(1,1) PRIMARY KEY,
              SesionCajaId INT NOT NULL REFERENCES Cuadre.SesionesCaja(Id),
              ValorDenominacion DECIMAL(18,2) NOT NULL,
              Cantidad INT NOT NULL
            );
            IF OBJECT_ID(N'Cuadre.MovimientosCaja', N'U') IS NULL
            CREATE TABLE Cuadre.MovimientosCaja (
              Id INT IDENTITY(1,1) PRIMARY KEY,
              SesionCajaId INT NOT NULL REFERENCES Cuadre.SesionesCaja(Id),
              Tipo INT NOT NULL,
              Importe DECIMAL(18,2) NOT NULL,
              Concepto NVARCHAR(500) NOT NULL,
              Usuario NVARCHAR(100) NOT NULL,
              FechaHora DATETIME2 NOT NULL,
              AutorizadoPor NVARCHAR(100) NULL
            );
            IF OBJECT_ID(N'Cuadre.Cuadres', N'U') IS NULL
            CREATE TABLE Cuadre.Cuadres (
              Id INT IDENTITY(1,1) PRIMARY KEY,
              SesionCajaId INT NOT NULL REFERENCES Cuadre.SesionesCaja(Id),
              NumeroCuadre NVARCHAR(50) NOT NULL UNIQUE,
              FechaCierre DATETIME2 NOT NULL,
              VentaBrutaLineas DECIMAL(18,2) NOT NULL,
              EfectivoNeto DECIMAL(18,2) NOT NULL,
              Tarjetas DECIMAL(18,2) NOT NULL,
              Transferencias DECIMAL(18,2) NOT NULL,
              Credito DECIMAL(18,2) NOT NULL,
              Otros DECIMAL(18,2) NOT NULL,
              EfectivoEsperado DECIMAL(18,2) NOT NULL,
              EfectivoContado DECIMAL(18,2) NOT NULL,
              TipoDiferencia INT NOT NULL,
              Observaciones NVARCHAR(1000) NULL,
              EntregadoPor NVARCHAR(100) NOT NULL,
              RecibidoPor NVARCHAR(100) NOT NULL,
              Estado INT NOT NULL,
              FechaAprobacion DATETIME2 NULL,
              AprobadoPor NVARCHAR(100) NULL
            );
            IF OBJECT_ID(N'Cuadre.Auditoria', N'U') IS NULL
            CREATE TABLE Cuadre.Auditoria (
              Id INT IDENTITY(1,1) PRIMARY KEY,
              Accion NVARCHAR(100) NOT NULL,
              Entidad NVARCHAR(100) NOT NULL,
              EntidadId NVARCHAR(100) NULL,
              Usuario NVARCHAR(100) NOT NULL,
              FechaHora DATETIME2 NOT NULL,
              Detalle NVARCHAR(1000) NULL
            );
            """;

        using var cmd = cn.CreateCommand();
        cmd.CommandText = script;
        cmd.ExecuteNonQuery();
    }

    public int AbrirSesion(SesionCaja sesion, IReadOnlyList<DenominacionFondo> denominaciones)
    {
        using var cn = _conn.Crear();
        cn.Open();
        using var tx = cn.BeginTransaction(System.Data.IsolationLevel.Serializable);
        try
        {
            using (var existe = cn.CreateCommand())
            {
                existe.Transaction = tx;
                existe.CommandText = @"
                    SELECT COUNT(*)
                    FROM Cuadre.SesionesCaja WITH (UPDLOCK, HOLDLOCK)
                    WHERE Caja = @caja AND Turno = @turno AND CAST(FechaOperativa AS DATE) = @fecha AND Estado = @estado";
                existe.Parameters.AddWithValue("@caja", sesion.Caja);
                existe.Parameters.AddWithValue("@turno", sesion.Turno);
                existe.Parameters.AddWithValue("@fecha", sesion.FechaOperativa.Date);
                existe.Parameters.AddWithValue("@estado", (int)EstadoSesion.Abierta);
                var abiertas = Convert.ToInt32(existe.ExecuteScalar(), CultureInfo.InvariantCulture);
                if (abiertas > 0)
                    throw new InvalidOperationException("Ya existe una sesión abierta para esta caja y turno.");
            }

            using var cmd = cn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"
                INSERT INTO Cuadre.SesionesCaja (Empresa, FechaOperativa, Turno, Caja, Cajera, Supervisor, FechaApertura, TotalFondo, Estado, UsuarioId)
                OUTPUT INSERTED.Id
                VALUES (@empresa, @fechaOp, @turno, @caja, @cajera, @supervisor, @fechaApertura, @totalFondo, @estado, @usuarioId)";
            cmd.Parameters.AddWithValue("@empresa", sesion.Empresa);
            cmd.Parameters.AddWithValue("@fechaOp", sesion.FechaOperativa);
            cmd.Parameters.AddWithValue("@turno", sesion.Turno);
            cmd.Parameters.AddWithValue("@caja", sesion.Caja);
            cmd.Parameters.AddWithValue("@cajera", sesion.Cajera);
            cmd.Parameters.AddWithValue("@supervisor", sesion.Supervisor);
            cmd.Parameters.AddWithValue("@fechaApertura", sesion.FechaApertura);
            cmd.Parameters.AddWithValue("@totalFondo", sesion.TotalFondo);
            cmd.Parameters.AddWithValue("@estado", (int)sesion.Estado);
            cmd.Parameters.AddWithValue("@usuarioId", (object?)sesion.UsuarioId ?? DBNull.Value);
            var id = (int)cmd.ExecuteScalar()!;

            foreach (var d in denominaciones)
            {
                using var cmdd = cn.CreateCommand();
                cmdd.Transaction = tx;
                cmdd.CommandText = @"
                    INSERT INTO Cuadre.DenominacionesFondo (SesionCajaId, ValorDenominacion, Cantidad)
                    VALUES (@sid, @valor, @cant)";
                cmdd.Parameters.AddWithValue("@sid", id);
                cmdd.Parameters.AddWithValue("@valor", d.ValorDenominacion);
                cmdd.Parameters.AddWithValue("@cant", d.Cantidad);
                cmdd.ExecuteNonQuery();
            }

            tx.Commit();
            Auditar("ABRIR_SESION", "SesionCaja", id.ToString(CultureInfo.InvariantCulture), sesion.UsuarioId ?? "sistema", $"Caja={sesion.Caja} Turno={sesion.Turno} Fondo={sesion.TotalFondo}");
            return id;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void RegistrarMovimiento(MovimientoCaja movimiento)
    {
        using var cn = _conn.Crear();
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO Cuadre.MovimientosCaja (SesionCajaId, Tipo, Importe, Concepto, Usuario, FechaHora, AutorizadoPor)
            VALUES (@sid, @tipo, @importe, @concepto, @usuario, @fechaHora, @autorizado)";
        cmd.Parameters.AddWithValue("@sid", movimiento.SesionCajaId);
        cmd.Parameters.AddWithValue("@tipo", (int)movimiento.Tipo);
        cmd.Parameters.AddWithValue("@importe", movimiento.Importe);
        cmd.Parameters.AddWithValue("@concepto", movimiento.Concepto);
        cmd.Parameters.AddWithValue("@usuario", movimiento.Usuario);
        cmd.Parameters.AddWithValue("@fechaHora", movimiento.FechaHora);
        cmd.Parameters.AddWithValue("@autorizado", (object?)movimiento.AutorizadoPor ?? DBNull.Value);
        cmd.ExecuteNonQuery();
        Auditar("REGISTRAR_MOVIMIENTO", "MovimientoCaja", null, movimiento.Usuario, $"{movimiento.Tipo} {movimiento.Importe}: {movimiento.Concepto}");
    }

    public int GuardarCuadre(Cuadre cuadre)
    {
        cuadre.TipoDiferencia = CalcularTipoDiferencia(cuadre.Diferencia);

        using var cn = _conn.Crear();
        cn.Open();
        using var tx = cn.BeginTransaction(System.Data.IsolationLevel.Serializable);
        try
        {
            using (var dup = cn.CreateCommand())
            {
                dup.Transaction = tx;
                dup.CommandText = "SELECT COUNT(*) FROM Cuadre.Cuadres WITH (UPDLOCK, HOLDLOCK) WHERE SesionCajaId = @sid";
                dup.Parameters.AddWithValue("@sid", cuadre.SesionCajaId);
                var existentes = Convert.ToInt32(dup.ExecuteScalar(), CultureInfo.InvariantCulture);
                if (existentes > 0)
                    throw new InvalidOperationException("La sesión ya tiene un cuadre registrado.");
            }

            if (string.IsNullOrWhiteSpace(cuadre.NumeroCuadre))
                cuadre.NumeroCuadre = GenerarNumeroCuadre(cn, tx, cuadre.SesionCajaId);

            using var cmd = cn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"
                INSERT INTO Cuadre.Cuadres (SesionCajaId, NumeroCuadre, FechaCierre, VentaBrutaLineas, EfectivoNeto, Tarjetas, Transferencias, Credito, Otros,
                                            EfectivoEsperado, EfectivoContado, TipoDiferencia, Observaciones, EntregadoPor, RecibidoPor, Estado, FechaAprobacion, AprobadoPor)
                OUTPUT INSERTED.Id
                VALUES (@sid, @num, @fechaCierre, @venta, @efectivoNeto, @tarjetas, @transferencias, @credito, @otros,
                        @efectivoEsperado, @efectivoContado, @tipoDif, @obs, @entregado, @recibido, @estado, @fechaApr, @aprobado)";
            cmd.Parameters.AddWithValue("@sid", cuadre.SesionCajaId);
            cmd.Parameters.AddWithValue("@num", cuadre.NumeroCuadre);
            cmd.Parameters.AddWithValue("@fechaCierre", cuadre.FechaCierre);
            cmd.Parameters.AddWithValue("@venta", cuadre.VentaBrutaLineas);
            cmd.Parameters.AddWithValue("@efectivoNeto", cuadre.EfectivoNeto);
            cmd.Parameters.AddWithValue("@tarjetas", cuadre.Tarjetas);
            cmd.Parameters.AddWithValue("@transferencias", cuadre.Transferencias);
            cmd.Parameters.AddWithValue("@credito", cuadre.Credito);
            cmd.Parameters.AddWithValue("@otros", cuadre.Otros);
            cmd.Parameters.AddWithValue("@efectivoEsperado", cuadre.EfectivoEsperado);
            cmd.Parameters.AddWithValue("@efectivoContado", cuadre.EfectivoContado);
            cmd.Parameters.AddWithValue("@tipoDif", (int)cuadre.TipoDiferencia);
            cmd.Parameters.AddWithValue("@obs", (object?)cuadre.Observaciones ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@entregado", cuadre.EntregadoPor);
            cmd.Parameters.AddWithValue("@recibido", cuadre.RecibidoPor);
            cmd.Parameters.AddWithValue("@estado", (int)cuadre.Estado);
            cmd.Parameters.AddWithValue("@fechaApr", (object?)cuadre.FechaAprobacion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@aprobado", (object?)cuadre.AprobadoPor ?? DBNull.Value);
            var id = (int)cmd.ExecuteScalar()!;

            using var cmd2 = cn.CreateCommand();
            cmd2.Transaction = tx;
            cmd2.CommandText = "UPDATE Cuadre.SesionesCaja SET Estado = @estado WHERE Id = @sid";
            cmd2.Parameters.AddWithValue("@estado", (int)EstadoSesion.Cerrada);
            cmd2.Parameters.AddWithValue("@sid", cuadre.SesionCajaId);
            cmd2.ExecuteNonQuery();

            tx.Commit();
            Auditar("GUARDAR_CUADRE", "Cuadre", id.ToString(CultureInfo.InvariantCulture), cuadre.EntregadoPor, $"Num={cuadre.NumeroCuadre} Diferencia={cuadre.Diferencia}");
            return id;
        }
        catch (SqlException ex) when (ex.Number == 2627)
        {
            tx.Rollback();
            throw new InvalidOperationException("El número de cuadre ya existe.", ex);
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public Cuadre? ObtenerCuadre(int id)
    {
        using var cn = _conn.Crear();
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT c.*, s.Caja FROM Cuadre.Cuadres c JOIN Cuadre.SesionesCaja s ON c.SesionCajaId = s.Id WHERE c.Id = @id";
        cmd.Parameters.AddWithValue("@id", id);
        using var rd = cmd.ExecuteReader();
        if (!rd.Read()) return null;
        return LeerCuadre(rd);
    }

    public IReadOnlyList<Cuadre> ObtenerCuadresPendientes()
    {
        var lista = new List<Cuadre>();
        using var cn = _conn.Crear();
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT c.*, s.Caja FROM Cuadre.Cuadres c JOIN Cuadre.SesionesCaja s ON c.SesionCajaId = s.Id WHERE c.Estado = @estado ORDER BY c.FechaCierre DESC";
        cmd.Parameters.AddWithValue("@estado", (int)EstadoCuadre.Pendiente);
        using var rd = cmd.ExecuteReader();
        while (rd.Read()) lista.Add(LeerCuadre(rd));
        return lista;
    }

    public IReadOnlyList<Cuadre> ObtenerCuadresAprobados(DateTime inicio, DateTime fin, string? caja = null)
    {
        var lista = new List<Cuadre>();
        using var cn = _conn.Crear();
        cn.Open();
        using var cmd = cn.CreateCommand();
        var sql = "SELECT c.*, s.Caja FROM Cuadre.Cuadres c JOIN Cuadre.SesionesCaja s ON c.SesionCajaId = s.Id WHERE c.Estado = @estado AND c.FechaCierre >= @inicio AND c.FechaCierre < @fin";
        if (!string.IsNullOrWhiteSpace(caja))
        {
            sql += " AND s.Caja = @caja";
            cmd.Parameters.AddWithValue("@caja", caja);
        }
        sql += " ORDER BY c.FechaCierre DESC";
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@estado", (int)EstadoCuadre.Aprobado);
        cmd.Parameters.AddWithValue("@inicio", inicio);
        cmd.Parameters.AddWithValue("@fin", fin);
        using var rd = cmd.ExecuteReader();
        while (rd.Read()) lista.Add(LeerCuadre(rd));
        return lista;
    }

    public void AprobarCuadre(int cuadreId, string aprobadoPor, DateTime fecha)
    {
        using var cn = _conn.Crear();
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = "UPDATE Cuadre.Cuadres SET Estado = @estado, FechaAprobacion = @fecha, AprobadoPor = @aprobado WHERE Id = @id";
        cmd.Parameters.AddWithValue("@estado", (int)EstadoCuadre.Aprobado);
        cmd.Parameters.AddWithValue("@fecha", fecha);
        cmd.Parameters.AddWithValue("@aprobado", aprobadoPor);
        cmd.Parameters.AddWithValue("@id", cuadreId);
        cmd.ExecuteNonQuery();
        Auditar("APROBAR_CUADRE", "Cuadre", cuadreId.ToString(CultureInfo.InvariantCulture), aprobadoPor, null);
    }

    public void RechazarCuadre(int cuadreId, string aprobadoPor, string motivo)
    {
        using var cn = _conn.Crear();
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = "UPDATE Cuadre.Cuadres SET Estado = @estado WHERE Id = @id";
        cmd.Parameters.AddWithValue("@estado", (int)EstadoCuadre.Rechazado);
        cmd.Parameters.AddWithValue("@id", cuadreId);
        cmd.ExecuteNonQuery();
        Auditar("RECHAZAR_CUADRE", "Cuadre", cuadreId.ToString(CultureInfo.InvariantCulture), aprobadoPor, motivo);
    }

    public bool SesionAbiertaParaCajaTurno(string caja, string turno, DateTime fecha)
    {
        using var cn = _conn.Crear();
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = @"SELECT COUNT(*) FROM Cuadre.SesionesCaja WHERE Caja = @caja AND Turno = @turno AND CAST(FechaOperativa AS DATE) = @fecha AND Estado = @estado";
        cmd.Parameters.AddWithValue("@caja", caja);
        cmd.Parameters.AddWithValue("@turno", turno);
        cmd.Parameters.AddWithValue("@fecha", fecha.Date);
        cmd.Parameters.AddWithValue("@estado", (int)EstadoSesion.Abierta);
        return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) > 0;
    }

    public SesionCaja? ObtenerSesionAbierta(string caja, string turno, DateTime fecha)
    {
        using var cn = _conn.Crear();
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = @"SELECT * FROM Cuadre.SesionesCaja WHERE Caja = @caja AND Turno = @turno AND CAST(FechaOperativa AS DATE) = @fecha AND Estado = @estado";
        cmd.Parameters.AddWithValue("@caja", caja);
        cmd.Parameters.AddWithValue("@turno", turno);
        cmd.Parameters.AddWithValue("@fecha", fecha.Date);
        cmd.Parameters.AddWithValue("@estado", (int)EstadoSesion.Abierta);
        using var rd = cmd.ExecuteReader();
        if (!rd.Read()) return null;
        return LeerSesion(rd);
    }

    public IReadOnlyList<DenominacionFondo> ObtenerDenominacionesSesion(int sesionId)
    {
        var lista = new List<DenominacionFondo>();
        using var cn = _conn.Crear();
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Cuadre.DenominacionesFondo WHERE SesionCajaId = @sid ORDER BY Id";
        cmd.Parameters.AddWithValue("@sid", sesionId);
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new DenominacionFondo
            {
                Id = rd.GetInt32(rd.GetOrdinal("Id")),
                SesionCajaId = rd.GetInt32(rd.GetOrdinal("SesionCajaId")),
                ValorDenominacion = rd.GetDecimal(rd.GetOrdinal("ValorDenominacion")),
                Cantidad = rd.GetInt32(rd.GetOrdinal("Cantidad")),
            });
        }
        return lista;
    }

    public IReadOnlyList<MovimientoCaja> ObtenerMovimientosSesion(int sesionId)
    {
        var lista = new List<MovimientoCaja>();
        using var cn = _conn.Crear();
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Cuadre.MovimientosCaja WHERE SesionCajaId = @sid ORDER BY FechaHora";
        cmd.Parameters.AddWithValue("@sid", sesionId);
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new MovimientoCaja
            {
                Id = rd.GetInt32(rd.GetOrdinal("Id")),
                SesionCajaId = rd.GetInt32(rd.GetOrdinal("SesionCajaId")),
                Tipo = (TipoMovimiento)rd.GetInt32(rd.GetOrdinal("Tipo")),
                Importe = rd.GetDecimal(rd.GetOrdinal("Importe")),
                Concepto = rd.GetString(rd.GetOrdinal("Concepto")),
                Usuario = rd.GetString(rd.GetOrdinal("Usuario")),
                FechaHora = rd.GetDateTime(rd.GetOrdinal("FechaHora")),
                AutorizadoPor = rd.IsDBNull(rd.GetOrdinal("AutorizadoPor")) ? null : rd.GetString(rd.GetOrdinal("AutorizadoPor")),
            });
        }
        return lista;
    }

    public void Auditar(string accion, string entidad, string? entidadId, string usuario, string? detalle)
    {
        using var cn = _conn.Crear();
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO Cuadre.Auditoria (Accion, Entidad, EntidadId, Usuario, FechaHora, Detalle)
            VALUES (@accion, @entidad, @entidadId, @usuario, @fecha, @detalle)";
        cmd.Parameters.AddWithValue("@accion", accion);
        cmd.Parameters.AddWithValue("@entidad", entidad);
        cmd.Parameters.AddWithValue("@entidadId", (object?)entidadId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@usuario", usuario);
        cmd.Parameters.AddWithValue("@fecha", DateTime.Now);
        cmd.Parameters.AddWithValue("@detalle", (object?)detalle ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public IReadOnlyList<AuditoriaEntry> ObtenerAuditoria(DateTime inicio, DateTime fin)
    {
        var lista = new List<AuditoriaEntry>();
        using var cn = _conn.Crear();
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Cuadre.Auditoria WHERE FechaHora >= @inicio AND FechaHora < @fin ORDER BY FechaHora DESC";
        cmd.Parameters.AddWithValue("@inicio", inicio);
        cmd.Parameters.AddWithValue("@fin", fin);
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new AuditoriaEntry
            {
                Id = rd.GetInt32(rd.GetOrdinal("Id")),
                Accion = rd.GetString(rd.GetOrdinal("Accion")),
                Entidad = rd.GetString(rd.GetOrdinal("Entidad")),
                EntidadId = rd.IsDBNull(rd.GetOrdinal("EntidadId")) ? null : rd.GetString(rd.GetOrdinal("EntidadId")),
                Usuario = rd.GetString(rd.GetOrdinal("Usuario")),
                FechaHora = rd.GetDateTime(rd.GetOrdinal("FechaHora")),
                Detalle = rd.IsDBNull(rd.GetOrdinal("Detalle")) ? null : rd.GetString(rd.GetOrdinal("Detalle")),
            });
        }
        return lista;
    }

    private static Cuadre LeerCuadre(SqlDataReader rd)
    {
        return new Cuadre
        {
            Id = rd.GetInt32(rd.GetOrdinal("Id")),
            SesionCajaId = rd.GetInt32(rd.GetOrdinal("SesionCajaId")),
            Caja = rd.IsDBNull(rd.GetOrdinal("Caja")) ? null : rd.GetString(rd.GetOrdinal("Caja")),
            NumeroCuadre = rd.GetString(rd.GetOrdinal("NumeroCuadre")),
            FechaCierre = rd.GetDateTime(rd.GetOrdinal("FechaCierre")),
            VentaBrutaLineas = rd.GetDecimal(rd.GetOrdinal("VentaBrutaLineas")),
            EfectivoNeto = rd.GetDecimal(rd.GetOrdinal("EfectivoNeto")),
            Tarjetas = rd.GetDecimal(rd.GetOrdinal("Tarjetas")),
            Transferencias = rd.GetDecimal(rd.GetOrdinal("Transferencias")),
            Credito = rd.GetDecimal(rd.GetOrdinal("Credito")),
            Otros = rd.GetDecimal(rd.GetOrdinal("Otros")),
            EfectivoEsperado = rd.GetDecimal(rd.GetOrdinal("EfectivoEsperado")),
            EfectivoContado = rd.GetDecimal(rd.GetOrdinal("EfectivoContado")),
            TipoDiferencia = (TipoDiferencia)rd.GetInt32(rd.GetOrdinal("TipoDiferencia")),
            Observaciones = rd.IsDBNull(rd.GetOrdinal("Observaciones")) ? null : rd.GetString(rd.GetOrdinal("Observaciones")),
            EntregadoPor = rd.GetString(rd.GetOrdinal("EntregadoPor")),
            RecibidoPor = rd.GetString(rd.GetOrdinal("RecibidoPor")),
            Estado = (EstadoCuadre)rd.GetInt32(rd.GetOrdinal("Estado")),
            FechaAprobacion = rd.IsDBNull(rd.GetOrdinal("FechaAprobacion")) ? null : rd.GetDateTime(rd.GetOrdinal("FechaAprobacion")),
            AprobadoPor = rd.IsDBNull(rd.GetOrdinal("AprobadoPor")) ? null : rd.GetString(rd.GetOrdinal("AprobadoPor")),
        };
    }

    private static SesionCaja LeerSesion(SqlDataReader rd)
    {
        return new SesionCaja
        {
            Id = rd.GetInt32(rd.GetOrdinal("Id")),
            Empresa = rd.GetString(rd.GetOrdinal("Empresa")),
            FechaOperativa = rd.GetDateTime(rd.GetOrdinal("FechaOperativa")),
            Turno = rd.GetString(rd.GetOrdinal("Turno")),
            Caja = rd.GetString(rd.GetOrdinal("Caja")),
            Cajera = rd.GetString(rd.GetOrdinal("Cajera")),
            Supervisor = rd.GetString(rd.GetOrdinal("Supervisor")),
            FechaApertura = rd.GetDateTime(rd.GetOrdinal("FechaApertura")),
            TotalFondo = rd.GetDecimal(rd.GetOrdinal("TotalFondo")),
            Estado = (EstadoSesion)rd.GetInt32(rd.GetOrdinal("Estado")),
            UsuarioId = rd.IsDBNull(rd.GetOrdinal("UsuarioId")) ? null : rd.GetString(rd.GetOrdinal("UsuarioId")),
        };
    }

    private static TipoDiferencia CalcularTipoDiferencia(decimal diferencia)
    {
        if (Moneda.EsCero(diferencia)) return TipoDiferencia.Ninguna;
        return diferencia > 0 ? TipoDiferencia.Sobrante : TipoDiferencia.Faltante;
    }

    private static string GenerarNumeroCuadre(SqlConnection cn, SqlTransaction tx, int sesionId)
    {
        using var cmd = cn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT TOP 1 FechaCierre FROM Cuadre.Cuadres WHERE SesionCajaId = @sid ORDER BY Id DESC";
        cmd.Parameters.AddWithValue("@sid", sesionId);
        var fechaObj = cmd.ExecuteScalar();
        var fecha = fechaObj as DateTime? ?? DateTime.Now;
        var fechaStr = fecha.ToString("yyMMdd");
        using var cmd2 = cn.CreateCommand();
        cmd2.Transaction = tx;
        cmd2.CommandText = "SELECT COUNT(*) FROM Cuadre.Cuadres WITH (UPDLOCK, HOLDLOCK) WHERE NumeroCuadre LIKE @pat";
        cmd2.Parameters.AddWithValue("@pat", $"CU-{fechaStr}-%");
        var seq = Convert.ToInt32(cmd2.ExecuteScalar(), CultureInfo.InvariantCulture) + 1;
        return $"CU-{fechaStr}-{seq:D3}";
    }
}
