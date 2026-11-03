namespace Cuadre.Core;

public enum Rol { Cajera, Supervisor }

public enum EstadoCuadre { Abierto, EnProceso, Pendiente, Cuadrado, Sobrante, Faltante, Aprobado, Rechazado, Cerrado }

public enum TipoMovimiento { Apertura, Desembolso, Retiro, EntradaExtraordinaria, EntregaEfectivo }

public enum MedioPago { Efectivo, Tarjeta, Transferencia, Credito, Otro }

public enum TipoDiferencia { Ninguna, Sobrante, Faltante }

public static class Moneda
{
    public const decimal Cero = 0m;
    public const decimal Tolerancia = 0.005m;
    public static bool EsCero(decimal valor) => Math.Abs(valor) <= Tolerancia;
    public static decimal Redondear(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}
