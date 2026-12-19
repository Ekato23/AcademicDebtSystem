using System.Windows;
using System.Windows.Controls;
using AcademicDebtWPF.Api;

namespace AcademicDebtWPF.Pages;

public partial class SettingsPage : Page
{
    public SettingsPage()
    {
        InitializeComponent();
        ApiUrlBox.Text = ApiClient.BaseUrl;
        var user = ApiClient.CurrentUser;
        var details = new List<object>
        {
            new { Параметр = "Адрес API", Значение = ApiClient.BaseUrl },
            new { Параметр = "Логин", Значение = Read(user, "login") ?? "—" },
            new { Параметр = "Почта", Значение = Read(user, "email") ?? "—" },
            new { Параметр = "Роль", Значение = Read(user, "role") ?? "—" },
            new { Параметр = "Подключение", Значение = ApiClient.IsAuthenticated ? "Авторизовано" : "Нет подключения" }
        };
        SettingsGrid.ItemsSource = details;
    }

    private static string? Read(System.Text.Json.JsonElement? value, string name)
    {
        if (value is not System.Text.Json.JsonElement json || json.ValueKind != System.Text.Json.JsonValueKind.Object) return null;
        foreach (var property in json.EnumerateObject()) if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return property.Value.ToString();
        return null;
    }

    private void SaveApi_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            ApiClient.SetBaseUrl(ApiUrlBox.Text);
            StatusMessage.Text = "Адрес сохранён. Выполните вход для подключения к этому серверу.";
            (Window.GetWindow(this) as MainWindow)?.Reauthenticate();
        }
        catch (Exception ex) { StatusMessage.Text = ex.Message; }
    }

    private void Logout_Click(object sender, RoutedEventArgs e) => (Window.GetWindow(this) as MainWindow)?.Reauthenticate();
}
