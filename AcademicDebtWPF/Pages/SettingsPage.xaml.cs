using System.Windows;
using System.Windows.Controls;
using AcademicDebtWPF.Api;

namespace AcademicDebtWPF.Pages;

public partial class SettingsPage : Page
{
    public SettingsPage()
    {
        InitializeComponent();
        var user = ApiClient.CurrentUser;
        var details = new List<object>
        {
            new { Параметр = "Логин", Значение = Read(user, "login") ?? "—" },
            new { Параметр = "Почта", Значение = Read(user, "email") ?? "—" },
            new { Параметр = "Роль", Значение = RoleLabel(Read(user, "role")) },
            new { Параметр = "Доступ", Значение = ApiClient.IsAuthenticated ? "Авторизация выполнена" : "Нет подключения" }
        };
        SettingsGrid.ItemsSource = details;
        StatusMessage.Text = "Управление задолженностями и разделами доступно согласно вашей роли.";
    }

    private static string? Read(System.Text.Json.JsonElement? value, string name)
    {
        if (value is not System.Text.Json.JsonElement json || json.ValueKind != System.Text.Json.JsonValueKind.Object) return null;
        foreach (var property in json.EnumerateObject()) if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return property.Value.ToString();
        return null;
    }

    private void Logout_Click(object sender, RoutedEventArgs e) => (Window.GetWindow(this) as MainWindow)?.Reauthenticate();

    private static string RoleLabel(string? role) => role?.ToLowerInvariant() switch
    {
        "student" => "Студент",
        "teacher" => "Преподаватель",
        "department_head" => "Заведующий отделением",
        "admin" => "Администратор",
        _ => "Не определена"
    };
}
