using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AcademicDebtWPF.Api;
using AcademicDebtWPF.Pages;

namespace AcademicDebtWPF;

public partial class MainWindow : Window
{
    private ListPage? _debtsPage;

    public MainWindow()
    {
        InitializeComponent();
        if (!ApiClient.IsAuthenticated)
        {
            var login = new LoginWindow();
            if (login.ShowDialog() != true)
            {
                Application.Current.Shutdown();
                return;
            }
        }

        _debtsPage = new ListPage();
        MainFrame.Content = new HomePage();
        PageTitle.Text = "Главная";
        UserInfoText.Text = GetUserCaption();
        SetActiveNavigation("Главная");
    }

    private void Navigation_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string section) return;
        PageTitle.Text = section;
        MainFrame.Content = section switch
        {
            "Главная" => new HomePage(),
            "Задолженности" => _debtsPage!,
            "Пересдачи" => new RetakesPage(),
            "Документы" => new DocumentsPage(),
            "Студенты" => new StudentsPage(),
            "Консультации" => new ConsultationsPage(),
            "Настройки" => new SettingsPage(),
            _ => new HomePage()
        };
        SetActiveNavigation(section);
    }

    private void SetActiveNavigation(string activeSection)
    {
        foreach (Button button in NavigationPanel.Children.OfType<Button>())
            button.Background = button.Tag?.ToString() == activeSection ? (Brush)FindResource("RedBrush") : Brushes.Transparent;
    }

    public void Reauthenticate()
    {
        ApiClient.Logout();
        Hide();
        if (new LoginWindow().ShowDialog() == true)
        {
            UserInfoText.Text = GetUserCaption();
            Show();
            MainFrame.Content = new HomePage();
        }
        else Application.Current.Shutdown();
    }

    private static string GetUserCaption()
    {
        if (ApiClient.CurrentUser is not System.Text.Json.JsonElement user || user.ValueKind != System.Text.Json.JsonValueKind.Object) return "Подключено к API";
        string? Read(string key) => user.EnumerateObject().FirstOrDefault(p => p.Name.Equals(key, StringComparison.OrdinalIgnoreCase)).Value.ValueKind is System.Text.Json.JsonValueKind.Undefined ? null : user.EnumerateObject().First(p => p.Name.Equals(key, StringComparison.OrdinalIgnoreCase)).Value.ToString();
        return Read("login") ?? Read("email") ?? "Подключено к API";
    }
}
