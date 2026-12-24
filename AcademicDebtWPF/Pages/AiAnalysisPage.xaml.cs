using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AcademicDebtWPF.Services;
using Common.DTOs;

namespace AcademicDebtWPF.Pages;

public partial class AiAnalysisPage : Page
{
    private AcademicApiClient? api;
    private CancellationTokenSource? operation;
    private DebtAiContext? context;
    private bool busy;

    public AiAnalysisPage() => InitializeComponent();

    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        if (busy) return;
        if (string.IsNullOrWhiteSpace(LoginBox.Text) || string.IsNullOrWhiteSpace(PasswordBox.Password))
        { ShowStatus("Введите логин и пароль.", true); return; }
        var ct = StartOperation("Входим и загружаем ваши задолженности…");
        try
        {
            api?.Dispose();
            api = new AcademicApiClient(ApiAddress.Text);
            var profile = await api.LoginAsync(LoginBox.Text.Trim(), PasswordBox.Password, ct);
            var debts = await api.GetDebtsAsync(ct);
            var subjects = await api.GetSubjectsAsync(ct);
            DebtSelector.ItemsSource = debts.Select(debt => new DebtChoice(debt.Id,
                $"{subjects.FirstOrDefault(s => s.Id == debt.SubjectId)?.Name ?? $"Дисциплина №{debt.SubjectId}"} • до {debt.Deadline:dd.MM.yyyy}")).ToList();
            ProfileText.Text = profile.Login ?? profile.Email ?? "Студент";
            LoginPanel.Visibility = Visibility.Collapsed;
            AnalysisPanel.Visibility = Visibility.Visible;
            EmptyDebtsText.Visibility = debts.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            ShowStatus(debts.Count == 0 ? "Задолженностей пока нет." : "Выберите задолженность для анализа.");
        }
        catch (Exception ex) when (IsRequestError(ex)) { ShowError(ex); }
        finally { PasswordBox.Clear(); FinishOperation(); }
        if (AnalysisPanel.Visibility == Visibility.Visible && DebtSelector.Items.Count > 0) DebtSelector.SelectedIndex = 0;
    }

    private async void Debt_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (busy || api == null || DebtSelector.SelectedItem is not DebtChoice debt) return;
        context = null;
        CommentText.Clear(); DescriptionText.Clear(); GeneratedText.Text = "";
        AnalysisText.Text = "Нажмите «Анализ ИИ», чтобы получить рекомендации.";
        var ct = StartOperation("Загружаем комментарий преподавателя…");
        try
        {
            ShowContext(await api.GetContextAsync(debt.Id, ct));
            ShowStatus("Комментарий и описание готовы к анализу.");
        }
        catch (Exception ex) when (IsRequestError(ex)) { ShowError(ex); }
        finally { FinishOperation(); }
    }

    private async void Analyze_Click(object sender, RoutedEventArgs e)
    {
        if (busy || api == null || context == null) return;
        var ct = StartOperation("ИИ анализирует замечание и описание дисциплины…");
        try
        {
            var result = await api.AnalyzeAsync(context.DebtId, ct);
            ShowContext(result.Context);
            AnalysisText.Text = result.Analysis;
            GeneratedText.Text = $"Подготовлено {result.GeneratedAt.ToLocalTime():dd.MM.yyyy HH:mm}";
            ShowStatus("Рекомендации готовы. Их можно выделить и скопировать.");
        }
        catch (Exception ex) when (IsRequestError(ex)) { ShowError(ex); }
        finally { FinishOperation(); }
    }

    private void ShowContext(DebtAiContext value)
    {
        context = value;
        CommentText.Text = value.TeacherComment;
        DescriptionText.Text = value.SubjectDescription;
    }

    private CancellationToken StartOperation(string status)
    {
        operation?.Dispose();
        operation = new CancellationTokenSource();
        busy = true;
        UpdateControls();
        ShowStatus(status);
        return operation.Token;
    }

    private void FinishOperation() { busy = false; UpdateControls(); }
    private void UpdateControls()
    {
        LoginButton.IsEnabled = !busy;
        LogoutButton.IsEnabled = !busy;
        DebtSelector.IsEnabled = !busy;
        AnalyzeButton.IsEnabled = !busy && context != null;
        CancelButton.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
    }

    private static bool IsRequestError(Exception ex) => ex is HttpRequestException or InvalidOperationException or OperationCanceledException or JsonException;
    private void ShowError(Exception ex) => ShowStatus(ex is OperationCanceledException ? "Запрос отменён или время ожидания истекло."
        : ex is HttpRequestException ? "Не удалось связаться с сервером. Проверьте адрес и запуск API."
        : ex is JsonException ? "Сервер вернул некорректные данные. Проверьте работу API." : ex.Message, true);

    private void ShowStatus(string text, bool error = false)
    {
        StatusText.Text = text;
        StatusText.Foreground = (Brush)FindResource(error ? "ErrorBrush" : "GrayBrush");
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        api?.Dispose(); api = null; context = null;
        DebtSelector.ItemsSource = null;
        CommentText.Clear(); DescriptionText.Clear(); AnalysisText.Clear(); GeneratedText.Text = "";
        AnalysisPanel.Visibility = Visibility.Collapsed; LoginPanel.Visibility = Visibility.Visible;
        ShowStatus("Вы вышли из учётной записи.");
        UpdateControls();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => operation?.Cancel();
    private void Page_Unloaded(object sender, RoutedEventArgs e) => operation?.Cancel();
    private sealed record DebtChoice(long Id, string DisplayName);
}
