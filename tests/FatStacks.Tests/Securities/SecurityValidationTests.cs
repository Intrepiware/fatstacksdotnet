using FatStacks.Core.Securities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FatStacks.Tests.Securities;

[TestClass]
public class SecurityValidationTests
{
    [TestMethod]
    public void HoldingShortcutsUseDisplayedInputAndBookToday()
    {
        var today = new DateOnly(2024, 2, 28);
        bool Apply(char key, string text, out DateTime day) =>
            FatStacks.Desktop.ViewModels.JournalDateInput.TryShortcut(key, text, today, out day, out _);
        Assert.IsTrue(Apply('+', "", out var leap));
        Assert.AreEqual(new DateTime(2024, 2, 29), leap);
        Assert.IsTrue(Apply('-', leap.ToShortDateString(), out var previous));
        Assert.AreEqual(today.ToDateTime(TimeOnly.MinValue), previous);
        Assert.IsFalse(Apply('+', "invalid", out _));
        Assert.IsTrue(Apply('t', "invalid", out var corrected));
        Assert.AreEqual(previous, corrected);
        Assert.IsFalse(Apply('-', DateTime.MinValue.ToShortDateString(), out _));
        Assert.IsFalse(Apply('+', DateTime.MaxValue.ToShortDateString(), out _));
    }

    [TestMethod]
    public void HoldingWarningIdentifiesOnlyChangedReconciledPostingsAndClearsOnReversion()
    {
        var opening = new FatStacks.Core.Journal.JournalRequest(1, 1, new byte[8], new(2026, 11, 29), null,
            null, "", 1, [new(1, new byte[8], 10, 1, 100, 0, "USD", 2, 1, 3),
            new(2, new byte[8], 11, 2, 0, 100, "USD", 1)], []);
        string Warn(long debit, string amount) => FatStacks.Desktop.ViewModels.HoldingEntryViewModel.ResetWarning(opening, debit, 11, amount);
        Assert.AreEqual("Saving will reset posting 1 to Uncleared.", Warn(12, "100"));
        Assert.AreEqual("Saving will reset postings 1, 2 to Uncleared.", Warn(10, "101"));
        Assert.AreEqual("", Warn(10, "100"));
    }

    [TestMethod]
    public void QuantitiesUseDeclaredScaleAndStorageRange()
    {
        for (byte scale = 0; scale <= 8; scale++)
        {
            var unit = 1m;
            for (int i = 0; i < scale; i++)
                unit /= 10;
            Assert.IsTrue(SecurityValidation.ValidQuantity(unit, scale));
            Assert.IsFalse(SecurityValidation.ValidQuantity(unit / 10, scale));
        }
        Assert.IsTrue(SecurityValidation.ValidQuantity(9999999999.99999999m, 8));
        Assert.IsFalse(SecurityValidation.ValidQuantity(10000000000m, 8));
        Assert.IsFalse(SecurityValidation.ValidQuantity(0, 8));
        Assert.IsFalse(SecurityValidation.ValidQuantity(1, 9));
    }
}
