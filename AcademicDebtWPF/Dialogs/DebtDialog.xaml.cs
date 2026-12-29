using System.Windows;
using System.Windows.Controls;
using AcademicDebtWPF.Api;

namespace AcademicDebtWPF.Dialogs;

public partial class DebtDialog : Window
{
    private List<GroupRecord> _groups = [];
    private DebtSelection? _options;
    private long? _currentTeacherId;
    private bool _updating = true;
    public DebtRecord? Result { get; private set; }

    public DebtDialog()
    {
        InitializeComponent();
        DeadlinePicker.SelectedDate = DateTime.Today.AddDays(14);
        AttestationBox.SelectedIndex = 0;
        SemesterBox.SelectedIndex = 0;
        _updating = false;
    }

    public async Task LoadOptionsAsync(DebtRecord? debt = null)
    {
        _updating = true;
        try
        {
            if (PromptDialog.IsRole("teacher"))
                _currentTeacherId = PromptDialog.CurrentUserId("teacherId")
                    ?? throw new InvalidOperationException("В профиле не указан преподаватель. Войдите в приложение заново.");
            var studentsTask = ApiClient.GetAsync<List<StudentRecord>>("api/students");
            var groupsTask = ApiClient.GetAsync<List<GroupRecord>>("api/groups");
            var subjectsTask = ApiClient.GetCatalogAsync<List<SubjectRecord>>("api/subjects");
            var teachersTask = ApiClient.GetCatalogAsync<List<TeacherRecord>>("api/teachers");
            var assignmentsTask = ApiClient.GetCatalogAsync<List<AssignmentRecord>>("api/teachingassignments");
            await Task.WhenAll(studentsTask, groupsTask, subjectsTask, teachersTask, assignmentsTask);
            _groups = groupsTask.Result;
            _options = new DebtSelection(studentsTask.Result, subjectsTask.Result.Data,
                teachersTask.Result.Data, assignmentsTask.Result.Data, _currentTeacherId);
            var offline = subjectsTask.Result.IsOffline || teachersTask.Result.IsOffline || assignmentsTask.Result.IsOffline;
            var demo = string.Equals(PromptDialog.CurrentUserValue("isOffline"), "true", StringComparison.OrdinalIgnoreCase);
            var reserved = new List<string>();
            if (subjectsTask.Result.IsOffline) reserved.Add("дисциплины");
            if (teachersTask.Result.IsOffline) reserved.Add("преподаватели");
            if (assignmentsTask.Result.IsOffline) reserved.Add("закрепления");
            SourceLabel.Text = demo ? "Тестовые данные" : offline ? "Резервные справочники" : "Учебное расписание";
            SourceNote.Text = (demo ? "Преподаватели и дисциплины взяты из локальных заглушек. "
                : offline ? $"Резервные справочники: {string.Join(", ", reserved)}. "
                : "Преподаватели, дисциплины и закрепления загружены из расписания. ")
                + "Студенты и группы — из приёмной комиссии.";
            var students = _options.Students();
            StudentBox.ItemsSource = students;
            StudentBox.SelectedItem = debt == null ? students.FirstOrDefault() : students.FirstOrDefault(s => s.Id == debt.StudentId);
            if (debt != null)
            {
                AttestationBox.SelectedIndex = debt.AttestationType;
                SemesterBox.SelectedIndex = Math.Clamp(debt.Semester - 1, 0, 7);
                DeadlinePicker.SelectedDate = debt.Deadline.ToDateTime(TimeOnly.MinValue);
                WindowTitle.Text = "Изменить задолженность";
                SaveButton.Content = "Сохранить изменения";
            }
            UpdateSubjects(debt?.SubjectId, debt?.TeacherId);
            if (students.Count == 0) ShowError("Нет студентов с группами, доступными вашему преподавателю.");
            else if (debt != null && StudentBox.SelectedItem == null)
                ShowError("Студент этой задолженности отсутствует в доступном справочнике. Выберите студента вручную.");
        }
        finally { _updating = false; }
        UpdateSummary();
    }

    private void Student_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_updating) return;
        ClearError();
        var subjectId = (SubjectBox.SelectedItem as SubjectRecord)?.Id;
        var teacherId = (TeacherBox.SelectedItem as TeacherRecord)?.Id;
        _updating = true;
        try { UpdateSubjects(subjectId, teacherId); }
        finally { _updating = false; }
        UpdateSummary();
    }

    private void Subject_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_updating) return;
        ClearError();
        var teacherId = (TeacherBox.SelectedItem as TeacherRecord)?.Id;
        _updating = true;
        try { UpdateTeachers(teacherId); }
        finally { _updating = false; }
        UpdateSummary();
    }

    private void UpdateSubjects(long? preferredSubjectId, long? preferredTeacherId)
    {
        var student = StudentBox.SelectedItem as StudentRecord;
        GroupBox.Text = student == null ? "" : _groups.FirstOrDefault(g => g.Id == student.GroupId)?.Name
            ?? student.GroupName ?? "Группа не указана";
        var subjects = _options?.Subjects(student?.GroupId) ?? [];
        SubjectBox.ItemsSource = subjects;
        SubjectBox.SelectedItem = preferredSubjectId.HasValue
            ? subjects.FirstOrDefault(s => s.Id == preferredSubjectId) : subjects.Count == 1 ? subjects[0] : null;
        SubjectBox.IsEnabled = subjects.Count > 0;
        UpdateTeachers(preferredTeacherId);
    }

    private void UpdateTeachers(long? preferredTeacherId)
    {
        var student = StudentBox.SelectedItem as StudentRecord;
        var subject = SubjectBox.SelectedItem as SubjectRecord;
        var teachers = _options?.Teachers(student?.GroupId, subject?.Id) ?? [];
        TeacherBox.ItemsSource = teachers;
        TeacherBox.SelectedItem = preferredTeacherId.HasValue && teachers.Any(t => t.Id == preferredTeacherId)
            ? teachers.First(t => t.Id == preferredTeacherId) : teachers.Count == 1 ? teachers[0] : null;
        TeacherBox.IsEnabled = _currentTeacherId == null && teachers.Count > 1;
        SelectionHint.Text = student == null ? "Выберите студента."
            : SubjectBox.Items.Count == 0 ? "Для этой группы нет доступных закреплений по дисциплинам."
            : subject == null ? "Выберите дисциплину из списка."
            : teachers.Count == 0 ? "За этой дисциплиной в выбранной группе нет доступного преподавателя."
            : _currentTeacherId.HasValue ? "Задолженность будет закреплена за вами."
            : teachers.Count == 1 ? "Преподаватель определён по закреплению за дисциплиной и группой."
            : "Выберите одного из преподавателей этой дисциплины.";
    }

    private void Form_Changed(object sender, RoutedEventArgs e)
    {
        if (_updating) return;
        ClearError();
        UpdateSummary();
    }

    private void UpdateSummary()
    {
        var student = StudentBox.SelectedItem as StudentRecord;
        var subject = SubjectBox.SelectedItem as SubjectRecord;
        var teacher = TeacherBox.SelectedItem as TeacherRecord;
        var valid = student != null && subject != null && teacher != null && _options?.IsValid(student, subject, teacher) == true;
        SaveButton.IsEnabled = valid && DeadlinePicker.SelectedDate is DateTime date && date.Date >= DateTime.Today;
        SelectionSummary.Text = valid ? $"{subject!.Name}\n{teacher!.DisplayName}" : "Выберите студента, дисциплину и преподавателя";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (StudentBox.SelectedItem is not StudentRecord student || student.GroupId is null)
        { ShowError("Выберите студента с указанной учебной группой."); return; }
        if (SubjectBox.SelectedItem is not SubjectRecord subject || TeacherBox.SelectedItem is not TeacherRecord teacher ||
            _options?.IsValid(student, subject, teacher) != true)
        { ShowError("Выберите преподавателя, закреплённого за этой дисциплиной и группой."); return; }
        if (DeadlinePicker.SelectedDate is not DateTime deadline || deadline.Date < DateTime.Today)
        { ShowError("Укажите срок не раньше сегодняшнего дня."); return; }
        if ((AttestationBox.SelectedItem as ComboBoxItem)?.Tag is not string attestation ||
            (SemesterBox.SelectedItem as ComboBoxItem)?.Tag is not string semester)
        { ShowError("Выберите вид аттестации и семестр."); return; }
        Result = new DebtRecord
        {
            StudentId = student.Id, GroupId = student.GroupId.Value, SubjectId = subject.Id, TeacherId = teacher.Id,
            AttestationType = int.Parse(attestation), Semester = int.Parse(semester), Deadline = DateOnly.FromDateTime(deadline)
        };
        DialogResult = true;
    }

    private void ShowError(string message) { ErrorText.Text = message; ErrorText.Visibility = Visibility.Visible; }
    private void ClearError() { ErrorText.Text = ""; ErrorText.Visibility = Visibility.Collapsed; }
    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
