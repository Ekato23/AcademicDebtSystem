using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AcademicDebtWPF.Api;
using Common.DTOs;

namespace AcademicDebtWPF.Pages;

public partial class AiAnalysisPage : Page
{
    private CancellationTokenSource? operation;
    private DebtAiContext? context;
    private bool busy;

    public AiAnalysisPage() => InitializeComponent();

    private async void Page_Loaded(object sender, RoutedEventArgs e)
    {
        if (!busy) await LoadDebtsAsync();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        if (!busy) await LoadDebtsAsync();
    }

    private async Task LoadDebtsAsync()
    {
        if (!ApiClient.IsAuthenticated || !PromptDialog.IsRole("student"))
        {
            ClearSession();
            ShowStatus("Войдите под учётной записью студента.", true);
            return;
        }
        ClearSession();
        var ct = StartOperation("Загружаем ваши задолженности…");
        try
        {
            var debts = await ApiClient.GetAsync<List<DebtRecord>>("api/debts", ct);
            var subjects = await ApiClient.GetAsync<List<SubjectRecord>>("api/Subjects", ct);
            ct.ThrowIfCancellationRequested();
            DebtSelector.ItemsSource = debts.Select(debt => new DebtChoice(debt.Id,
                $"{subjects.FirstOrDefault(s => s.Id == debt.SubjectId)?.Name ?? $"Дисциплина №{debt.SubjectId}"} • до {debt.Deadline:dd.MM.yyyy}")).ToList();
            ProfileText.Text = PromptDialog.CurrentUserValue("login") ?? PromptDialog.CurrentUserValue("email") ?? "Студент";
            EmptyDebtsText.Visibility = debts.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            ShowStatus(debts.Count == 0 ? "Задолженностей пока нет." : "Выберите задолженность для анализа.");
        }
        catch (Exception ex) when (IsRequestError(ex)) { ShowError(ex); }
        finally { FinishOperation(); }
        if (!ct.IsCancellationRequested && DebtSelector.Items.Count > 0) DebtSelector.SelectedIndex = 0;
    }

    private async void Debt_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (busy || !ApiClient.IsAuthenticated || DebtSelector.SelectedItem is not DebtChoice debt) return;
        context = null;
        CommentText.Clear(); DescriptionText.Clear(); GeneratedText.Text = "";
        AnalysisText.Text = "Нажмите «Анализ ИИ», чтобы получить рекомендации.";
        var ct = StartOperation("Загружаем комментарий преподавателя…");
        try
        {
            var value = await ApiClient.GetAsync<DebtAiContext>($"api/debts/{debt.Id}/ai/context", ct);
            ct.ThrowIfCancellationRequested();
            ShowContext(value);
            ShowStatus("Комментарий и описание готовы к анализу.");
        }
        catch (Exception ex) when (IsRequestError(ex)) { ShowError(ex); }
        finally { FinishOperation(); }
    }

    private async void Analyze_Click(object sender, RoutedEventArgs e)
    {
        if (busy || !ApiClient.IsAuthenticated || context == null) return;
        var ct = StartOperation("ИИ анализирует замечание и описание дисциплины…");
        try
        {
            var result = await ApiClient.PostAsync<DebtAiAnalysis>($"api/debts/{context.DebtId}/ai/analysis", new { }, ct);
            ct.ThrowIfCancellationRequested();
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
        RefreshButton.IsEnabled = !busy;
        DebtSelector.IsEnabled = !busy;
        AnalyzeButton.IsEnabled = !busy && context != null;
        CancelButton.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
    }

    private static bool IsRequestError(Exception ex) => ex is ApiException or HttpRequestException or InvalidOperationException or OperationCanceledException or JsonException;
    private void ShowError(Exception ex) => ShowStatus(ex is OperationCanceledException ? "Запрос отменён или время ожидания истекло."
        : ex is HttpRequestException ? "Не удалось связаться с сервером. Проверьте адрес и запуск API."
        : ex is JsonException ? "Сервер вернул некорректные данные. Проверьте работу API." : ex.Message, true);

    private void ShowStatus(string text, bool error = false)
    {
        StatusText.Text = text;
        StatusText.Foreground = (Brush)FindResource(error ? "ErrorBrush" : "GrayBrush");
    }

    public void ClearSession()
    {
        operation?.Cancel();
        context = null;
        DebtSelector.ItemsSource = null;
        ProfileText.Text = "";
        CommentText.Clear(); DescriptionText.Clear(); AnalysisText.Clear(); GeneratedText.Text = "";
        EmptyDebtsText.Visibility = Visibility.Collapsed;
        UpdateControls();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => operation?.Cancel();
    private void Page_Unloaded(object sender, RoutedEventArgs e) => operation?.Cancel();
    private sealed record DebtChoice(long Id, string DisplayName);
}
