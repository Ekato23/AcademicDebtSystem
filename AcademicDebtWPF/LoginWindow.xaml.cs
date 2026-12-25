using System.Windows;
using AcademicDebtWPF.Api;

namespace AcademicDebtWPF;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        ApiAddress.Text = ApiClient.BaseUrl;
        LoginBox.Focus();
    }

    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        LoginButton.IsEnabled = false;
        try
        {
            ApiClient.SetBaseUrl(ApiAddress.Text);
            await ApiClient.LoginAsync(LoginBox.Text.Trim(), PasswordBox.Password);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
        }
        finally
        {
            LoginButton.IsEnabled = true;
        }
    }
}
