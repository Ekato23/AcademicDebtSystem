using System.Windows;
using System.Windows.Controls;
using AcademicDebtWPF.Api;

namespace AcademicDebtWPF.Dialogs;

public partial class DebtDialog : Window
{
    private List<AssignmentRecord> _assignments = [];
    private List<GroupRecord> _groups = [];
    private List<TeacherRecord> _teachers = [];
    private bool _initializing;
    public DebtRecord? Result { get; private set; }

    public DebtDialog()
    {
        InitializeComponent();
        DeadlinePicker.SelectedDate = DateTime.Today.AddDays(14);
        AttestationBox.SelectedIndex = 0;
        SemesterBox.SelectedIndex = 0;
    }

    public async Task LoadOptionsAsync(DebtRecord? debt = null)
    {
        _initializing = true;
        try
        {
            var studentsTask = ApiClient.GetAsync<List<StudentRecord>>("api/students");
            var groupsTask = ApiClient.GetAsync<List<GroupRecord>>("api/groups");
            var subjectsTask = ApiClient.GetAsync<List<SubjectRecord>>("api/subjects");
            var teachersTask = ApiClient.GetAsync<List<TeacherRecord>>("api/teachers");
            var assignmentsTask = ApiClient.GetAsync<List<AssignmentRecord>>("api/teachingassignments");
            await Task.WhenAll(studentsTask, groupsTask, subjectsTask, teachersTask, assignmentsTask);
            _groups = groupsTask.Result;
            _assignments = assignmentsTask.Result;

            StudentBox.ItemsSource = studentsTask.Result.Where(s => s.IsStudent).OrderBy(s => s.DisplayName).ToList();
            SubjectBox.ItemsSource = subjectsTask.Result.OrderBy(s => s.Name).ToList();
            _teachers = teachersTask.Result.OrderBy(t => t.LastName).ToList();
            TeacherBox.ItemsSource = _teachers;
            if (debt != null)
            {
                StudentBox.SelectedValuePath = nameof(StudentRecord.Id);
                StudentBox.SelectedValue = debt.StudentId;
                SubjectBox.SelectedValuePath = nameof(SubjectRecord.Id);
                SubjectBox.SelectedValue = debt.SubjectId;
                AttestationBox.SelectedIndex = debt.AttestationType;
                SemesterBox.SelectedIndex = Math.Clamp(debt.Semester - 1, 0, 7);
                DeadlinePicker.SelectedDate = debt.Deadline.ToDateTime(TimeOnly.MinValue);
                WindowTitle.Text = "Изменить задолженность";
            }
            else
            {
                StudentBox.SelectedIndex = StudentBox.Items.Count > 0 ? 0 : -1;
                SubjectBox.SelectedIndex = SubjectBox.Items.Count > 0 ? 0 : -1;
            }
        }
        finally { _initializing = false; }
        UpdateStudentAndTeachers();
        if (debt != null) TeacherBox.SelectedValue = debt.TeacherId;
    }

    private void Student_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_initializing) UpdateStudentAndTeachers();
    }

    private void Subject_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_initializing) UpdateStudentAndTeachers();
    }

    private void UpdateStudentAndTeachers()
    {
        if (StudentBox.SelectedItem is not StudentRecord student)
        {
            GroupBox.Text = "";
            return;
        }

        var group = _groups.FirstOrDefault(g => g.Id == student.GroupId);
        GroupBox.Text = group?.Name ?? student.GroupName ?? "Группа не указана";
        var subjectId = (SubjectBox.SelectedItem as SubjectRecord)?.Id;
        var allowed = _assignments.Where(a => a.GroupId == student.GroupId && a.SubjectId == subjectId)
            .Select(a => a.TeacherId).ToHashSet();
        var oldId = (TeacherBox.SelectedItem as TeacherRecord)?.Id;
        var teachers = _teachers.Where(t => allowed.Contains(t.Id)).ToList();
        TeacherBox.ItemsSource = teachers;
        TeacherBox.SelectedValuePath = nameof(TeacherRecord.Id);
        TeacherBox.SelectedValue = oldId.HasValue && allowed.Contains(oldId.Value) ? oldId.Value : teachers.FirstOrDefault()?.Id;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (StudentBox.SelectedItem is not StudentRecord student || student.GroupId is null)
        { ErrorText.Text = "Выберите студента с указанной учебной группой."; return; }
        if (SubjectBox.SelectedItem is not SubjectRecord subject || TeacherBox.SelectedItem is not TeacherRecord teacher)
        { ErrorText.Text = "Для выбранной группы нет преподавателя, закреплённого за этой дисциплиной."; return; }
        if (DeadlinePicker.SelectedDate is not DateTime deadline || deadline.Date < DateTime.Today)
        { ErrorText.Text = "Укажите срок не раньше сегодняшнего дня."; return; }
        if ((AttestationBox.SelectedItem as ComboBoxItem)?.Tag is not string attestation ||
            (SemesterBox.SelectedItem as ComboBoxItem)?.Tag is not string semester)
        { ErrorText.Text = "Выберите вид аттестации и семестр."; return; }

        Result = new DebtRecord
        {
            StudentId = student.Id,
            GroupId = student.GroupId.Value,
            SubjectId = subject.Id,
            TeacherId = teacher.Id,
            AttestationType = int.Parse(attestation),
            Semester = int.Parse(semester),
            Deadline = DateOnly.FromDateTime(deadline)
        };
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
