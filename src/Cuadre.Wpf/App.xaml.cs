using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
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
        var cultura = CultureInfo.GetCultureInfo("es-DO");
        CultureInfo.DefaultThreadCurrentCulture = cultura;
        CultureInfo.DefaultThreadCurrentUICulture = cultura;
        Thread.CurrentThread.CurrentCulture = cultura;
        Thread.CurrentThread.CurrentUICulture = cultura;

        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(cultura.IetfLanguageTag)));

        base.OnStartup(e);

        DispatcherUnhandledException += (_, ex) =>
        {
            RegistrarError(ex.Exception);
            MessageBox.Show(
                "Ocurrió un error inesperado:\n\n" + ex.Exception.Message,
                "Cuadre de Caja",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            ex.Handled = true;
            Shutdown(1);
        };

        try
        {
            Ejecutar(e);
        }
        catch (Exception ex)
        {
            RegistrarError(ex);
            MessageBox.Show(
                "No se pudo iniciar la aplicación.\n\n" + ex.Message +
                "\n\nVerifique los datos de conexión a SQL Server.",
                "Cuadre de Caja",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private static void RegistrarError(Exception ex)
    {
        try
        {
            var carpeta = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PuntoAparte",
                "Cuadre");
            Directory.CreateDirectory(carpeta);
            File.AppendAllText(
                Path.Combine(carpeta, "error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
            // El registro de errores nunca debe impedir mostrar el mensaje al usuario.
        }
    }

    private void Ejecutar(StartupEventArgs e)
    {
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
            var login = new LoginWindow(loginVm);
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

            bool cerrarSesion = false;
            shellVm.CerrarSesionSolicitada += (_, _) =>
            {
                cerrarSesion = true;
                shell.Close();
            };
            shell.ShowDialog();

            seguir = cerrarSesion;
        }

        Shutdown();
    }
}
