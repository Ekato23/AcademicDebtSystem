using System;
using System.Windows.Controls;

namespace AcademicDebtWPF.Pages
{
    public partial class ConsultationsPage : Page
    {
        public ConsultationsPage()
        {
            InitializeComponent();
            ConsultationsGrid.ItemsSource = new[]
            {
                new { Дисциплина = "Программирование", Преподаватель = "Петров П. П.", Дата = DateTime.Today.AddDays(1).ToString("dd.MM.yyyy"), Кабинет = "214", СвободныеМеста = 4 },
                new { Дисциплина = "Базы данных", Преподаватель = "Сидорова А. В.", Дата = DateTime.Today.AddDays(3).ToString("dd.MM.yyyy"), Кабинет = "108", СвободныеМеста = 6 }
            };
        }
    }
}
