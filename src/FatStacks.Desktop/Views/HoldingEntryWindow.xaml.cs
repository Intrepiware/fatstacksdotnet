using System.Globalization;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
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
    private readonly CancellationTokenSource reads;
    private readonly HoldingEntryViewModel model;
    public HoldingEntryWindow(HoldingEntryViewModel model, JournalRequest? original)
    {
        this.model = model;
        this.original = original;
        reads = CancellationTokenSource.CreateLinkedTokenSource(model.SessionReads);
        InitializeComponent();
        Closed += (_, _) => { reads.Cancel(); reads.Dispose(); };
        Closing += (_, e) => e.Cancel = !IsEnabled;
    }
    private async void SwitchBook(object sender, RoutedEventArgs e) => await ChangeBook(false);
    private async void DisconnectBook(object sender, RoutedEventArgs e) => await ChangeBook(true);
    private Task ChangeBook(bool disconnect) => Owner is MainWindow main
        ? main.ChangeBookFromEditorAsync(this, disconnect, initialInput is not null && initialInput != CurrentInput(), SaveDraftAsync) : Task.CompletedTask;
    private async void LoadForm(object sender, RoutedEventArgs e)
    {
        var token = reads.Token;
        try
        {
            await model.LoadAsync(token);
            token.ThrowIfCancellationRequested();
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
            Debit.SelectionChanged += (_, _) => ShowResetWarning();
            Credit.SelectionChanged += (_, _) => ShowResetWarning();
            Amount.TextChanged += (_, _) => ShowResetWarning();
            initialInput = CurrentInput();
            Save.IsEnabled = true;
        }
        catch (Exception) when (token.IsCancellationRequested) { }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            DatabaseErrors.TraceFailure("HoldingEntryLoad", ex);
            Feedback.Text = "Could not load the active book. Close and reopen this window to retry.";
        }
    }
    private async void SaveForm(object sender, RoutedEventArgs e)
    {
        if (await SaveDraftAsync())
            DialogResult = true;
    }
    private async Task<bool> SaveDraftAsync()
    {
        IsEnabled = false;
        try
        {
            if (ActionBox.SelectedItem is not HoldingAction action || Security.SelectedItem is not SecurityEntity security ||
                Debit.SelectedValue is not long debit || Credit.SelectedValue is not long credit || rejectedDate is not null || !DateTime.TryParse(DisplayedDate, CultureInfo.CurrentCulture, out var date))
            {
                Feedback.Text = "Select a security, both accounts and an accounting date.";
                return false;
            }
            Feedback.Text = await model.SaveAsync(action, security, debit, credit, Units.Text, Amount.Text, date, DescriptionBox.Text, original);
            return model.Saved is not null;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            DatabaseErrors.TraceFailure("HoldingEntrySave", ex);
            Feedback.Text = "Save was not confirmed. Reload the book before retrying.";
            return false;
        }
        finally { IsEnabled = true; }
    }
    private sealed record HoldingInput(object? Action, object? Security, object? Debit, object? Credit,
        string Date, string Units, string Amount, string Description);
    private HoldingInput? initialInput;
    private HoldingInput CurrentInput() => new(ActionBox.SelectedItem, Security.SelectedValue, Debit.SelectedValue,
        Credit.SelectedValue, rejectedDate ?? DisplayedDate, Units.Text, Amount.Text, DescriptionBox.Text);

    private string DisplayedDate => (Date.Template?.FindName("PART_TextBox", Date) as DatePickerTextBox)?.Text ?? Date.Text;
    private string? rejectedDate;
    private void ShowResetWarning() => ResetWarning.Text = HoldingEntryViewModel.ResetWarning(
        original, Debit.SelectedValue as long?, Credit.SelectedValue as long?, Amount.Text);

    private void InvalidDate(object? sender, DatePickerDateValidationErrorEventArgs e)
    {
        e.ThrowException = false;
        rejectedDate = e.Text;
        Feedback.Text = "Enter a valid date or press T for today.";
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (rejectedDate != e.Text)
                return;
            if (Date.Template.FindName("PART_TextBox", Date) is DatePickerTextBox input)
                input.Text = e.Text;
            rejectedDate = null;
        }));
    }
    private void DateShortcut(object sender, TextCompositionEventArgs e)
    {
        if (e.Text.Length != 1 || e.Text[0] is not ('t' or 'T' or '+' or '-') ||
            (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows)) != 0)
            return;
        e.Handled = true;
        if (!JournalDateInput.TryShortcut(e.Text[0], rejectedDate ?? DisplayedDate, model.Today, out var day, out var error))
        {
            Feedback.Text = error;
            return;
        }
        rejectedDate = null;
        Date.SelectedDate = day;
        Date.Text = day.ToString("d", CultureInfo.CurrentCulture);
        Feedback.Text = "";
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
