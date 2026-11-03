using System.Windows;
using Cuadre.Data;
using Cuadre.Data.EasyPos;
using Cuadre.Data.Persistencia;
using Cuadre.Wpf.Services;
using Cuadre.Wpf.ViewModels;
using Cuadre.Wpf.Views;

namespace Cuadre.Wpf;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var easyPos = new EasyPosReadOnlyRepository(AppConfig.EasyPosConnectionString);
        var conn = new CuadreConnection(AppConfig.CuadreConnectionString);
        var writeRepo = new CuadreWriteRepository(conn);
        var recon = new ReconciliacionService(easyPos);

        var vmSesion = new SesionCajaViewModel(writeRepo, easyPos);
        var ctrlSesion = new SesionCajaControl { DataContext = vmSesion };
        var vmCuadre = new CuadreIndividualViewModel(recon, writeRepo);
        var ctrlCuadre = new CuadreIndividualView { DataContext = vmCuadre };
        var vmSupervision = new SupervisionViewModel(writeRepo);
        var ctrlSupervision = new SupervisionView { DataContext = vmSupervision };

        var shell = new ShellViewModel(ctrlSesion, ctrlCuadre, ctrlSupervision);
        var main = new MainWindow { DataContext = shell };
        main.Show();
    }
}
