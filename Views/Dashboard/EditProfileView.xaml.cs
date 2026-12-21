using System.Windows.Controls;

namespace IskolarsSaanTayo.Views.Dashboard;

public partial class EditProfileView : UserControl
{
    public EditProfileView()
    {
        InitializeComponent();
    }

    public void ClearFields()
    {
        NicknameField.Text = string.Empty;
        CurrentPasswordField.Password = string.Empty;
        NewPasswordField.Password = string.Empty;
        ConfirmPasswordField.Password = string.Empty;
    }

    public TextBox GetNicknameField() => NicknameField;
    public PasswordBox GetCurrentPasswordField() => CurrentPasswordField;
    public PasswordBox GetNewPasswordField() => NewPasswordField;
    public PasswordBox GetConfirmPasswordField() => ConfirmPasswordField;
    public Button GetSaveButton() => SaveButton;
    public Button GetBackButton() => BackButton;
}
