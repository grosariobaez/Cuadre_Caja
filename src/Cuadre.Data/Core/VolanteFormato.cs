using System.Globalization;

namespace Cuadre.Core;

public sealed record VolanteDatos(
    string Empresa,
    string? NumeroCuadre,
    DateTime Fecha,
    string Caja,
    string Turno,
    string Cajera,
    string Supervisor,
    decimal TotalFondo,
    decimal VentaBrutaLineas,
    decimal EfectivoNeto,
    decimal Tarjetas,
    decimal Transferencias,
    decimal Credito,
    decimal Otros,
    decimal TotalEntradas,
    decimal TotalDesembolsos,
    decimal TotalRetiros,
    decimal TotalEntregas,
    decimal EfectivoEsperado,
    decimal EfectivoContado,
    decimal Diferencia,
    string EstadoDiferencia,
    string Observaciones
);

public static class VolanteFormato
{
    private const int Ancho = 48;

    private static string Repetir(char c, int n) => new string(c, n);

    private static string Centro(string texto) =>
        texto.Length >= Ancho ? texto[..Ancho] : texto.PadLeft((Ancho + texto.Length) / 2).PadRight(Ancho);

    private static string Izquierda(string texto, int largo) =>
        texto.Length >= largo ? texto[..largo] : texto.PadRight(largo);

    private static string Derecha(decimal valor, int largo = 12) =>
        valor.ToString("0.00", CultureInfo.InvariantCulture).PadLeft(largo);

    public static string Generar(VolanteDatos d)
    {
        var lineas = new List<string>
        {
            Repetir('=', Ancho),
            Centro("CUADRE DE CAJA - VOLANTE"),
            Repetir('=', Ancho),
            string.Empty,
            Izquierda("Empresa: ", 12) + d.Empresa,
            Izquierda("Numero: ", 12) + (d.NumeroCuadre ?? "(por asignar)"),
            Izquierda("Fecha: ", 12) + d.Fecha.ToString("dd/MM/yyyy HH:mm"),
            Izquierda("Caja: ", 12) + d.Caja + "  Turno: " + d.Turno,
            Izquierda("Cajera: ", 12) + d.Cajera,
            Izquierda("Supervisor: ", 12) + d.Supervisor,
            Repetir('-', Ancho),
            "FONDO INICIAL:",
            Izquierda("  Total fondo: ", 16) + Derecha(d.TotalFondo),
            string.Empty,
            "VENTAS Y FORMAS DE PAGO:",
            Izquierda("  Venta bruta (líneas):", 26) + Derecha(d.VentaBrutaLineas),
            Izquierda("  Efectivo neto:        ", 26) + Derecha(d.EfectivoNeto),
            Izquierda("  Tarjetas:             ", 26) + Derecha(d.Tarjetas),
            Izquierda("  Transferencias:       ", 26) + Derecha(d.Transferencias),
            Izquierda("  Crédito:              ", 26) + Derecha(d.Credito),
            Izquierda("  Otros:                ", 26) + Derecha(d.Otros),
            string.Empty,
            "MOVIMIENTOS:",
            Izquierda("  Entradas:   ", 16) + Derecha(d.TotalEntradas),
            Izquierda("  Desembolsos:", 16) + Derecha(d.TotalDesembolsos),
            Izquierda("  Retiros:    ", 16) + Derecha(d.TotalRetiros),
            Izquierda("  Entregas:   ", 16) + Derecha(d.TotalEntregas),
            string.Empty,
            "EFECTIVO:",
            Izquierda("  Esperado:   ", 16) + Derecha(d.EfectivoEsperado),
            Izquierda("  Contado:    ", 16) + Derecha(d.EfectivoContado),
            Izquierda("  Diferencia: ", 16) + Derecha(d.Diferencia) + "  [" + d.EstadoDiferencia + "]",
            string.Empty,
            "OBSERVACIONES:",
            Izquierda("  ", 4) + (string.IsNullOrWhiteSpace(d.Observaciones) ? "-" : d.Observaciones),
            string.Empty,
            "ENTREGADO POR: " + Repetir('_', 18) + "   (Cajera)",
            "RECIBIDO POR:  " + Repetir('_', 16) + "   (Supervisor)",
            string.Empty,
            Repetir('=', Ancho),
        };
        return string.Join("\n", lineas);
    }
}
