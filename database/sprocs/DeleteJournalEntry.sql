CREATE OR ALTER PROCEDURE dbo.DeleteJournalEntry
@BookId BIGINT, @JournalEntryId BIGINT, @ExpectedVersion BINARY (8), @OriginalLines dbo.JournalEntryLineVersions READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF NOT EXISTS (SELECT 1
                       FROM   dbo.Book WITH (UPDLOCK, HOLDLOCK)
                       WHERE  BookId = @BookId)
            THROW 51001, 'Invalid book.', 1;
        IF NOT EXISTS (SELECT 1
                       FROM   dbo.JournalEntry WITH (UPDLOCK, HOLDLOCK)
                       WHERE  JournalEntryId = @JournalEntryId
                              AND BookId = @BookId
                              AND Version = @ExpectedVersion)
            THROW 51002, 'Reload the journal entry.', 1;
        IF EXISTS (SELECT JournalEntryLineId,
                          Version
                   FROM   dbo.JournalEntryLine WITH (UPDLOCK, HOLDLOCK)
                   WHERE  JournalEntryId = @JournalEntryId
                   EXCEPT
                   SELECT LineId,
                          Version
                   FROM   @OriginalLines)
           OR EXISTS (SELECT LineId,
                             Version
                      FROM   @OriginalLines
                      EXCEPT
                      SELECT JournalEntryLineId,
                             Version
                      FROM   dbo.JournalEntryLine
                      WHERE  JournalEntryId = @JournalEntryId)
            THROW 51002, 'Reload the complete journal entry.', 1;
        DECLARE @Affected TABLE (AccountId bigint, SecurityId bigint, PRIMARY KEY(AccountId, SecurityId));
        INSERT @Affected
        SELECT AccountId, SecurityId FROM dbo.JournalEntryLine
        WHERE JournalEntryId = @JournalEntryId AND SecurityId IS NOT NULL;
        DELETE dbo.JournalEntryLine
        WHERE  JournalEntryId = @JournalEntryId;
        DELETE dbo.JournalEntry
        WHERE  JournalEntryId = @JournalEntryId;
        IF EXISTS (SELECT 1 FROM @Affected a
                   CROSS APPLY dbo.HoldingHistory(a.AccountId, a.SecurityId) h
                   WHERE h.Units < 0 OR h.CarryingAmount < 0
                      OR (h.Units = 0 AND h.CarryingAmount <> 0)
                      OR (h.Units <> 0 AND h.CarryingAmount = 0))
            THROW 51003, 'This change would overdraw a holding or strand units or carrying value.', 1;
        COMMIT TRANSACTION;
        SELECT CAST (1 AS BIT) AS Deleted;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK;
        THROW;
    END CATCH
END