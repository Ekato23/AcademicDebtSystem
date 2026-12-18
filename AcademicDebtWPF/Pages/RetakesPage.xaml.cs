using System;
using System.Windows.Controls;

namespace AcademicDebtWPF.Pages
{
    public partial class RetakesPage : Page
    {
        public RetakesPage()
        {
            InitializeComponent();
            RetakesGrid.ItemsSource = new[]
            {
                new { Студент = "Иванов Иван", Дисциплина = "Программирование", Попытка = "Первая", Дата = DateTime.Today.AddDays(2).ToString("dd.MM.yyyy"), Преподаватель = "Петров П. П.", Результат = "Ожидает" },
                new { Студент = "Петрова Анна", Дисциплина = "Базы данных", Попытка = "Первая", Дата = DateTime.Today.AddDays(4).ToString("dd.MM.yyyy"), Преподаватель = "Сидорова А. В.", Результат = "Ожидает" },
                new { Студент = "Сидоров Максим", Дисциплина = "Информационные системы", Попытка = "Вторая", Дата = DateTime.Today.AddDays(6).ToString("dd.MM.yyyy"), Преподаватель = "Комиссия", Результат = "Назначена" }
            };
        }
    }
}
