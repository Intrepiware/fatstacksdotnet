using System.Windows;
using System.Windows.Controls;
using FatStacks.Desktop.ViewModels;
using FatStacks.Infrastructure.Diagnostics;
using FatStacks.Core.Accounts;
using FatStacks.Core.Securities;
using FatStacks.Core.Journal;
using FatStacks.Infrastructure.Persistence.Entities;
namespace FatStacks.Desktop.Views;

public partial class HoldingEntryWindow : Window
{
    private readonly HoldingEntryViewModel model;
    public HoldingEntryWindow(HoldingEntryViewModel model, JournalRequest? original)
    {
        this.model = model;
        this.original = original;
        InitializeComponent();
        Closing += (_, e) => e.Cancel = !IsEnabled;
    }
    private async void LoadForm(object sender, RoutedEventArgs e)
    {
        try
        {
            await model.LoadAsync();
            Positions.ItemsSource = model.Positions;
            Security.ItemsSource = model.Securities;
            ActionBox.ItemsSource = Enum.GetValues<HoldingAction>();
            ActionBox.SelectedItem = original is null ? HoldingAction.Opening : (HoldingAction)original.EntryKind;
            ActionBox.IsEnabled = original is null;
            Date.SelectedDate = (original?.AccountingDate ?? model.Today).ToDateTime(TimeOnly.MinValue);
            if (original is not null)
            {
                var debit = original.Lines.Single(l => l.Debit > 0);
                Security.SelectedValue = debit.SecurityId;
                Debit.SelectedValue = debit.AccountId;
                Credit.SelectedValue = original.Lines.Single(l => l.Credit > 0).AccountId;
                Units.Text = debit.Quantity!.Value.ToString("F" + ((SecurityEntity)Security.SelectedItem).QuantityPrecision);
                Amount.Text = debit.Debit.ToString(model.Currency == "JPY" ? "F0" : "F2");
                DescriptionBox.Text = original.Description;
            }
            else
                Security.SelectedIndex = 0;
            AmountLabel.Content = $"Carrying amount ({model.Currency})";
            Save.IsEnabled = true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            DatabaseErrors.TraceFailure("HoldingEntryLoad", ex);
            Feedback.Text = "Could not load the active book. Close and reopen this window to retry.";
        }
    }
    private async void SaveForm(object sender, RoutedEventArgs e)
    {
        IsEnabled = false;
        try
        {
            if (ActionBox.SelectedItem is not HoldingAction action || Security.SelectedItem is not SecurityEntity security ||
                Debit.SelectedValue is not long debit || Credit.SelectedValue is not long credit || Date.SelectedDate is not DateTime date)
            {
                Feedback.Text = "Select a security, both accounts and an accounting date.";
                return;
            }
            Feedback.Text = await model.SaveAsync(action, security, debit, credit, Units.Text, Amount.Text, date, DescriptionBox.Text, original);
            if (model.Saved is not null)
            {
                IsEnabled = true;
                DialogResult = true;
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            DatabaseErrors.TraceFailure("HoldingEntrySave", ex);
            Feedback.Text = "Save was not confirmed. Reload the book before retrying.";
        }
        finally { IsEnabled = true; }
    }
    private readonly JournalRequest? original;
    private void SelectAction(object sender, SelectionChangedEventArgs e)
    {
        if (ActionBox.SelectedItem is not HoldingAction action)
            return;
        AccountSuggestion[] Choices(byte type) => model.Accounts.Where(a => a.TypeId == type &&
            (a.CloseDate is null || original?.Lines.Any(l => l.AccountId == a.AccountId) == true))
            .Select(a => new AccountSuggestion(a.AccountId, AccountCatalog.Path(a, model.Accounts))).ToArray();
        CreditLabel.Content = action == HoldingAction.Opening ? "Equity offset account" : "Source investment account";
        Debit.ItemsSource = Choices(6);
        Credit.ItemsSource = Choices(action == HoldingAction.Opening ? (byte)9 : (byte)6);
    }
}
