using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AcademicDebtWPF.Pages;

namespace AcademicDebtWPF
{
    public partial class MainWindow : Window
    {
        private readonly ListPage _debtsPage;
        private readonly AiAnalysisPage _aiPage;

        public MainWindow()
        {
            InitializeComponent();
            _debtsPage = new ListPage();
            _aiPage = new AiAnalysisPage();
            MainFrame.Content = _debtsPage;
            SetActiveNavigation("Задолженности");
        }

        private void Navigation_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not string section)
                return;

            PageTitle.Text = section;

            MainFrame.Content = section switch
            {
                "Главная" => new HomePage(),
                "Задолженности" => _debtsPage,
                "Анализ ИИ" => _aiPage,
                "Пересдачи" => new RetakesPage(),
                "Документы" => new DocumentsPage(),
                "Студенты" => new StudentsPage(),
                "Консультации" => new ConsultationsPage(),
                "Настройки" => new SettingsPage(),
                _ => _debtsPage
            };

            SetActiveNavigation(section);
        }

        private void SetActiveNavigation(string activeSection)
        {
            foreach (Button button in NavigationPanel.Children.OfType<Button>())
            {
                button.Background = button.Tag?.ToString() == activeSection
                    ? (Brush)FindResource("RedBrush")
                    : Brushes.Transparent;
            }
        }
    }
}
