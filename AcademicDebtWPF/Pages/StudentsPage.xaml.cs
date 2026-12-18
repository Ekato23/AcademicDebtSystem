using System.Windows.Controls;

namespace AcademicDebtWPF.Pages
{
    public partial class StudentsPage : Page
    {
        public StudentsPage()
        {
            InitializeComponent();
            StudentsGrid.ItemsSource = new[]
            {
                new { ФИО = "Иванов Иван", Группа = "ИСП-23-1", ОткрытыеЗадолженности = 1, ВсегоЗадолженностей = 1 },
                new { ФИО = "Петрова Анна", Группа = "ИСП-23-1", ОткрытыеЗадолженности = 1, ВсегоЗадолженностей = 2 },
                new { ФИО = "Сидоров Максим", Группа = "ИСП-23-2", ОткрытыеЗадолженности = 0, ВсегоЗадолженностей = 1 }
            };
        }
    }
}
