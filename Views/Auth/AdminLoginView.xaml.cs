using System.Windows;
using System.Windows.Controls;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Services;
using IskolarsSaanTayo.Views.Dashboard;

namespace IskolarsSaanTayo.Views.Auth;

public partial class AdminLoginView : UserControl
{
    public AdminLoginView()
    {
        InitializeComponent();
    }

    private void OnUsernameChanged(object sender, TextChangedEventArgs e) => UsernameError.Visibility = Visibility.Collapsed;
    private void OnPasswordChanged(object sender, RoutedEventArgs e) => PasswordError.Visibility = Visibility.Collapsed;
    private void OnAdminCodeChanged(object sender, TextChangedEventArgs e) => AdminCodeError.Visibility = Visibility.Collapsed;

    private void ClearErrors()
    {
        UsernameError.Visibility = Visibility.Collapsed;
        PasswordError.Visibility = Visibility.Collapsed;
        AdminCodeError.Visibility = Visibility.Collapsed;
    }

    private void HandleLogin(object sender, RoutedEventArgs e)
    {
        ClearErrors();

        string username = UsernameField.Text;
        string password = PasswordField.Password;
        string adminCode = AdminCodeField.Text;

        bool hasError = false;

        if (string.IsNullOrWhiteSpace(username))
        {
            UsernameError.Text = "Username is required";
            UsernameError.Visibility = Visibility.Visible;
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            PasswordError.Text = "Password is required";
            PasswordError.Visibility = Visibility.Visible;
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(adminCode))
        {
            AdminCodeError.Text = "Admin code is required";
            AdminCodeError.Visibility = Visibility.Visible;
            hasError = true;
        }

        if (hasError)
        {
            return;
        }

        AuthResult<Admin> result = AdminAuthService.Authenticate(username, password, adminCode);

        if (result.IsSuccess && result.Data != null)
        {
            Session.SetAdmin(result.Data);
            MainWindow.Instance?.NavigateTo(new DashboardView());
            MainWindow.Instance?.SetDashboardWindowSize();
            return;
        }

        switch (result.Reason)
        {
            case AuthFailureReason.UsernameNotFound:
                UsernameError.Text = "Admin username not found";
                UsernameError.Visibility = Visibility.Visible;
                break;
            case AuthFailureReason.PasswordIncorrect:
                PasswordError.Text = "Incorrect password";
                PasswordError.Visibility = Visibility.Visible;
                break;
            case AuthFailureReason.AdminCodeInvalid:
                AdminCodeError.Text = "Invalid admin code";
                AdminCodeError.Visibility = Visibility.Visible;
                break;
            case AuthFailureReason.SystemError:
                AdminCodeError.Text = "System error. Please try again.";
                AdminCodeError.Visibility = Visibility.Visible;
                break;
            default:
                AdminCodeError.Text = "Login failed";
                AdminCodeError.Visibility = Visibility.Visible;
                break;
        }
    }

    private void HandleChangeAccountType(object sender, RoutedEventArgs e)
    {
        Session.Clear();
        MainWindow.Instance?.SetAuthWindowSize();
        MainWindow.Instance?.NavigateTo(new AccountSelectView());
    }
}
