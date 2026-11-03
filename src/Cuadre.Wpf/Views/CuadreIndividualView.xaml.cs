using System.Windows.Controls;
using System.Windows.Interop;
using System.Printing;
using Cuadre.Wpf.ViewModels;

namespace Cuadre.Wpf.Views;

/// <summary>
/// Interaction logic for CuadreIndividualView.xaml
/// </summary>
public partial class CuadreIndividualView : UserControl
{
    public CuadreIndividualView()
    {
        InitializeComponent();
    }

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        if (DataContext is CuadreIndividualViewModel vm)
            vm.ImprimirSolicitado += (_, texto) => ImprimirTexto(texto);
    }

    private static void ImprimirTexto(string texto)
    {
        var pd = new PrintDialog();
        if (pd.ShowDialog() == true)
        {
            var doc = new System.Windows.Documents.FlowDocument();
            foreach (var linea in texto.Split('\n'))
                doc.Blocks.Add(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run(linea)));
            pd.PrintDocument((doc as System.Windows.Documents.IDocumentPaginatorSource)!.DocumentPaginator, "Cuadre de Caja");
        }
    }
}
