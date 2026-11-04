using Cuadre.Core;

namespace Cuadre.Tests;

public class VolanteFormatoTests
{
    private static VolanteDatos Datos() => new(
        Empresa: "EMPRESA TEST",
        NumeroCuadre: "CU-260115-001",
        Fecha: new DateTime(2026, 1, 15, 14, 30, 0),
        Caja: "C1",
        Turno: "M",
        Cajera: "CAJERA_01",
        Supervisor: "SUP_01",
        TotalFondo: 100000m,
        VentaBrutaLineas: 250000m,
        EfectivoNeto: 150000m,
        Tarjetas: 80000m,
        Transferencias: 20000m,
        Credito: 0m,
        Otros: 0m,
        TotalEntradas: 0m,
        TotalDesembolsos: 15000m,
        TotalRetiros: 0m,
        TotalEntregas: 0m,
        EfectivoEsperado: 135000m,
        EfectivoContado: 135500m,
        Diferencia: 500m,
        EstadoDiferencia: "SOBRANTE 500.00",
        Observaciones: "Prueba de volante"
    );

    [Fact]
    public void Genera_volante_con_encabezado_y_pie()
    {
        var texto = VolanteFormato.Generar(Datos());

        Assert.Contains("CUADRE DE CAJA - VOLANTE", texto);
        Assert.Contains("EMPRESA TEST", texto);
        Assert.Contains("CU-260115-001", texto);
        Assert.Contains("ENTREGADO POR:", texto);
        Assert.Contains("RECIBIDO POR:", texto);
    }

    [Fact]
    public void Lineas_no_exceden_ancho_48()
    {
        var texto = VolanteFormato.Generar(Datos());
        foreach (var linea in texto.Split('\n'))
        {
            Assert.True(linea.Length <= 48, $"Línea excede 48 ({linea.Length}): {linea}");
        }
    }

    [Fact]
    public void Muestra_valores_monetarios_formateados()
    {
        var texto = VolanteFormato.Generar(Datos());

        Assert.Contains("100000.00", texto); // fondo
        Assert.Contains("250000.00", texto); // venta
        Assert.Contains("150000.00", texto); // efectivo
        Assert.Contains("500.00", texto);    // diferencia
    }

    [Fact]
    public void Muestra_estado_diferencia()
    {
        var texto = VolanteFormato.Generar(Datos());
        Assert.Contains("SOBRANTE", texto);
    }

    [Fact]
    public void Observaciones_vacias_muestran_guion()
    {
        var d = Datos() with { Observaciones = "" };
        var texto = VolanteFormato.Generar(d);
        Assert.Contains("  -", texto);
    }
}

public class VolantePrinterFakeTests
{
    [Fact]
    public void Almacena_texto_e_impresora()
    {
        var fake = new VolantePrinterFake();
        fake.Imprimir("TEXTO DE PRUEBA", "IMP_01");

        Assert.Equal("TEXTO DE PRUEBA", fake.UltimoTexto);
        Assert.Equal("IMP_01", fake.UltimaImpresora);
        Assert.Equal(1, fake.VecesImpreso);
    }
}
