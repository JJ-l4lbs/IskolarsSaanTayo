using System.Windows;
using System.Windows.Controls;

namespace IskolarsSaanTayo.Views.Auth;

public partial class AccountSelectView : UserControl
{
    public AccountSelectView()
    {
        InitializeComponent();
    }

    private void HandleAdminLogin(object sender, RoutedEventArgs e)
    {
        MainWindow.Instance?.SetAuthWindowSize();
        MainWindow.Instance?.NavigateTo(new AdminLoginView());
    }

    private void HandleUserLogin(object sender, RoutedEventArgs e)
    {
        MainWindow.Instance?.SetAuthWindowSize();
        MainWindow.Instance?.NavigateTo(new UserAccountView());
    }
}
