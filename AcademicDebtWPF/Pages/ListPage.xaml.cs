using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using AcademicDebtWPF.Dialogs;

namespace AcademicDebtWPF.Pages
{
    public partial class ListPage : Page
    {
        private readonly ObservableCollection<DebtRow> _debts;
        private readonly ICollectionView _debtsView;

        public ListPage()
        {
            InitializeComponent();

            _debts = new ObservableCollection<DebtRow>
            {
                new DebtRow { StudentName = "Иванов Иван", GroupName = "ИСП-23-1", SubjectName = "Программирование", AttestationType = "Экзамен", Semester = "1 семестр", Deadline = DateTime.Today.AddDays(4), Status = "Открытая" },
                new DebtRow { StudentName = "Петрова Анна", GroupName = "ИСП-23-1", SubjectName = "Базы данных", AttestationType = "Зачёт", Semester = "1 семестр", Deadline = DateTime.Today.AddDays(2), Status = "Открытая" },
                new DebtRow { StudentName = "Сидоров Максим", GroupName = "ИСП-23-2", SubjectName = "Информационные системы", AttestationType = "Экзамен", Semester = "2 семестр", Deadline = DateTime.Today.AddDays(-2), Status = "Закрытая" },
                new DebtRow { StudentName = "Кузнецова Мария", GroupName = "ИСП-23-2", SubjectName = "Программирование", AttestationType = "Экзамен", Semester = "2 семестр", Deadline = DateTime.Today.AddDays(6), Status = "Открытая" },
                new DebtRow { StudentName = "Смирнов Алексей", GroupName = "ИСП-23-1", SubjectName = "Базы данных", AttestationType = "Зачёт", Semester = "1 семестр", Deadline = DateTime.Today.AddDays(-1), Status = "Закрытая" }
            };

            _debtsView = CollectionViewSource.GetDefaultView(_debts);
            DebtsGrid.ItemsSource = _debtsView;

            LoadFilters();
            SearchBox.TextChanged += Filters_Changed;
            GroupFilter.SelectionChanged += Filters_Changed;
            StatusFilter.SelectionChanged += Filters_Changed;
            SubjectFilter.SelectionChanged += Filters_Changed;
            SemesterFilter.SelectionChanged += Filters_Changed;
            AttestationFilter.SelectionChanged += Filters_Changed;
            SortFilter.SelectionChanged += Filters_Changed;

            UpdateStatistics();
            ApplyFilters();
        }

        private void LoadFilters()
        {
            FillFilter(GroupFilter, _debts.Select(debt => debt.GroupName));
            FillFilter(SubjectFilter, _debts.Select(debt => debt.SubjectName));
        }

        private static void FillFilter(ComboBox comboBox, System.Collections.Generic.IEnumerable<string> values)
        {
            comboBox.Items.Clear();
            comboBox.Items.Add("Все");

            foreach (string value in values.Distinct().OrderBy(value => value))
                comboBox.Items.Add(value);

            comboBox.SelectedIndex = 0;
        }

        private static string GetFilterValue(ComboBox comboBox)
        {
            if (comboBox.SelectedItem is ComboBoxItem item)
                return item.Content?.ToString() ?? "Все";

            return comboBox.SelectedItem?.ToString() ?? "Все";
        }

        private void Filters_Changed(object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            string search = SearchBox.Text.Trim();
            string group = GetFilterValue(GroupFilter);
            string status = GetFilterValue(StatusFilter);
            string subject = GetFilterValue(SubjectFilter);
            string semester = GetFilterValue(SemesterFilter);
            string attestation = GetFilterValue(AttestationFilter);
            string sort = GetFilterValue(SortFilter);

            _debtsView.Filter = item =>
            {
                if (item is not DebtRow debt)
                    return false;

                bool matchesSearch = string.IsNullOrWhiteSpace(search) ||
                    debt.StudentName.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                    debt.GroupName.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                    debt.SubjectName.Contains(search, StringComparison.CurrentCultureIgnoreCase);

                return matchesSearch &&
                    (group == "Все" || debt.GroupName == group) &&
                    (status == "Все" || debt.Status == status) &&
                    (subject == "Все" || debt.SubjectName == subject) &&
                    (semester == "Все" || debt.Semester == semester) &&
                    (attestation == "Все" || debt.AttestationType == attestation);
            };

            _debtsView.SortDescriptions.Clear();
            string sortProperty = sort switch
            {
                "По группе" => nameof(DebtRow.GroupName),
                "По дате" => nameof(DebtRow.Deadline),
                _ => nameof(DebtRow.StudentName)
            };
            _debtsView.SortDescriptions.Add(new SortDescription(sortProperty, ListSortDirection.Ascending));
            _debtsView.Refresh();
        }

        private void UpdateStatistics()
        {
            TotalCount.Text = _debts.Count.ToString();
            OpenCount.Text = _debts.Count(debt => debt.Status == "Открытая").ToString();
            ClosedCount.Text = _debts.Count(debt => debt.Status == "Закрытая").ToString();
        }

        private void ResetFilters_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Clear();
            GroupFilter.SelectedIndex = 0;
            StatusFilter.SelectedIndex = 0;
            SubjectFilter.SelectedIndex = 0;
            SemesterFilter.SelectedIndex = 0;
            AttestationFilter.SelectedIndex = 0;
            SortFilter.SelectedIndex = 0;
            ApplyFilters();
        }

        private void AddDebt_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new DebtDialog
            {
                Owner = Window.GetWindow(this)
            };

            if (dialog.ShowDialog() != true)
                return;

            _debts.Add(new DebtRow
            {
                StudentName = dialog.StudentName,
                GroupName = dialog.GroupName,
                SubjectName = dialog.SubjectName,
                AttestationType = dialog.AttestationType,
                Semester = dialog.Semester,
                Deadline = dialog.Deadline,
                Status = "Открытая"
            });

            LoadFilters();
            UpdateStatistics();
            ApplyFilters();
        }
    }

    public class DebtRow
    {
        public string StudentName { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public string AttestationType { get; set; } = string.Empty;
        public string Semester { get; set; } = string.Empty;
        public DateTime Deadline { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
