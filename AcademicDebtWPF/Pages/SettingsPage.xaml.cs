using System.Windows.Controls;

namespace AcademicDebtWPF.Pages
{
    public partial class SettingsPage : Page
    {
        public SettingsPage()
        {
            InitializeComponent();
            SettingsGrid.ItemsSource = new[]
            {
                new { Параметр = "Цветовая тема", Значение = "Фирменная" },
                new { Параметр = "Уведомления о пересдачах", Значение = "В разработке" },
                new { Параметр = "Версия приложения", Значение = "Учебная" }
            };
        }
    }
}
