using System.Windows.Controls;
using AcademicDebtWPF.Api;

namespace AcademicDebtWPF.Pages;

public partial class HomePage : Page
{
    public HomePage()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        StatusMessage.Text = "Загружаю сводку из API…";
        try
        {
            var debtsTask = ApiClient.GetAsync<List<DebtRecord>>("api/debts");
            var attemptsTask = ApiClient.GetAsync<List<RetakeRecord>>("api/retakeattempts");
            var warnings = new List<string>();
            var groupsTask = ApiClient.GetDirectoryAsync<GroupRecord>("api/groups", warnings);
            var subjectsTask = ApiClient.GetDirectoryAsync<SubjectRecord>("api/subjects", warnings);
            await Task.WhenAll(debtsTask, attemptsTask, groupsTask, subjectsTask);
            var debts = debtsTask.Result;
            var attempts = attemptsTask.Result;
            var visibleAttempts = PromptDialog.IsRole("student")
                ? attempts.Where(a => debts.Any(d => d.Id == a.DebtId)).ToList()
                : attempts;
            OpenDebtCount.Text = debts.Count(x => x.Status == 0).ToString();
            ClosedDebtCount.Text = debts.Count(x => x.Status == 2).ToString();
            UpcomingCount.Text = visibleAttempts.Count(x => x.Result == 0 && x.ScheduledAt >= DateTime.Now).ToString();
            var groups = groupsTask.Result.ToDictionary(x => x.Id, x => x.Name);
            var subjects = subjectsTask.Result.ToDictionary(x => x.Id, x => x.Name);
            UpcomingGrid.ItemsSource = visibleAttempts.Where(x => x.Result == 0).OrderBy(x => x.ScheduledAt).Take(20).Select(x => new
            {
                Задолженность = x.DebtId,
                Дисциплина = debts.FirstOrDefault(d => d.Id == x.DebtId) is { } d ? subjects.GetValueOrDefault(d.SubjectId, $"#{d.SubjectId}") : "Не найдена",
                Попытка = x.AttemptNumber,
                Дата = x.ScheduledAt.ToString("dd.MM.yyyy HH:mm"),
                Аудитория = x.Room
            }).ToList();
            StatusMessage.Text = $"Сводка обновлена. Активных долгов: {debts.Count(x => x.Status == 0)}; групп: {groups.Count}.";
            if (warnings.Count > 0) StatusMessage.Text += Environment.NewLine + string.Join(Environment.NewLine, warnings);
        }
        catch (Exception ex) { StatusMessage.Text = "Не удалось загрузить сводку: " + ex.Message; }
    }
}
