using System.Drawing;
using System.Drawing.Printing;
using Cuadre.Core;

namespace Cuadre.Wpf.Services;

public sealed class VolantePrinter : IVolantePrinter
{
    public bool EstaDisponible => true;

    public void Imprimir(string texto, string? nombreImpresora = null)
    {
        using var doc = new PrintDocument();
        if (!string.IsNullOrWhiteSpace(nombreImpresora))
            doc.PrinterSettings.PrinterName = nombreImpresora;

        doc.DefaultPageSettings.PaperSize = new PaperSize("80mm Termica", 300, 1200);
        doc.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);

        doc.PrintPage += (_, e) =>
        {
            using var font = new Font("Consolas", 10, FontStyle.Regular, GraphicsUnit.Point);
            var lineas = texto.Split('\n');
            var y = 10;
            var lineHeight = font.GetHeight(e.Graphics);
            foreach (var linea in lineas)
            {
                e.Graphics.DrawString(linea, font, Brushes.Black, 10, y);
                y += (int)lineHeight;
            }
            e.HasMorePages = false;
        };

        doc.Print();
    }
}
