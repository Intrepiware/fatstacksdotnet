CREATE FUNCTION dbo.HoldingHistory(@AccountId bigint, @SecurityId bigint)
RETURNS TABLE AS RETURN
(
    SELECT SUM(SUM(l.Quantity)) OVER (ORDER BY e.AccountingDate, e.JournalEntryId ROWS UNBOUNDED PRECEDING) AS Units,
           SUM(SUM(l.Debit - l.Credit)) OVER (ORDER BY e.AccountingDate, e.JournalEntryId ROWS UNBOUNDED PRECEDING) AS CarryingAmount
    FROM dbo.JournalEntryLine l
    JOIN dbo.JournalEntry e ON e.JournalEntryId = l.JournalEntryId
    WHERE l.AccountId = @AccountId AND l.SecurityId = @SecurityId
    GROUP BY e.AccountingDate, e.JournalEntryId
);
