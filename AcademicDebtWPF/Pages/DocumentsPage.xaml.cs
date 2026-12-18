using System;
using System.Windows.Controls;

namespace AcademicDebtWPF.Pages
{
    public partial class DocumentsPage : Page
    {
        public DocumentsPage()
        {
            InitializeComponent();
            DocumentsGrid.ItemsSource = new[]
            {
                new { Номер = "Р-014", Документ = "Распоряжение о пересдаче", Студент = "Иванов Иван", Дата = DateTime.Today.AddDays(-2).ToString("dd.MM.yyyy"), Статус = "Сформировано" },
                new { Номер = "Н-021", Документ = "Направление на пересдачу", Студент = "Петрова Анна", Дата = DateTime.Today.AddDays(-1).ToString("dd.MM.yyyy"), Статус = "Выдано" }
            };
        }
    }
}
