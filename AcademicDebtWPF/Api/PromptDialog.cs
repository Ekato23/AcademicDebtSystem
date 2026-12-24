using System.Windows;
using System.Windows.Controls;

namespace AcademicDebtWPF.Api;

public static class PromptDialog
{
    public static string? Ask(string title, string prompt, string value = "")
    {
        var window = new Window { Title = title, Width = 430, Height = 190, WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize, Background = System.Windows.Media.Brushes.White };
        var layout = new StackPanel { Margin = new Thickness(18) };
        layout.Children.Add(new TextBlock { Text = prompt, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        var input = new TextBox { Text = value, MinHeight = 32, Padding = new Thickness(6) };
        layout.Children.Add(input);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        var cancel = new Button { Content = "Отмена", Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 0, 8, 0), IsCancel = true };
        var save = new Button { Content = "Продолжить", Padding = new Thickness(12, 6, 12, 6), IsDefault = true };
        buttons.Children.Add(cancel); buttons.Children.Add(save); layout.Children.Add(buttons); window.Content = layout;
        string? result = null;
        save.Click += (_, _) => { result = input.Text.Trim(); window.DialogResult = true; };
        input.Focus();
        return window.ShowDialog() == true ? result : null;
    }

    public static long? AskLong(string title, string prompt)
    {
        var value = Ask(title, prompt);
        return long.TryParse(value, out var number) && number > 0 ? number : null;
    }

    public static bool IsRole(string role)
    {
        if (ApiClient.CurrentUser is not System.Text.Json.JsonElement user || user.ValueKind != System.Text.Json.JsonValueKind.Object) return false;
        return user.EnumerateObject().Any(p => p.Name.Equals("role", StringComparison.OrdinalIgnoreCase) && p.Value.ToString().Equals(role, StringComparison.OrdinalIgnoreCase));
    }

    public static long? CurrentUserId(string field)
    {
        if (ApiClient.CurrentUser is System.Text.Json.JsonElement user && user.ValueKind == System.Text.Json.JsonValueKind.Object)
            foreach (var property in user.EnumerateObject())
                if (property.Name.Equals(field, StringComparison.OrdinalIgnoreCase) && long.TryParse(property.Value.ToString(), out var id)) return id;
        return null;
    }

    public static string? CurrentUserValue(string field)
    {
        if (ApiClient.CurrentUser is System.Text.Json.JsonElement user && user.ValueKind == System.Text.Json.JsonValueKind.Object)
            foreach (var property in user.EnumerateObject())
                if (property.Name.Equals(field, StringComparison.OrdinalIgnoreCase)) return property.Value.ToString();
        return null;
    }
}
