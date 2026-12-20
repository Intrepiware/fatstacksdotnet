using System.Diagnostics;
using System.IO;
using System.Windows.Automation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace FatStacks.WindowsChecks.Fixtures;

public sealed class DesktopFixture : IDisposable
{
    private Process? process;
    public string ProfilePath { get; } = Path.Combine(Path.GetTempPath(), "FatStacks_UI_" + Guid.NewGuid().ToString("N"), "profiles.json");
    public async Task StartAsync()
    {
        if (!OperatingSystem.IsWindows() || !Environment.UserInteractive)
            Assert.Inconclusive("Interactive Windows desktop required.");
        var root = SqlTests.Fixtures.BookDatabaseFixture.RepositoryRoot();
        var dll = Environment.GetEnvironmentVariable("FATSTACKS_DESKTOP_DLL") ?? Path.Combine(root, "src", "FatStacks.Desktop", "bin", "Debug", "net10.0-windows", "FatStacks.Desktop.dll");
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false };
        start.ArgumentList.Add(dll);
        start.Environment["FATSTACKS_PROFILE_PATH"] = ProfilePath;
        process = Process.Start(start) ?? throw new InvalidOperationException("Desktop process did not start.");
        await WaitAsync("MainWindow");
    }
    public AutomationElement? Find(string id)
    {
        if (process is null || process.HasExited)
            return null;
        return AutomationElement.RootElement.FindFirst(TreeScope.Descendants, new AndCondition(
            new PropertyCondition(AutomationElement.ProcessIdProperty, process.Id), new PropertyCondition(AutomationElement.AutomationIdProperty, id)));
    }
    public async Task<AutomationElement> WaitAsync(string id)
    {
        for (var i = 0; i < 150; i++)
        {
            var result = Find(id);
            if (result is not null)
                return result;
            await Task.Delay(100);
        }
        Assert.Fail($"Desktop control {id} was not found before timeout.");
        return null!;
    }
    public static Condition DetailAccountButton
    {
        get;
    } = new AndCondition(
        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
        new PropertyCondition(AutomationElement.AutomationIdProperty, "EntryDetailAccount"));

    public async Task<AutomationElement> WaitForDetailAccountAsync(string name)
    {
        var match = new AndCondition(DetailAccountButton, new PropertyCondition(AutomationElement.NameProperty, name));
        int? rowCount = null;
        var observedNames = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < 150; i++)
        {
            try
            {
                if (Find("EntryDetails") is { } details)
                {
                    if (details.FindFirst(TreeScope.Descendants, match) is { } visibleButton)
                        return visibleButton;

                    if (details.TryGetCurrentPattern(GridPattern.Pattern, out var pattern))
                    {
                        var grid = (GridPattern)pattern;
                        var rows = grid.Current.RowCount;
                        rowCount = rows;
                        // WPF realizes and scrolls to the requested cell. Column zero contains the account buttons.
                        for (var row = 0; row < rows; row++)
                        {
                            var cell = grid.GetItem(row, 0);
                            if (cell is null)
                                break;
                            if (cell.FindFirst(TreeScope.Descendants, match) is { } realizedButton)
                                return realizedButton;
                            foreach (AutomationElement button in cell.FindAll(TreeScope.Descendants, DetailAccountButton))
                                observedNames.Add(button.Current.Name);
                        }
                    }
                }
            }
            catch (ElementNotAvailableException)
            {
                // Navigation and reload replace the detail items. Reacquire the grid on the next poll.
            }
            await Task.Delay(100);
        }

        var status = Find("RegisterStatus")?.Current.Name;
        var selection = Find("SelectedJournalEntry")?.Current.Name;
        throw new AssertFailedException(
            $"Detail account button '{name}' did not appear in EntryDetails. Register status: '{status}'. " +
            $"Selection: '{selection}'. Detail rows: {rowCount?.ToString() ?? "unavailable"}. " +
            $"Observed account buttons: [{string.Join(", ", observedNames)}].");
    }

    public async Task<AutomationElement> WaitForDescendantAsync(string parentId, Condition condition, string description = "The expected control")
    {
        for (var i = 0; i < 150; i++)
        {
            if (Find(parentId)?.FindFirst(TreeScope.Descendants, condition) is { } child)
                return child;
            await Task.Delay(100);
        }

        var status = Find("RegisterStatus")?.Current.Name;
        throw new AssertFailedException($"{description} did not appear in {parentId}. Register status: '{status}'.");
    }

    public async Task WaitTextAsync(string id, string expected)
    {
        string? actual = null;
        for (var i = 0; i < 150; i++)
        {
            actual = Find(id)?.Current.Name;
            if (actual?.Contains(expected, StringComparison.Ordinal) == true)
                return;
            await Task.Delay(100);
        }
        Assert.Fail($"Desktop control {id} expected '{expected}', last observed '{actual ?? "<not found>"}'.");
    }
    public async Task WaitValueAsync(string id, string expected)
    {
        for (var i = 0; i < 150; i++)
        {
            var control = Find(id);
            if (control is not null && ((ValuePattern)control.GetCurrentPattern(ValuePattern.Pattern)).Current.Value == expected)
                return;
            await Task.Delay(100);
        }
        Assert.Fail($"Desktop control {id} did not show the expected value.");
    }
    public async Task<AutomationElement> WaitEnabledAsync(string id)
    {
        for (var i = 0; i < 150; i++)
        {
            if (Find(id) is { } control && control.Current.IsEnabled)
                return control;
            await Task.Delay(100);
        }
        throw new AssertFailedException($"Control {id} did not become enabled before timeout.");
    }
    public async Task InvokeAsync(string id)
    {
        var control = await WaitEnabledAsync(id);
        ((InvokePattern)control.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
    }
    public async Task SelectProfileAsync(string name)
    {
        var list = await WaitAsync("Profiles");
        var nameCondition = new PropertyCondition(AutomationElement.NameProperty, name);
        var items = list.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem));
        foreach (AutomationElement item in items)
        {
            // DisplayMemberPath may put the friendly name on a Text child, not its selectable container.
            if (item.Current.Name != name && item.FindFirst(TreeScope.Descendants, nameCondition) is null)
                continue;
            Assert.IsTrue(item.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var pattern), "Saved profile item does not support selection.");
            ((SelectionItemPattern)pattern).Select();
            return;
        }
        Assert.Fail("Selectable saved profile not found.");
    }
    public async Task SetAsync(string id, string value) => ((ValuePattern)(await WaitAsync(id)).GetCurrentPattern(ValuePattern.Pattern)).SetValue(value);
    public void Stop()
    {
        if (process is not null)
        {
            if (!process.HasExited)
                process.Kill(true);
            process.WaitForExit();
            process.Dispose();
            process = null;
        }
    }
    public void Dispose()
    {
        Stop();
        var folder = Path.GetDirectoryName(ProfilePath)!;
        if (Directory.Exists(folder))
            Directory.Delete(folder, true);
    }
}
