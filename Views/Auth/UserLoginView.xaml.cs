using System.Windows;
using System.Windows.Controls;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Services;
using IskolarsSaanTayo.Views.Dashboard;

namespace IskolarsSaanTayo.Views.Auth;

public partial class UserLoginView : UserControl
{
    public UserLoginView()
    {
        InitializeComponent();
    }

    private void OnInputChanged(object sender, TextChangedEventArgs e)
    {
        UsernameError.Visibility = Visibility.Collapsed;
    }

    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        PasswordError.Visibility = Visibility.Collapsed;
    }

    private void HandleLogin(object sender, RoutedEventArgs e)
    {
        UsernameError.Visibility = Visibility.Collapsed;
        PasswordError.Visibility = Visibility.Collapsed;

        string username = UsernameField.Text;
        string password = PasswordField.Password;

        AuthResult<User> result = UserAuthService.Authenticate(username, password);

        if (result.IsSuccess && result.Data != null)
        {
            Session.SetUser(result.Data);
            MainWindow.Instance?.NavigateTo(new DashboardView());
            MainWindow.Instance?.SetDashboardWindowSize();
            return;
        }

        switch (result.Reason)
        {
            case AuthFailureReason.UsernameNotFound:
                UsernameError.Text = "Username not found";
                UsernameError.Visibility = Visibility.Visible;
                break;
            case AuthFailureReason.PasswordIncorrect:
                PasswordError.Text = "Incorrect password";
                PasswordError.Visibility = Visibility.Visible;
                break;
            default:
                UsernameError.Text = "System error. Please try again.";
                UsernameError.Visibility = Visibility.Visible;
                break;
        }
    }
}
