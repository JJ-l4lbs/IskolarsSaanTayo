using System.Windows;
using System.Windows.Controls;
using IskolarsSaanTayo.Services;
using IskolarsSaanTayo.UI;
using IskolarsSaanTayo.Validation;

namespace IskolarsSaanTayo.Views.Auth;

public partial class UserSignupView : UserControl
{
    public UserSignupView()
    {
        InitializeComponent();
    }

    private void OnUsernameChanged(object sender, TextChangedEventArgs e) => UsernameError.Visibility = Visibility.Collapsed;
    private void OnEmailChanged(object sender, TextChangedEventArgs e) => EmailError.Visibility = Visibility.Collapsed;
    private void OnPasswordChanged(object sender, RoutedEventArgs e) => PasswordError.Visibility = Visibility.Collapsed;
    private void OnConfirmPasswordChanged(object sender, RoutedEventArgs e) => ConfirmPasswordError.Visibility = Visibility.Collapsed;

    private void HandleSignup(object sender, RoutedEventArgs e)
    {
        UsernameError.Visibility = Visibility.Collapsed;
        EmailError.Visibility = Visibility.Collapsed;
        PasswordError.Visibility = Visibility.Collapsed;
        ConfirmPasswordError.Visibility = Visibility.Collapsed;

        string username = UsernameField.Text;
        string email = EmailField.Text;
        string password = PasswordField.Password;
        string confirmPassword = ConfirmPasswordField.Password;

        bool hasError = false;

        if (!UsernameValidator.IsValid(username))
        {
            UsernameError.Text = "Invalid username";
            UsernameError.Visibility = Visibility.Visible;
            hasError = true;
        }

        if (!EmailValidator.IsValid(email))
        {
            EmailError.Text = "Invalid email";
            EmailError.Visibility = Visibility.Visible;
            hasError = true;
        }

        if (!PasswordValidator.IsValid(password))
        {
            PasswordError.Text = "Invalid password";
            PasswordError.Visibility = Visibility.Visible;
            hasError = true;
        }

        if (password != confirmPassword)
        {
            ConfirmPasswordError.Text = "Passwords do not match";
            ConfirmPasswordError.Visibility = Visibility.Visible;
            hasError = true;
        }

        if (hasError)
        {
            return;
        }

        AuthResult<object?> result = UserAuthService.Register(username, password, email);

        if (result.IsSuccess)
        {
            Toast.Show("Signup successful! Please login.");
            UserAccountView.ShowLoginFromAnywhere();
            return;
        }

        switch (result.Reason)
        {
            case AuthFailureReason.UsernameAlreadyExists:
                UsernameError.Text = "Username already taken";
                UsernameError.Visibility = Visibility.Visible;
                break;
            case AuthFailureReason.EmailAlreadyExists:
                EmailError.Text = "Email already in use";
                EmailError.Visibility = Visibility.Visible;
                break;
            default:
                UsernameError.Text = "System error. Please try again.";
                UsernameError.Visibility = Visibility.Visible;
                break;
        }
    }
}
