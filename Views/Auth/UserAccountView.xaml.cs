using System.Windows;
using System.Windows.Controls;
using IskolarsSaanTayo.Services;

namespace IskolarsSaanTayo.Views.Auth;

public partial class UserAccountView : UserControl
{
    private static UserAccountView? _instance;

    public UserAccountView()
    {
        InitializeComponent();
        _instance = this;
        ContentPane.Content = new UserLoginView();
    }

    private void ShowLogin(object sender, RoutedEventArgs e)
    {
        ContentPane.Content = new UserLoginView();
    }

    private void ShowSignup(object sender, RoutedEventArgs e)
    {
        ContentPane.Content = new UserSignupView();
    }

    private void HandleChangeAccountType(object sender, RoutedEventArgs e)
    {
        Session.Clear();
        MainWindow.Instance?.SetAuthWindowSize();
        MainWindow.Instance?.NavigateTo(new AccountSelectView());
    }

    public static void ShowLoginFromAnywhere()
    {
        if (_instance != null)
        {
            _instance.ContentPane.Content = new UserLoginView();
        }
    }
}
