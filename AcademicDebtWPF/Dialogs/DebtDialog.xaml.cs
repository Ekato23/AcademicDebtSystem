using System;
using System.Windows;
using System.Windows.Controls;

namespace AcademicDebtWPF.Dialogs
{
    public partial class DebtDialog : Window
    {
        public string StudentName { get; private set; } = string.Empty;
        public string GroupName { get; private set; } = string.Empty;
        public string SubjectName { get; private set; } = string.Empty;
        public string AttestationType { get; private set; } = string.Empty;
        public string Semester { get; private set; } = string.Empty;
        public DateTime Deadline { get; private set; }

        public DebtDialog()
        {
            InitializeComponent();
            DeadlinePicker.SelectedDate = DateTime.Today.AddDays(14);
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(StudentNameBox.Text) ||
                string.IsNullOrWhiteSpace(GroupNameBox.Text) ||
                string.IsNullOrWhiteSpace(SubjectBox.Text))
            {
                MessageBox.Show("Заполни ФИО, группу и дисциплину.", "Не все данные заполнены", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (DeadlinePicker.SelectedDate is not DateTime deadline || deadline.Date < DateTime.Today)
            {
                MessageBox.Show("Выбери срок сдачи не раньше сегодняшнего дня.", "Проверь срок сдачи", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StudentName = StudentNameBox.Text.Trim();
            GroupName = GroupNameBox.Text.Trim();
            SubjectName = SubjectBox.Text.Trim();
            AttestationType = (AttestationBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? string.Empty;
            Semester = (SemesterBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? string.Empty;
            Deadline = deadline;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
