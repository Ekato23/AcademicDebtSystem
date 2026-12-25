using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using AcademicDebtWPF.Api;
using AcademicDebtWPF.Dialogs;

namespace AcademicDebtWPF.Pages;

public partial class ListPage : Page
{
    private readonly ObservableCollection<DebtRow> _debts = [];
    private readonly ICollectionView _debtsView;
    private Dictionary<long, string> _students = [];
    private Dictionary<long, string> _groups = [];
    private Dictionary<long, string> _subjects = [];

    public ListPage()
    {
        InitializeComponent();
        var canManage = PromptDialog.IsRole("teacher") || PromptDialog.IsRole("department_head") || PromptDialog.IsRole("admin");
        EditDebtButton.Visibility = AddDebtButton.Visibility = canManage ? Visibility.Visible : Visibility.Collapsed;
        _debtsView = CollectionViewSource.GetDefaultView(_debts);
        DebtsGrid.ItemsSource = _debtsView;
        Loaded += async (_, _) => await LoadDebtsAsync();
        SearchBox.TextChanged += Filters_Changed;
        GroupFilter.SelectionChanged += Filters_Changed;
        StatusFilter.SelectionChanged += Filters_Changed;
        SubjectFilter.SelectionChanged += Filters_Changed;
        SemesterFilter.SelectionChanged += Filters_Changed;
        AttestationFilter.SelectionChanged += Filters_Changed;
        SortFilter.SelectionChanged += Filters_Changed;
    }

    private async Task LoadDebtsAsync()
    {
        StatusMessage.Text = "Загружаю задолженности из API…";
        try
        {
            var debtsTask = ApiClient.GetAsync<List<DebtRecord>>("api/debts");
            var warnings = new List<string>();
            var groupsTask = ApiClient.GetDirectoryAsync<GroupRecord>("api/groups", warnings);
            var subjectsTask = ApiClient.GetDirectoryAsync<SubjectRecord>("api/subjects", warnings);
            await Task.WhenAll(debtsTask, groupsTask, subjectsTask);
            if (PromptDialog.IsRole("student"))
            {
                var studentId = PromptDialog.CurrentUserId("studentId");
                var studentName = PromptDialog.CurrentUserValue("login") ?? PromptDialog.CurrentUserValue("email") ?? "Мои задолженности";
                _students = studentId.HasValue ? new Dictionary<long, string> { [studentId.Value] = studentName } : new Dictionary<long, string>();
            }
            else
            {
                var students = await ApiClient.GetDirectoryAsync<StudentRecord>("api/students", warnings);
                _students = students.ToDictionary(x => x.Id, x => x.DisplayName);
            }
            _groups = groupsTask.Result.ToDictionary(x => x.Id, x => x.Name);
            _subjects = subjectsTask.Result.ToDictionary(x => x.Id, x => x.Name);
            _debts.Clear();
            foreach (var debt in debtsTask.Result)
                _debts.Add(ToRow(debt));

            LoadFilters();
            UpdateStatistics();
            ApplyFilters();
            StatusMessage.Text = PromptDialog.IsRole("student") ? $"Ваши задолженности: {_debts.Count}." : $"Загружено записей: {_debts.Count}.";
            if (warnings.Count > 0) StatusMessage.Text += Environment.NewLine + string.Join(Environment.NewLine, warnings);
        }
        catch (Exception ex) { StatusMessage.Text = "Не удалось загрузить данные: " + ex.Message; }
    }

    private DebtRow ToRow(DebtRecord debt) => new()
    {
        Record = debt,
        StudentName = _students.GetValueOrDefault(debt.StudentId, $"Студент #{debt.StudentId}"),
        GroupName = _groups.GetValueOrDefault(debt.GroupId, $"Группа #{debt.GroupId}"),
        SubjectName = _subjects.GetValueOrDefault(debt.SubjectId, $"Дисциплина #{debt.SubjectId}"),
        AttestationType = debt.AttestationType switch { 0 => "Экзамен", 1 => "Зачёт", 2 => "Дифференцированный зачёт", 3 => "Курсовая работа", 4 => "Курсовой проект", _ => "Не указан" },
        Semester = $"{debt.Semester} семестр",
        Deadline = debt.Deadline.ToDateTime(TimeOnly.MinValue),
        Status = debt.Status switch { 0 => "Открытая", 1 => "В работе", 2 => "Закрытая", 3 => "Не ликвидирована", _ => "Неизвестно" }
    };

    private void LoadFilters()
    {
        FillFilter(GroupFilter, _debts.Select(x => x.GroupName));
        FillFilter(SubjectFilter, _debts.Select(x => x.SubjectName));
    }

    private static void FillFilter(ComboBox comboBox, IEnumerable<string> values)
    {
        comboBox.Items.Clear();
        comboBox.Items.Add("Все");
        foreach (var value in values.Distinct().OrderBy(x => x)) comboBox.Items.Add(value);
        comboBox.SelectedIndex = 0;
    }

    private static string GetFilterValue(ComboBox comboBox) => (comboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? comboBox.SelectedItem?.ToString() ?? "Все";
    private void Filters_Changed(object sender, RoutedEventArgs e) => ApplyFilters();

    private void ApplyFilters()
    {
        if (_debtsView == null || SearchBox == null) return;
        var search = SearchBox.Text.Trim();
        var group = GetFilterValue(GroupFilter);
        var status = GetFilterValue(StatusFilter);
        var subject = GetFilterValue(SubjectFilter);
        var semester = GetFilterValue(SemesterFilter);
        var attestation = GetFilterValue(AttestationFilter);
        var sort = GetFilterValue(SortFilter);
        _debtsView.Filter = item => item is DebtRow d &&
            (search.Length == 0 || d.StudentName.Contains(search, StringComparison.CurrentCultureIgnoreCase) || d.GroupName.Contains(search, StringComparison.CurrentCultureIgnoreCase) || d.SubjectName.Contains(search, StringComparison.CurrentCultureIgnoreCase)) &&
            (group == "Все" || d.GroupName == group) && (status == "Все" || d.Status == status) &&
            (subject == "Все" || d.SubjectName == subject) && (semester == "Все" || d.Semester == semester) && (attestation == "Все" || d.AttestationType == attestation);
        _debtsView.SortDescriptions.Clear();
        _debtsView.SortDescriptions.Add(new SortDescription(sort switch { "По группе" => nameof(DebtRow.GroupName), "По дате" => nameof(DebtRow.Deadline), _ => nameof(DebtRow.StudentName) }, ListSortDirection.Ascending));
        _debtsView.Refresh();
    }

    private void UpdateStatistics()
    {
        TotalCount.Text = _debts.Count.ToString();
        OpenCount.Text = _debts.Count(x => x.Record.Status == 0).ToString();
        ClosedCount.Text = _debts.Count(x => x.Record.Status == 2).ToString();
    }

    private void ResetFilters_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Clear();
        GroupFilter.SelectedIndex = StatusFilter.SelectedIndex = SubjectFilter.SelectedIndex = SemesterFilter.SelectedIndex = AttestationFilter.SelectedIndex = SortFilter.SelectedIndex = 0;
        ApplyFilters();
    }

    private async void AddDebt_Click(object sender, RoutedEventArgs e) => await OpenDebtDialogAsync(null);
    private async void EditDebt_Click(object sender, RoutedEventArgs e)
    {
        if (DebtsGrid.SelectedItem is not DebtRow selected) { StatusMessage.Text = "Сначала выберите задолженность в таблице."; return; }
        await OpenDebtDialogAsync(selected.Record);
    }

    private async Task OpenDebtDialogAsync(DebtRecord? existing)
    {
        try
        {
            var dialog = new DebtDialog { Owner = Window.GetWindow(this) };
            await dialog.LoadOptionsAsync(existing);
            if (dialog.ShowDialog() != true || dialog.Result == null) return;
            if (existing == null)
                await ApiClient.PostAsync<DebtRecord>("api/debts", dialog.Result);
            else
            {
                dialog.Result.Id = existing.Id;
                await ApiClient.PutAsync<DebtRecord>($"api/debts/{existing.Id}", dialog.Result);
            }
            await LoadDebtsAsync();
        }
        catch (Exception ex) { StatusMessage.Text = "Не удалось сохранить задолженность: " + ex.Message; }
    }
}

public sealed class DebtRow
{
    public DebtRecord Record { get; set; } = new();
    public string StudentName { get; set; } = "";
    public string GroupName { get; set; } = "";
    public string SubjectName { get; set; } = "";
    public string AttestationType { get; set; } = "";
    public string Semester { get; set; } = "";
    public DateTime Deadline { get; set; }
    public string Status { get; set; } = "";
}
