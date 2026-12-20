using System.Windows;
using System.Windows.Controls;
using FatStacks.Desktop.ViewModels;
using FatStacks.Infrastructure.Diagnostics;
using FatStacks.Infrastructure.Persistence.Entities;
namespace FatStacks.Desktop.Views;

public partial class SecuritySetupWindow : Window
{
    private readonly CancellationTokenSource reads;
    private readonly SecuritySetupViewModel model;
    public SecuritySetupWindow(SecuritySetupViewModel model)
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
            var definitions = await model.ListAsync(token);
            token.ThrowIfCancellationRequested();
            definitions.Insert(0, new SecurityEntity { Symbol = "New definition" });
            Precision.ItemsSource = Enumerable.Range(0, 9);
            Definition.ItemsSource = definitions;
            Definition.SelectedIndex = 0;
            Save.IsEnabled = true;
        }
        catch (Exception) when (token.IsCancellationRequested) { }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            DatabaseErrors.TraceFailure("SecuritySetupLoad", ex);
            Feedback.Text = "Could not load the active book. Close and reopen this window to retry.";
        }
    }
    private async void SaveForm(object sender, RoutedEventArgs e)
    {
        IsEnabled = false;
        try
        {
            var selected = (SecurityEntity)Definition.SelectedItem;
            var result = await model.SaveAsync(selected.SecurityId == 0 ? null : selected.SecurityId, Symbol.Text, SecurityName.Text, (byte)Precision.SelectedIndex);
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
            DatabaseErrors.TraceFailure("SecuritySetupSave", ex);
            Feedback.Text = "Save was not confirmed. Reload the book before retrying.";
        }
        finally { IsEnabled = true; }
    }
    private void SelectDefinition(object sender, SelectionChangedEventArgs e)
    {
        if (Definition.SelectedItem is not SecurityEntity security)
            return;
        Symbol.Text = security.SecurityId == 0 ? "" : security.Symbol;
        SecurityName.Text = security.Name;
        Precision.SelectedIndex = security.QuantityPrecision;
        Precision.IsEnabled = !security.PrecisionLocked;
    }
}
