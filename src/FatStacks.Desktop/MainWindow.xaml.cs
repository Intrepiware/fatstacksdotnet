using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Data;
using System.Windows.Input;
using FatStacks.Core.Connections;
using FatStacks.Core.Calendar;
using FatStacks.Core.Register;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using FatStacks.Desktop.ViewModels;
using FatStacks.Desktop.Views;
namespace FatStacks.Desktop;

public partial class MainWindow : Window
{
    public required ConnectionViewModel Connections
    {
        private get; init;
    }
    public required StartupViewModel Startup
    {
        private get; init;
    }
    public required BookSessionCoordinator Sessions
    {
        private get; init;
    }
    private MainWindowViewModel? register;
    private CancellationTokenSource? startup;
    private bool closingRequested;
    private bool shuttingDown;
    private bool journalActionBusy;
    public MainWindow()
    {
        InitializeComponent();
        Loaded += LoadedAsync;
        Closed += (_, _) => { if (Sessions is not null) Sessions.SessionChanged -= SessionChanged; };
        CommandBindings.Add(new(ApplicationCommands.Open, (_, _) => ShowConnections()));
        PreviewKeyDown += MainWindowPreviewKeyDown;
        PreviewMouseDown += (_, _) =>
        {
            if (BookInfoPopup.IsOpen && !InfoTrigger.IsMouseOver && !BookInfoCard.IsMouseOver)
                CloseBookInfo();
        };
        Deactivated += (_, _) => CloseBookInfo();
        BookInfoPopup.CustomPopupPlacementCallback = (popup, target, _) =>
            [new(new Point(target.Width - popup.Width + BookInfoCard.Margin.Right, -popup.Height), PopupPrimaryAxis.Horizontal)];
        InputBindings.Add(new KeyBinding(ApplicationCommands.Open, new KeyGesture(Key.O, ModifierKeys.Control)));
    }
    private async void MainWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && BookInfoPopup.IsOpen)
        {
            e.Handled = true;
            CloseBookInfo(restoreFocus: true);
            return;
        }
        if (Keyboard.Modifiers == ModifierKeys.None && PostingRegister.IsKeyboardFocusWithin && !IsTyping())
        {
            if (e.Key is Key.Up or Key.Down && PostingRegister.Items.Count > 0)
            {
                e.Handled = true;
                var next = Math.Clamp(PostingRegister.SelectedIndex + (e.Key == Key.Up ? -1 : 1), 0, PostingRegister.Items.Count - 1);
                var nextRow = (RegisterRow)PostingRegister.Items[next];
                PostingRegister.SetCurrentValue(Selector.SelectedItemProperty, nextRow);
                FocusPosting(nextRow);
                return;
            }
            if (e.Key is Key.R or Key.C or Key.U && PostingRegister.SelectedItem is RegisterRow row && register is { } model)
            {
                e.Handled = true;
                if (model.IsReconciling)
                    return;
                byte target = e.Key switch
                {
                    Key.R when row.Status != "Reconciling" => 1,
                    Key.C when row.Status != "Cleared" => 2,
                    _ => 0
                };
                await ChangeStatusAsync(model, row, target);
                return;
            }
        }
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            FocusRegisterSearch();
        }
        else if (Keyboard.Modifiers == ModifierKeys.None && e.Key is Key.N or Key.E or Key.Delete && !IsTyping())
        {
            e.Handled = true;
            if (e.Key == Key.Delete)
                await DeleteJournalAsync();
            else
                await ShowJournalAsync(e.Key == Key.E);
        }
        else if (e.Key == Key.F5)
        {
            e.Handled = true;
            if (register is { } model)
                await model.RefreshAsync();
        }
    }
    private static bool IsTyping() => Keyboard.FocusedElement is TextBoxBase or PasswordBox or ComboBox;
    private void SearchClicked(object sender, RoutedEventArgs e) => Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(FocusRegisterSearch));
    private void FocusRegisterSearch() => RegisterSearch.Focus();
    private async Task ShowJournalAsync(bool edit)
    {
        if (journalActionBusy || register is not { IsCurrent: true } current || Application.Current is not App app)
            return;
        journalActionBusy = true;
        try
        {
            var entry = edit ? await current.LoadSelectedEntryAsync() : null;
            if (edit && entry is null || !current.IsCurrent)
                return;
            if (entry is { EntryKind: 1 or 2 })
            {
                await ShowHoldingsAsync(entry);
                return;
            }
            if (app.ResolveBook<JournalEditorViewModel>() is not { } editor)
                return;
            editor.Initialize(entry, current.AccountRecords, current.Currency, new BookCalendar(Sessions.Active!.Book.TimeZoneId).Today, current.AccountId);
            new JournalEditorWindow(editor, Sessions.Active!.Book.Name) { Owner = this }.ShowDialog();
            if (editor.LastSaved is { } saved)
                await current.JournalSavedAsync(saved);
        }
        finally { journalActionBusy = false; }
    }
    private async Task DeleteJournalAsync()
    {
        if (journalActionBusy || register is not { IsCurrent: true } current)
            return;
        journalActionBusy = true;
        try
        {
            var entry = await current.LoadSelectedEntryAsync();
            if (entry is null || !current.IsCurrent)
                return;
            new DeleteEntryWindow(entry, current.AccountRecords, current.DeleteEntryAsync) { Owner = this }.ShowDialog();
        }
        finally { journalActionBusy = false; }
    }
    private async void NewJournalClicked(object sender, RoutedEventArgs e) => await ShowJournalAsync(false);
    private async void EditJournalClicked(object sender, RoutedEventArgs e) => await ShowJournalAsync(true);
    private async void DeleteJournalClicked(object sender, RoutedEventArgs e) => await DeleteJournalAsync();
    private void StatusFocused(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is Button { DataContext: RegisterRow row })
            PostingRegister.SetCurrentValue(Selector.SelectedItemProperty, row);
    }

    private async void RegisterStatusClicked(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: RegisterRow row } && register is { IsReconciling: false } model)
        {
            PostingRegister.SetCurrentValue(Selector.SelectedItemProperty, row);
            byte target = row.Status switch
            {
                "Uncleared" => 1,
                "Reconciling" => 2,
                _ => 0
            };
            await ChangeStatusAsync(model, row, target);
        }
    }

    private async Task ChangeStatusAsync(MainWindowViewModel model, RegisterRow row, byte target)
    {
        if (Keyboard.FocusedElement is Button { Name: "LineStatusButton" } && PostingRegister.IsKeyboardFocusWithin)
            FocusPosting(row, focusStatusButton: false);

        await model.ReconcileAsync(row, target);
        if (!IsActive || !ReferenceEquals(register, model) || model.Selected?.LineId != row.LineId ||
            Keyboard.FocusedElement is not null && !PostingRegister.IsKeyboardFocusWithin)
            return;
        FocusPosting(model.Selected);
    }

    private void FocusPosting(RegisterRow row, bool focusStatusButton = true)
    {
        PostingRegister.ScrollIntoView(row);
        PostingRegister.UpdateLayout();
        if (PostingRegister.ItemContainerGenerator.ContainerFromItem(row) is DataGridRow container)
        {
            if (focusStatusButton && RegisterStatusColumn.GetCellContent(container) is ContentPresenter presenter)
            {
                presenter.ApplyTemplate();
                if (presenter.ContentTemplate?.FindName("LineStatusButton", presenter) is Button button && button.Focus())
                    return;
            }
            if (!container.Focus())
                PostingRegister.Focus();
        }
    }

    private async void RegisterDoubleClicked(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement((ItemsControl)sender, source) is DataGridRow row &&
            RegisterStatusColumn.GetCellContent(row)?.IsMouseOver != true)
            await ShowJournalAsync(true);
    }
    private async void LoadedAsync(object sender, RoutedEventArgs e)
    {
        Sessions.SessionChanged += SessionChanged;
        using var cancellation = new CancellationTokenSource();
        startup = cancellation;
        try
        {
            await Connections.LoadAsync();
            if (closingRequested)
                return;
            SetConnectionStatus("Opening the last successful profile… Use Connections to cancel.");
            var result = await Startup.OpenLastAsync(cancellation.Token);
            if (closingRequested)
                return;
            await Connections.LoadAsync();
            if (closingRequested)
                return;
            Render();
            var startupError = Sessions.Active is null && result is { IsSuccess: false } ? result.Message : "";
            SetConnectionStatus(startupError, isError: startupError.Length > 0);
            if (Sessions.Active is null)
                ShowConnections();
        }
        finally { startup = null; }
    }
    private void ShowConnections()
    {
        if (closingRequested)
            return;
        startup?.Cancel();
        foreach (Window window in OwnedWindows)
            if (window is ConnectionWindow)
            {
                window.Activate();
                return;
            }
        var dialog = new ConnectionWindow(Connections) { Owner = this };
        dialog.ShowDialog();
        Render();
    }
    internal async Task ChangeBookFromEditorAsync(Window editor, bool disconnect, bool hasDraft, Func<Task<bool>> save)
    {
        var original = Sessions.Active;
        var dialog = disconnect ? null : new ConnectionWindow(Connections) { Owner = editor };
        Task<UnsavedDecision> Decide()
        {
            if (!hasDraft || !ReferenceEquals(Sessions.Active, original))
                return Task.FromResult(UnsavedDecision.Discard);
            var choice = MessageBox.Show(dialog?.IsVisible == true ? dialog : editor,
                "Save this entry before leaving the book? Choose No to discard it.",
                "Unsaved entry", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
            return Task.FromResult(choice switch
            {
                MessageBoxResult.Yes => UnsavedDecision.Save,
                MessageBoxResult.No => UnsavedDecision.Discard,
                _ => UnsavedDecision.Cancel
            });
        }
        var previousDecision = Connections.ResolveDraft;
        var previousSave = Connections.SaveDraft;
        void ReturnToEditor(object? sender, EventArgs args) => Dispatcher.BeginInvoke(new Action(dialog!.Close));
        try
        {
            if (disconnect)
                await Sessions.DisconnectAsync(Decide, save);
            else
            {
                Connections.ResolveDraft = Decide;
                Connections.SaveDraft = save;
                Connections.ReturnToDraft += ReturnToEditor;
                dialog!.ShowDialog();
            }
        }
        finally
        {
            Connections.ReturnToDraft -= ReturnToEditor;
            Connections.ResolveDraft = previousDecision;
            Connections.SaveDraft = previousSave;
        }
        if (!ReferenceEquals(Sessions.Active, original))
            editor.Close();
        Render();
    }
    private void ExitClicked(object sender, RoutedEventArgs e) => Close();
    private async void DisconnectClicked(object sender, RoutedEventArgs e)
    {
        await Sessions.DisconnectAsync(() => Task.FromResult(UnsavedDecision.Discard), () => Task.FromResult(true));
        Render();
    }
    private async void SessionChanged(object? sender, EventArgs e)
    {
        CloseBookInfo();
        SetConnectionStatus("");
        register?.Dispose();
        register = null;
        Workspace.DataContext = null;
        Render();
        if (Application.Current is App app && Sessions.Active is not null)
        {
            register = app.ResolveBook<MainWindowViewModel>();
            Workspace.DataContext = register;
            if (register is not null)
                await register.RefreshAsync();
        }
    }
    private async void RefreshClicked(object sender, RoutedEventArgs e)
    {
        if (register is { } model)
            await model.RefreshAsync();
    }
    private async void AccountChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (register is { } model)
            await model.SelectTreeItemAsync(e.NewValue);
    }
    private void RegisterSizeChanged(object sender, SizeChangedEventArgs e)
    {
        // Opening details or selecting a larger split can shorten the rows viewport.
        if (e.NewSize.Height >= e.PreviousSize.Height || PostingRegister.SelectedItem is not RegisterRow selected)
            return;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (ReferenceEquals(PostingRegister.SelectedItem, selected))
                PostingRegister.ScrollIntoView(selected);
        }));
    }

    private void RegisterSelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, sender) && sender is System.Windows.Controls.DataGrid grid)
            register?.SelectRegisterRow(grid.SelectedItem as FatStacks.Core.Register.RegisterRow);
    }
    private async void DetailAccountClicked(object sender, RoutedEventArgs e)
    {
        if (register is { } model && sender is Button { DataContext: EntryLine line })
            await model.SelectAccountAsync(line.AccountId, model.Selected?.EntryId);
    }
    private async void AccountsClicked(object sender, RoutedEventArgs e)
    {
        if (Application.Current is App app && app.ResolveBook<AccountSetupViewModel>() is { } model)
        {
            new AccountSetupWindow(model) { Owner = this }.ShowDialog();
            if (register is { } current)
                await current.RefreshAsync();
        }
    }
    private async void BookSettingsClicked(object sender, RoutedEventArgs e)
    {
        if (Application.Current is App app && app.ResolveBook<BookSettingsViewModel>() is { } model &&
            new BookSettingsWindow(model) { Owner = this }.ShowDialog() == true)
        {
            Render();
            if (register is { } current)
                await current.RefreshAsync();
        }
    }
    private void SecuritiesClicked(object sender, RoutedEventArgs e)
    {
        if (Application.Current is App app && app.ResolveBook<SecuritySetupViewModel>() is { } model)
            new SecuritySetupWindow(model) { Owner = this }.ShowDialog();
    }
    private async void HoldingsClicked(object sender, RoutedEventArgs e) => await ShowHoldingsAsync(null);
    private async Task ShowHoldingsAsync(FatStacks.Core.Journal.JournalRequest? entry)
    {
        if (Application.Current is App app && app.ResolveBook<HoldingEntryViewModel>() is { } model && register is { } current)
        {
            new HoldingEntryWindow(model, entry) { Owner = this }.ShowDialog();
            if (model.Saved is { } saved)
                await current.JournalSavedAsync(saved);
        }
    }
    private void Render()
    {
        var current = Sessions.Active;
        BookTitle.Text = current?.Book.Name ?? "Connect to your book";
        ProfileName.Text = Connections.ActiveProfileFriendlyName ?? "";
        ProfilePill.Visibility = current is null ? Visibility.Collapsed : Visibility.Visible;
        BookIdentity.Text = current?.Book.StableIdentifier.ToString("D") ?? "";
        BookCurrencyAndZone.Text = current is null ? "" : $"{current.Book.CurrencyCode} · {current.Book.TimeZoneId}";
        Warning.Text = string.Join(Environment.NewLine + Environment.NewLine, current?.Warnings ?? []);
        ConnectionWarning.Visibility = Warning.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        InfoTrigger.IsEnabled = current is not null;
        Title = current is null ? "Fat Stacks.NET" : $"{current.Book.Name} — Fat Stacks.NET";
        NewJournalButton.IsEnabled = current is not null;
        BookMenu.IsEnabled = current is not null;
        ReloadButton.IsEnabled = current is not null;
        RegisterSearch.IsEnabled = current is not null;
        DisconnectButton.IsEnabled = current is not null;
    }

    private void SetConnectionStatus(string message, bool isError = false)
    {
        Status.Tag = isError;
        Status.Text = message;
        AnnounceStatus(Status);
    }

    private void StatusUpdated(object sender, DataTransferEventArgs e) => AnnounceStatus((TextBlock)sender);

    private static void AnnounceStatus(TextBlock status)
    {
        if (status.IsVisible && status.Text.Length > 0 && AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged))
            UIElementAutomationPeer.CreatePeerForElement(status)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    private void BookInfoOpened(object? sender, EventArgs e)
    {
        CopyBookIdButton.Content = "Copy";
        AutomationProperties.SetName(CopyBookIdButton, "Copy Book ID");
        CloseBookInfoButton.Focus();
    }

    private void BookInfoPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
            return;
        e.Handled = true;
        CloseBookInfo(restoreFocus: true);
    }

    private void CloseBookInfoClicked(object sender, RoutedEventArgs e) => CloseBookInfo(restoreFocus: true);

    private void CloseBookInfo(bool restoreFocus = false)
    {
        if (!BookInfoPopup.IsOpen)
            return;
        BookInfoPopup.SetCurrentValue(Popup.IsOpenProperty, false);
        if (restoreFocus)
            InfoTrigger.Focus();
    }

    private void CopyBookIdClicked(object sender, RoutedEventArgs e)
    {
        if (BookIdentity.Text.Length == 0)
            return;
        try
        {
            Clipboard.SetText(BookIdentity.Text);
            CopyBookIdButton.Content = "Copied";
            AutomationProperties.SetName(CopyBookIdButton, "Book ID copied");
        }
        catch (ExternalException)
        {
            CopyBookIdButton.Content = "Retry";
            AutomationProperties.SetName(CopyBookIdButton, "Clipboard unavailable. Retry copying the Book ID.");
        }
    }
    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (shuttingDown || e.Cancel)
            return;
        e.Cancel = true;
        if (closingRequested)
            return;
        closingRequested = true;
        startup?.Cancel();
        // WPF must finish this Closing event before Close can be called again.
        Dispatcher.BeginInvoke(new Action(CloseAfterDisconnect));
    }
    private async void CloseAfterDisconnect()
    {
        var result = await Sessions.DisconnectAsync(() => Task.FromResult(UnsavedDecision.Discard), () => Task.FromResult(true));
        if (!result.IsSuccess)
        {
            closingRequested = false;
            SetConnectionStatus(result.Message, isError: true);
            return;
        }
        shuttingDown = true;
        Close();
    }
}
