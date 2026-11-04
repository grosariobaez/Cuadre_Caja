using System.Windows;
using Cuadre.Data;
using Cuadre.Data.Auth;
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

        var easyPosConn = AppConfig.EasyPosConnectionString;
        var cuadreConn = AppConfig.CuadreConnectionString;

        var easyPos = new EasyPosReadOnlyRepository(easyPosConn);
        var conn = new CuadreConnection(cuadreConn);
        var writeRepo = new CuadreWriteRepository(conn);
        var recon = new ReconciliacionService(easyPos);
        var auth = new AuthService(new EasyPosAuthRepository(easyPosConn));

        bool seguir = true;
        while (seguir)
        {
            var loginVm = new LoginViewModel(auth);
            var login = new LoginWindow(loginVm) { Owner = MainWindow };
            var resultado = login.ShowDialog();

            if (resultado != true || auth.UsuarioActual is null)
            {
                seguir = false;
                break;
            }

            var vmSesion = new SesionCajaViewModel(writeRepo, easyPos);
            var ctrlSesion = new SesionCajaControl { DataContext = vmSesion };
        var vmCuadre = new CuadreIndividualViewModel(recon, writeRepo, new VolantePrinter());
        var ctrlCuadre = new CuadreIndividualView { DataContext = vmCuadre };
            var vmSupervision = new SupervisionViewModel(writeRepo);
            var ctrlSupervision = new SupervisionView { DataContext = vmSupervision };

            var shellVm = new ShellViewModel(auth.UsuarioActual, ctrlSesion, ctrlCuadre, ctrlSupervision);
            var shell = new MainWindow { DataContext = shellVm };

            bool sesionActiva = true;
            shellVm.CerrarSesionSolicitada += (_, _) => sesionActiva = false;
            shell.ShowDialog();

            seguir = sesionActiva;
        }

        Shutdown();
    }
}
