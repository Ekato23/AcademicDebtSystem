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
    private AiAnalysisPage? _aiPage;
    private bool _reauthenticating;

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
        ApplyRoleNavigation();
        MainFrame.Content = new HomePage();
        PageTitle.Text = "Главная";
        UserInfoText.Text = GetUserCaption();
        SetActiveNavigation("Главная");
        ApiClient.AuthenticationExpired += AuthenticationExpired;
        Closed += (_, _) => ApiClient.AuthenticationExpired -= AuthenticationExpired;
    }

    private void AuthenticationExpired()
    {
        if (_reauthenticating) return;
        _reauthenticating = true;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            MessageBox.Show(this, "Сеанс завершён. Войдите заново.", "RetakeFlow", MessageBoxButton.OK, MessageBoxImage.Information);
            Reauthenticate();
        }));
    }

    private void Navigation_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string section) return;
        PageTitle.Text = section;
        MainFrame.Content = section switch
        {
            "Главная" => new HomePage(),
            "Задолженности" => _debtsPage!,
            "Анализ ИИ" when PromptDialog.IsRole("student") => _aiPage ??= new AiAnalysisPage(),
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

    private void ApplyRoleNavigation()
    {
        var canManage = PromptDialog.IsRole("teacher") || PromptDialog.IsRole("department_head") || PromptDialog.IsRole("admin");
        foreach (Button button in NavigationPanel.Children.OfType<Button>())
        {
            var section = button.Tag?.ToString();
            button.Visibility = section switch
            {
                "Главная" or "Задолженности" or "Консультации" or "Настройки" => Visibility.Visible,
                "Анализ ИИ" when PromptDialog.IsRole("student") => Visibility.Visible,
                "Пересдачи" or "Документы" or "Студенты" when canManage => Visibility.Visible,
                _ => Visibility.Collapsed
            };
        }
    }

    public void Reauthenticate()
    {
        _reauthenticating = true;
        _aiPage?.ClearSession();
        _aiPage = null;
        _debtsPage = null;
        ApiClient.Logout();
        Hide();
        if (new LoginWindow().ShowDialog() == true)
        {
            _debtsPage = new ListPage();
            ApplyRoleNavigation();
            UserInfoText.Text = GetUserCaption();
            Show();
            MainFrame.Content = new HomePage();
            PageTitle.Text = "Главная";
            SetActiveNavigation("Главная");
        }
        else Application.Current.Shutdown();
        _reauthenticating = false;
    }

    private static string GetUserCaption()
    {
        var login = PromptDialog.CurrentUserValue("login") ?? PromptDialog.CurrentUserValue("email") ?? "Пользователь";
        var role = PromptDialog.CurrentUserValue("role")?.ToLowerInvariant() switch
        {
            "student" => "Студент",
            "teacher" => "Преподаватель",
            "department_head" => "Заведующий отделением",
            "admin" => "Администратор",
            _ => ""
        };
        var caption = role.Length == 0 ? login : $"{login} · {role}";
        return string.Equals(PromptDialog.CurrentUserValue("isOffline"), "true", StringComparison.OrdinalIgnoreCase)
            ? caption + " · Тестовый режим" : caption;
    }
}
