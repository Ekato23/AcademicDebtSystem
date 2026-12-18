using System;
using System.Windows.Controls;

namespace AcademicDebtWPF.Pages
{
    public partial class HomePage : Page
    {
        public HomePage()
        {
            InitializeComponent();
            UpcomingGrid.ItemsSource = new[]
            {
                new { Студент = "Иванов Иван", Группа = "ИСП-23-1", Дисциплина = "Программирование", Дата = DateTime.Today.AddDays(2).ToString("dd.MM.yyyy"), Статус = "Ожидает" },
                new { Студент = "Петрова Анна", Группа = "ИСП-23-1", Дисциплина = "Базы данных", Дата = DateTime.Today.AddDays(4).ToString("dd.MM.yyyy"), Статус = "Ожидает" },
                new { Студент = "Сидоров Максим", Группа = "ИСП-23-2", Дисциплина = "Информационные системы", Дата = DateTime.Today.AddDays(6).ToString("dd.MM.yyyy"), Статус = "Назначена комиссия" }
            };
        }
    }
}
