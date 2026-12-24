using System.Windows.Controls;
using AcademicDebtWPF.Api;

namespace AcademicDebtWPF.Pages;

public partial class StudentsPage : Page
{
    public StudentsPage()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        StatusMessage.Text = "Загружаю студентов и задолженности…";
        try
        {
            var studentsTask = ApiClient.GetAsync<List<StudentRecord>>("api/students");
            var debtsTask = ApiClient.GetAsync<List<DebtRecord>>("api/debts");
            await Task.WhenAll(studentsTask, debtsTask);
            var debts = debtsTask.Result;
            StudentsGrid.ItemsSource = studentsTask.Result.OrderBy(s => s.DisplayName).Select(s =>
            {
                var ownDebts = debts.Where(d => d.StudentId == s.Id).ToList();
                return new { Студент = s.DisplayName, Группа = s.GroupName ?? "—", ОткрытыхЗадолженностей = ownDebts.Count(d => d.Status == 0), ВсегоЗадолженностей = ownDebts.Count };
            }).ToList();
            StatusMessage.Text = $"Студентов: {studentsTask.Result.Count}; задолженностей: {debts.Count}.";
        }
        catch (Exception ex) { StatusMessage.Text = "Не удалось загрузить список студентов: " + ex.Message; }
    }
}
