using System.Windows;
using System.Windows.Controls;
using Cuadre.Wpf.ViewModels;

namespace Cuadre.Wpf.Views;

/// <summary>
/// Interaction logic for LoginWindow.xaml
/// </summary>
public partial class LoginWindow : Window
{
    private readonly LoginViewModel _vm;

    public LoginWindow(LoginViewModel vm)
    {
        _vm = vm;
        DataContext = vm;
        InitializeComponent();

        _vm.SesionIniciada += (_, _) => DialogResult = true;
    }

    private void TxtClave_PasswordChanged(object sender, RoutedEventArgs e)
    {
        _vm.Clave = txtClave.Password;
    }
}
