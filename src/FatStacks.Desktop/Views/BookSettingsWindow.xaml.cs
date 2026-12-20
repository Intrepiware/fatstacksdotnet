using System.Windows;
using FatStacks.Desktop.ViewModels;
using FatStacks.Infrastructure.Diagnostics;

namespace FatStacks.Desktop.Views;

public partial class BookSettingsWindow : Window
{
    private readonly CancellationTokenSource reads;
    private readonly BookSettingsViewModel model;
    public BookSettingsWindow(BookSettingsViewModel model)
    {
        this.model = model;

        reads = CancellationTokenSource.CreateLinkedTokenSource(model.SessionReads);
        InitializeComponent();
        Closed += (_, _) => { reads.Cancel(); reads.Dispose(); };
        Closing += (_, e) => e.Cancel = !IsEnabled;
    }
    private async void LoadForm(object sender, RoutedEventArgs e)
    {
        var token = reads.Token;
        try
        {
            var settings = await model.LoadAsync(token);
            token.ThrowIfCancellationRequested();
            BookName.Text = settings.Name;
            Currency.ItemsSource = new[] { "USD", "EUR", "JPY" };
            Currency.SelectedItem = settings.Currency;
            Currency.IsEnabled = !settings.Locked;
            if (settings.Locked)
                Feedback.Text = "Currency is fixed after the first entry.";
            Zone.ItemsSource = TimeZoneInfo.GetSystemTimeZones();
            Zone.SelectedValue = settings.TimeZone;
            Save.IsEnabled = true;
        }
        catch (Exception) when (token.IsCancellationRequested) { }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            DatabaseErrors.TraceFailure("BookSettingsLoad", ex);
            Feedback.Text = "Could not load the active book. Close and reopen this window to retry.";
        }
    }
    private async void SaveForm(object sender, RoutedEventArgs e)
    {
        IsEnabled = false;
        try
        {
            if (Currency.SelectedItem is not string currency || Zone.SelectedValue is not string zone)
                return;
            var result = await model.SaveAsync(BookName.Text, currency, zone);
            if (result.IsSuccess)
            {
                IsEnabled = true;
                DialogResult = true;
            }
            else
                Feedback.Text = result.Message;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            DatabaseErrors.TraceFailure("BookSettingsSave", ex);
            Feedback.Text = "Save was not confirmed. Reload the book before retrying.";
        }
        finally { IsEnabled = true; }
    }

}
