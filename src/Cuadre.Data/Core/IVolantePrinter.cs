namespace Cuadre.Core;

public interface IVolantePrinter
{
    void Imprimir(string texto, string? nombreImpresora = null);
    bool EstaDisponible { get; }
}

public sealed class VolantePrinterFake : IVolantePrinter
{
    public bool EstaDisponible => true;
    public string? UltimoTexto { get; private set; }
    public string? UltimaImpresora { get; private set; }
    public int VecesImpreso { get; private set; }

    public void Imprimir(string texto, string? nombreImpresora = null)
    {
        UltimoTexto = texto;
        UltimaImpresora = nombreImpresora;
        VecesImpreso++;
    }
}
