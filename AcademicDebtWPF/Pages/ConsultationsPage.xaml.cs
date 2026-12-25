using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using AcademicDebtWPF.Api;

namespace AcademicDebtWPF.Pages;

public partial class ConsultationsPage : Page
{
    private List<ConsultationRow> _rows = [];
    private Dictionary<long, long> _myBookings = [];
    private bool IsStudent => PromptDialog.IsRole("student");
    private bool CanManage => PromptDialog.IsRole("teacher") || PromptDialog.IsRole("department_head") || PromptDialog.IsRole("admin");

    public ConsultationsPage()
    {
        InitializeComponent();
        CreateButton.Visibility = EditButton.Visibility = DeleteButton.Visibility = CanManage ? Visibility.Visible : Visibility.Collapsed;
        BookButton.Visibility = CancelBookingButton.Visibility = IsStudent ? Visibility.Visible : Visibility.Collapsed;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        StatusMessage.Text = "Загружаю консультации из API…";
        try
        {
            var consultationsTask = ApiClient.GetAsync<List<ConsultationRecord>>("api/consultations");
            var warnings = new List<string>();
            var subjectsTask = ApiClient.GetDirectoryAsync<SubjectRecord>("api/subjects", warnings);
            var teachersTask = ApiClient.GetDirectoryAsync<TeacherRecord>("api/teachers", warnings);
            await Task.WhenAll(consultationsTask, subjectsTask, teachersTask);
            var subjects = subjectsTask.Result.ToDictionary(x => x.Id, x => x.Name);
            var teachers = teachersTask.Result.ToDictionary(x => x.Id, x => x.DisplayName);
            _myBookings = [];
            if (IsStudent)
            {
                try { _myBookings = (await ApiClient.GetAsync<List<BookingRow>>("api/bookings/my")).ToDictionary(x => x.ConsultationId, x => x.Id); }
                catch { }
            }
            _rows = consultationsTask.Result.Select(c => new ConsultationRow
            {
                Id = c.Id, SubjectId = c.SubjectId, TeacherId = c.TeacherId,
                Discipline = subjects.GetValueOrDefault(c.SubjectId, $"#{c.SubjectId}"),
                Teacher = teachers.GetValueOrDefault(c.TeacherId, $"#{c.TeacherId}"),
                Date = c.Date.ToString("dd.MM.yyyy"), Time = $"{c.StartTime:HH\\:mm}–{c.EndTime:HH\\:mm}",
                Room = c.Room, Capacity = c.Capacity, Booked = c.BookedPlaces, Free = c.FreePlaces,
                MyBookingId = _myBookings.GetValueOrDefault(c.Id)
            }).OrderBy(x => x.Date).ThenBy(x => x.Time).ToList();
            ConsultationsGrid.ItemsSource = _rows;
            StatusMessage.Text = $"Консультаций: {_rows.Count}. Выберите запись, чтобы выполнить доступное действие.";
            if (warnings.Count > 0) StatusMessage.Text += Environment.NewLine + string.Join(Environment.NewLine, warnings);
        }
        catch (Exception ex) { StatusMessage.Text = "Не удалось загрузить консультации: " + ex.Message; }
    }

    private async void Create_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var subject = await ChooseAsync("api/subjects", "id", "name", "Дисциплина"); if (subject == null) return;
            var teacher = await ChooseAsync("api/teachers", "id", "lastName", "Преподаватель"); if (teacher == null) return;
            var dateText = PromptDialog.Ask("Новая консультация", "Дата (гггг-мм-дд)"); if (dateText == null) return;
            var startText = PromptDialog.Ask("Новая консультация", "Время начала (чч:мм)"); if (startText == null) return;
            var endText = PromptDialog.Ask("Новая консультация", "Время окончания (чч:мм)"); if (endText == null) return;
            var room = PromptDialog.Ask("Новая консультация", "Кабинет"); if (room == null) return;
            var capacityText = PromptDialog.Ask("Новая консультация", "Количество мест");
            if (!DateOnly.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ||
                !TimeOnly.TryParse(startText, CultureInfo.CurrentCulture, out var start) || !TimeOnly.TryParse(endText, CultureInfo.CurrentCulture, out var end) ||
                !int.TryParse(capacityText, out var capacity) || capacity < 1)
                throw new InvalidOperationException("Проверьте дату, время и количество мест.");
            var teacherId = long.Parse(teacher);
            await ApiClient.PostAsync<ConsultationRecord>("api/consultations", new { subjectId = long.Parse(subject), teacherId, date, startTime = start, endTime = end, capacity, room });
            await LoadAsync();
        }
        catch (Exception ex) { StatusMessage.Text = "Не удалось создать консультацию: " + ex.Message; }
    }

    private async Task<string?> ChooseAsync(string path, string idField, string nameField, string title)
    {
        if (path == "api/subjects")
        {
            var list = await ApiClient.GetAsync<List<SubjectRecord>>(path);
            return ChooseFrom(list.Select(x => (x.Id, x.Name)), title);
        }
        var teachers = await ApiClient.GetAsync<List<TeacherRecord>>(path);
        return ChooseFrom(teachers.Select(x => (x.Id, x.DisplayName)), title);
    }

    private string? ChooseFrom(IEnumerable<(long Id, string Name)> values, string title)
    {
        var list = values.ToList();
        var display = string.Join(Environment.NewLine, list.Select(x => $"{x.Id} — {x.Name}"));
        var id = PromptDialog.AskLong(title, "Введите ID из списка:\n" + display);
        return id.HasValue && list.Any(x => x.Id == id.Value) ? id.Value.ToString() : null;
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (ConsultationsGrid.SelectedItem is not ConsultationRow row) { StatusMessage.Text = "Выберите консультацию."; return; }
        var dateText = PromptDialog.Ask("Изменить консультацию", "Дата (гггг-мм-дд)", row.Date); if (dateText == null) return;
        var startText = PromptDialog.Ask("Изменить консультацию", "Время начала (чч:мм)", row.Time.Split('–')[0]); if (startText == null) return;
        var endText = PromptDialog.Ask("Изменить консультацию", "Время окончания (чч:мм)", row.Time.Split('–').Last()); if (endText == null) return;
        var room = PromptDialog.Ask("Изменить консультацию", "Кабинет", row.Room); if (room == null) return;
        var capacityText = PromptDialog.Ask("Изменить консультацию", "Количество мест", row.Capacity.ToString());
        if (!DateOnly.TryParseExact(dateText, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ||
            !TimeOnly.TryParse(startText, CultureInfo.CurrentCulture, out var start) || !TimeOnly.TryParse(endText, CultureInfo.CurrentCulture, out var end) ||
            !int.TryParse(capacityText, out var capacity) || capacity < 1)
        { StatusMessage.Text = "Проверьте дату, время и количество мест."; return; }
        try
        {
            await ApiClient.PutAsync<ConsultationRecord>($"api/consultations/{row.Id}", new { subjectId = row.SubjectId, teacherId = row.TeacherId, date, startTime = start, endTime = end, capacity, room });
            await LoadAsync();
        }
        catch (Exception ex) { StatusMessage.Text = "Не удалось изменить консультацию: " + ex.Message; }
    }

    private async void Book_Click(object sender, RoutedEventArgs e)
    {
        if (ConsultationsGrid.SelectedItem is not ConsultationRow row) { StatusMessage.Text = "Выберите консультацию."; return; }
        try { await ApiClient.PostAsync<object>($"api/bookings?consultationId={row.Id}", new { }); await LoadAsync(); }
        catch (Exception ex) { StatusMessage.Text = "Не удалось записаться: " + ex.Message; }
    }

    private async void CancelBooking_Click(object sender, RoutedEventArgs e)
    {
        if (ConsultationsGrid.SelectedItem is not ConsultationRow row || row.MyBookingId <= 0) { StatusMessage.Text = "Для выбранной консультации нет вашей записи."; return; }
        try { await ApiClient.DeleteAsync($"api/bookings/{row.MyBookingId}"); await LoadAsync(); }
        catch (Exception ex) { StatusMessage.Text = "Не удалось отменить запись: " + ex.Message; }
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (ConsultationsGrid.SelectedItem is not ConsultationRow row) { StatusMessage.Text = "Выберите консультацию."; return; }
        if (MessageBox.Show($"Удалить консультацию «{row.Discipline}»?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try { await ApiClient.DeleteAsync($"api/consultations/{row.Id}"); await LoadAsync(); }
        catch (Exception ex) { StatusMessage.Text = "Не удалось удалить консультацию: " + ex.Message; }
    }

    private sealed class BookingRow { public long Id { get; set; } public long ConsultationId { get; set; } }
    private sealed class ConsultationRow
    {
        public long Id { get; set; } public long SubjectId { get; set; } public long TeacherId { get; set; }
        public string Discipline { get; set; } = ""; public string Teacher { get; set; } = ""; public string Date { get; set; } = ""; public string Time { get; set; } = ""; public string Room { get; set; } = "";
        public int Capacity { get; set; } public int Booked { get; set; } public int Free { get; set; } public long MyBookingId { get; set; }
    }
}
