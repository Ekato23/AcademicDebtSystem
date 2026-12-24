using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using AcademicDebtWPF.Api;

namespace AcademicDebtWPF.Pages;

public partial class RetakesPage : Page
{
    private List<RetakeRow> _rows = [];
    private List<DebtRecord> _debts = [];
    public RetakesPage()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        StatusMessage.Text = "Загружаю пересдачи…";
        try
        {
            var attemptsTask = ApiClient.GetAsync<List<RetakeRecord>>("api/retakeattempts");
            var debtsTask = ApiClient.GetAsync<List<DebtRecord>>("api/debts");
            var subjectsTask = ApiClient.GetAsync<List<SubjectRecord>>("api/subjects");
            var studentsTask = ApiClient.GetAsync<List<StudentRecord>>("api/students");
            await Task.WhenAll(attemptsTask, debtsTask, subjectsTask, studentsTask);
            _debts = debtsTask.Result;
            var subjects = subjectsTask.Result.ToDictionary(x => x.Id, x => x.Name);
            var students = studentsTask.Result.ToDictionary(x => x.Id, x => x.DisplayName);
            _rows = attemptsTask.Result.OrderBy(x => x.ScheduledAt).Select(a =>
            {
                var debt = _debts.FirstOrDefault(d => d.Id == a.DebtId);
                return new RetakeRow
                {
                    Record = a, Id = a.Id, DebtId = a.DebtId,
                    Student = debt == null ? "Не найден" : students.GetValueOrDefault(debt.StudentId, $"#{debt.StudentId}"),
                    Subject = debt == null ? "Не найдена" : subjects.GetValueOrDefault(debt.SubjectId, $"#{debt.SubjectId}"),
                    Attempt = a.AttemptNumber == 1 ? "Первая" : "Вторая",
                    Date = a.ScheduledAt.ToString("dd.MM.yyyy HH:mm"), Room = a.Room,
                    Result = a.Result switch { 0 => "Ожидает", 1 => "Сдал", 2 => "Не сдал", 3 => "Не явился", 4 => "Отменена", _ => "Неизвестно" }
                };
            }).ToList();
            foreach (var debt in _debts.Where(d => d.Status == 0 && _rows.All(r => r.DebtId != d.Id)))
                _rows.Add(new RetakeRow { DebtId = debt.Id, Student = students.GetValueOrDefault(debt.StudentId, $"#{debt.StudentId}"), Subject = subjects.GetValueOrDefault(debt.SubjectId, $"#{debt.SubjectId}"), Attempt = "Не назначена", Result = "Ожидает назначения" });
            RetakesGrid.ItemsSource = _rows;
            StatusMessage.Text = $"Попыток: {_rows.Count}. Выберите строку для обновления даты или результата.";
        }
        catch (Exception ex) { StatusMessage.Text = "Не удалось загрузить пересдачи: " + ex.Message; }
    }

    private async void AddFirst_Click(object sender, RoutedEventArgs e) => await AddAttemptAsync(1);
    private async void AddSecond_Click(object sender, RoutedEventArgs e) => await AddAttemptAsync(2);

    private async Task AddAttemptAsync(int number)
    {
        if (RetakesGrid.SelectedItem is not RetakeRow selected) { StatusMessage.Text = "Выберите задолженность в таблице."; return; }
        var dateText = PromptDialog.Ask("Новая пересдача", "Дата и время (гггг-мм-дд чч:мм)"); if (dateText == null) return;
        var room = PromptDialog.Ask("Новая пересдача", "Аудитория"); if (room == null) return;
        string? commission = null;
        if (number == 2) { commission = PromptDialog.Ask("Новая пересдача", "Состав комиссии"); if (commission == null) return; }
        if (!DateTime.TryParseExact(dateText, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var scheduledAt))
        { StatusMessage.Text = "Введите дату и время в формате гггг-мм-дд чч:мм."; return; }
        try
        {
            await ApiClient.PostAsync<RetakeRecord>("api/retakeattempts", new { debtId = selected.DebtId, attemptNumber = number, scheduledAt, room, commission });
            await LoadAsync();
        }
        catch (Exception ex) { StatusMessage.Text = "Не удалось назначить пересдачу: " + ex.Message; }
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (RetakesGrid.SelectedItem is not RetakeRow row || row.Id <= 0) { StatusMessage.Text = "Выберите назначенную пересдачу."; return; }
        if (row.Record.Result != 0) { StatusMessage.Text = "Завершённую пересдачу изменить нельзя."; return; }
        var dateText = PromptDialog.Ask("Изменить пересдачу", "Новая дата и время (гггг-мм-дд чч:мм)", row.Record.ScheduledAt.ToString("yyyy-MM-dd HH:mm")); if (dateText == null) return;
        var room = PromptDialog.Ask("Изменить пересдачу", "Аудитория", row.Record.Room); if (room == null) return;
        string? commission = row.Record.AttemptNumber == 2 ? PromptDialog.Ask("Изменить пересдачу", "Состав комиссии", row.Record.Commission ?? "") : null;
        if (row.Record.AttemptNumber == 2 && commission == null) return;
        if (!DateTime.TryParseExact(dateText, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) { StatusMessage.Text = "Проверьте формат даты."; return; }
        try { await ApiClient.PutAsync<RetakeRecord>($"api/retakeattempts/{row.Id}", new { scheduledAt = date, room, commission }); await LoadAsync(); }
        catch (Exception ex) { StatusMessage.Text = "Не удалось изменить пересдачу: " + ex.Message; }
    }

    private async void Passed_Click(object sender, RoutedEventArgs e) => await SetResultAsync(1, "Зачёт" );
    private async void Failed_Click(object sender, RoutedEventArgs e) => await SetResultAsync(2, "Не зачёт");
    private async void Absent_Click(object sender, RoutedEventArgs e) => await SetResultAsync(3, "Неявка");
    private async void Cancelled_Click(object sender, RoutedEventArgs e) => await SetResultAsync(4, "Отмена");
    private async Task SetResultAsync(int result, string title)
    {
        if (RetakesGrid.SelectedItem is not RetakeRow row || row.Id <= 0) { StatusMessage.Text = "Выберите назначенную пересдачу."; return; }
        var grade = PromptDialog.Ask(title, "Оценка или отметка"); if (grade == null) return;
        var comment = PromptDialog.Ask(title, "Комментарий (можно оставить пустым)", ""); if (comment == null) return;
        try { await ApiClient.PutAsync<RetakeRecord>($"api/retakeattempts/{row.Id}/result", new { result, grade, comment }); await LoadAsync(); }
        catch (Exception ex) { StatusMessage.Text = "Не удалось сохранить результат: " + ex.Message; }
    }

    private sealed class RetakeRow
    {
        public RetakeRecord Record { get; set; } = new(); public long Id { get; set; } public long DebtId { get; set; }
        public string Student { get; set; } = ""; public string Subject { get; set; } = ""; public string Attempt { get; set; } = "";
        public string Date { get; set; } = ""; public string Room { get; set; } = ""; public string Result { get; set; } = "";
    }
}
