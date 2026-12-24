using System.Windows.Controls;
using AcademicDebtWPF.Api;

namespace AcademicDebtWPF.Pages;

public partial class DocumentsPage : Page
{
    private List<DocumentRow> _rows = [];
    private long? CreatorId => PromptDialog.CurrentUserId("teacherId");
    public DocumentsPage()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        StatusMessage.Text = "Загружаю документы…";
        try
        {
            var ordersTask = ApiClient.GetAsync<List<OrderRecord>>("api/orders");
            var referralsTask = ApiClient.GetAsync<List<ReferralRecord>>("api/referrals");
            await Task.WhenAll(ordersTask, referralsTask);
            _rows = ordersTask.Result.Select(x => new DocumentRow { Id = x.Id, Type = "Распоряжение", Number = x.Number, Date = x.CreatedAt.ToString("dd.MM.yyyy"), RelatedId = "—", FilePath = x.FilePath ?? "" })
                .Concat(referralsTask.Result.Select(x => new DocumentRow { Id = x.Id, Type = "Направление", Number = x.Number, Date = x.CreatedAt.ToString("dd.MM.yyyy"), RelatedId = x.AttemptId.ToString(), FilePath = x.FilePath ?? "" }))
                .OrderByDescending(x => x.Date).ToList();
            DocumentsGrid.ItemsSource = _rows;
            StatusMessage.Text = $"Распоряжений: {ordersTask.Result.Count}; направлений: {referralsTask.Result.Count}.";
        }
        catch (Exception ex) { StatusMessage.Text = "Не удалось загрузить документы: " + ex.Message; }
    }

    private async void CreateOrder_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        var number = PromptDialog.Ask("Новое распоряжение", "Номер распоряжения"); if (string.IsNullOrWhiteSpace(number)) return;
        var path = PromptDialog.Ask("Новое распоряжение", "Ссылка или путь к файлу (необязательно)"); if (path == null) return;
        var creator = CreatorId ?? PromptDialog.AskLong("Новое распоряжение", "ID преподавателя, оформившего документ"); if (creator == null) return;
        try { await ApiClient.PostAsync<OrderRecord>("api/orders", new { number, createdBy = creator.Value, filePath = string.IsNullOrWhiteSpace(path) ? null : path }); await LoadAsync(); }
        catch (Exception ex) { StatusMessage.Text = "Не удалось создать распоряжение: " + ex.Message; }
    }

    private async void EditOrder_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DocumentsGrid.SelectedItem is not DocumentRow { Type: "Распоряжение" } selected) { StatusMessage.Text = "Выберите распоряжение в таблице."; return; }
        var number = PromptDialog.Ask("Изменить распоряжение", "Номер распоряжения", selected.Number); if (string.IsNullOrWhiteSpace(number)) return;
        var path = PromptDialog.Ask("Изменить распоряжение", "Ссылка или путь к файлу", selected.FilePath); if (path == null) return;
        try { await ApiClient.PutAsync<OrderRecord>($"api/orders/{selected.Id}", new { number, filePath = string.IsNullOrWhiteSpace(path) ? null : path }); await LoadAsync(); }
        catch (Exception ex) { StatusMessage.Text = "Не удалось изменить распоряжение: " + ex.Message; }
    }

    private async void CreateReferral_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        var attemptId = PromptDialog.AskLong("Новое направление", "Введите ID попытки пересдачи"); if (attemptId == null) return;
        var number = PromptDialog.Ask("Новое направление", "Номер направления"); if (string.IsNullOrWhiteSpace(number)) return;
        var path = PromptDialog.Ask("Новое направление", "Ссылка или путь к файлу (необязательно)"); if (path == null) return;
        var creator = CreatorId ?? PromptDialog.AskLong("Новое направление", "ID преподавателя, оформившего документ"); if (creator == null) return;
        try { await ApiClient.PostAsync<ReferralRecord>("api/referrals", new { attemptId, number, createdBy = creator.Value, filePath = string.IsNullOrWhiteSpace(path) ? null : path }); await LoadAsync(); }
        catch (Exception ex) { StatusMessage.Text = "Не удалось создать направление: " + ex.Message; }
    }

    private sealed class DocumentRow { public long Id { get; set; } public string Type { get; set; } = ""; public string Number { get; set; } = ""; public string Date { get; set; } = ""; public string RelatedId { get; set; } = ""; public string FilePath { get; set; } = ""; }
}
