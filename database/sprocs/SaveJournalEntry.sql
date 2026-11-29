CREATE OR ALTER PROCEDURE dbo.SaveJournalEntry
@BookId BIGINT, @JournalEntryId BIGINT=NULL, @ExpectedVersion BINARY (8)=NULL, @AccountingDate DATE, @BankPostingDate DATE=NULL, @Payee NVARCHAR (200)=NULL, @Description NVARCHAR (1000), @EntryKind TINYINT, @Lines dbo.JournalEntryLines READONLY, @OriginalLines dbo.JournalEntryLineVersions READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @Currency AS NVARCHAR (3), @Digits AS TINYINT;
        SELECT @Currency = c.Code,
               @Digits = c.FractionalDigits
        FROM   dbo.Book AS b WITH (UPDLOCK, HOLDLOCK)
               INNER JOIN
               dbo.Currency AS c
               ON c.CurrencyId = b.CurrencyId
        WHERE  b.BookId = @BookId;
        IF @Currency IS NULL
           OR @EntryKind IS NULL
           OR @EntryKind NOT IN (0,1,2)
           OR @AccountingDate IS NULL
           OR @Description IS NULL
            THROW 51001, 'Invalid journal header.', 1;
        IF @JournalEntryId IS NOT NULL
            BEGIN
                IF NOT EXISTS (SELECT 1
                               FROM   dbo.JournalEntry WITH (UPDLOCK, HOLDLOCK)
                               WHERE  JournalEntryId = @JournalEntryId
                                      AND BookId = @BookId
                                      AND Version = @ExpectedVersion
                                      AND EntryKind = @EntryKind)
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
            END
        ELSE
            IF @ExpectedVersion IS NOT NULL
               OR EXISTS (SELECT 1
                          FROM   @OriginalLines)
                THROW 51001, 'Invalid original versions.', 1;
        IF (SELECT COUNT(*)
            FROM   @Lines) < 2
           OR EXISTS (SELECT   LineOrder
                      FROM     @Lines
                      GROUP BY LineOrder
                      HAVING   COUNT(*) > 1)
           OR EXISTS (SELECT   LineId
                      FROM     @Lines
                      WHERE    LineId IS NOT NULL
                      GROUP BY LineId
                      HAVING   COUNT(*) > 1)
           OR EXISTS (SELECT 1
                      FROM   @Lines
                      WHERE  LineOrder <= 0
                             OR Debit < 0
                             OR Credit < 0
                             OR NOT ((Debit > 0
                                      AND Credit = 0)
                                     OR (Credit > 0
                                         AND Debit = 0))
                             OR Debit > 99999999.99
                             OR Credit > 99999999.99
                             OR Debit <> ROUND(Debit, @Digits)
                             OR Credit <> ROUND(Credit, @Digits)
                             OR CurrencyCode <> @Currency
                             OR (@EntryKind = 0 AND (SecurityId IS NOT NULL OR Quantity IS NOT NULL))
                             OR ReconciliationStatus > 2
                             OR (LineId IS NULL
                                 AND Version IS NOT NULL))
           OR (SELECT SUM(CAST (Debit AS DECIMAL (28, 2)))
               FROM   @Lines) <> (SELECT SUM(CAST (Credit AS DECIMAL (28, 2)))
                                  FROM   @Lines)
            THROW 51001, 'Invalid amounts, currency, or line shape.', 1;
        IF EXISTS (SELECT 1
                   FROM   @Lines AS l
                          LEFT OUTER JOIN
                          @OriginalLines AS o
                          ON o.LineId = l.LineId
                             AND o.Version = l.Version
                   WHERE  l.LineId IS NOT NULL
                          AND o.LineId IS NULL)
            THROW 51002, 'Reload original line versions.', 1;
        IF EXISTS (SELECT 1
                   FROM   @Lines AS l
                          LEFT OUTER JOIN
                          dbo.Account AS a WITH (UPDLOCK, HOLDLOCK)
                          ON a.AccountId = l.AccountId
                             AND a.BookId = @BookId
                          LEFT OUTER JOIN
                          dbo.JournalEntryLine AS old
                          ON old.JournalEntryLineId = l.LineId
                             AND old.JournalEntryId = @JournalEntryId
                   WHERE  a.AccountId IS NULL
                          OR @AccountingDate < a.OpenDate
                          OR (a.CloseDate IS NOT NULL
                              AND (old.AccountId IS NULL
                                   OR old.AccountId <> a.AccountId
                                   OR @AccountingDate >= a.CloseDate)))
            THROW 51001, 'Choose eligible accounts and dates.', 1;
        IF @EntryKind IN (1,2) AND (
            (SELECT COUNT(*) FROM @Lines) <> 2
            OR (SELECT COUNT(DISTINCT AccountId) FROM @Lines) <> 2
            OR (SELECT COUNT(SecurityId) FROM @Lines) <> @EntryKind
            OR (SELECT COUNT(DISTINCT SecurityId) FROM @Lines) <> 1
            OR EXISTS (SELECT 1 FROM @Lines l JOIN dbo.Account a ON a.AccountId = l.AccountId
                       LEFT JOIN dbo.Security s ON s.SecurityId = l.SecurityId AND s.BookId = @BookId
                       WHERE (l.SecurityId IS NULL AND (l.Quantity IS NOT NULL OR a.AccountTypeId <> 9 OR l.Credit = 0))
                          OR (l.SecurityId IS NOT NULL AND (s.SecurityId IS NULL OR a.AccountTypeId <> 6 OR l.Quantity IS NULL
                              OR SIGN(l.Quantity) <> SIGN(l.Debit - l.Credit) OR ROUND(l.Quantity,s.QuantityPrecision) <> l.Quantity)))
            OR (@EntryKind = 2 AND (SELECT SUM(Quantity) FROM @Lines) <> 0))
            THROW 51001, 'Invalid security entry shape, quantity, or accounts.', 1;
        DECLARE @Affected TABLE (AccountId bigint, SecurityId bigint, PRIMARY KEY(AccountId, SecurityId));
        INSERT @Affected
        SELECT AccountId, SecurityId FROM dbo.JournalEntryLine
        WHERE JournalEntryId = @JournalEntryId AND SecurityId IS NOT NULL
        UNION SELECT AccountId, SecurityId FROM @Lines WHERE SecurityId IS NOT NULL;
        DECLARE @Reset TABLE (
            LineId BIGINT PRIMARY KEY);
        DECLARE @Now AS DATETIME2 (7) = SYSUTCDATETIME();
        IF @JournalEntryId IS NULL
            BEGIN
                INSERT  dbo.JournalEntry (
                    BookId,
                    AccountingDate,
                    BankPostingDate,
                    Payee,
                    Description,
                    EntryKind
                )
                VALUES                   (@BookId, @AccountingDate, @BankPostingDate, @Payee, @Description, @EntryKind);
                SET @JournalEntryId = SCOPE_IDENTITY();
            END
        ELSE
            BEGIN
                INSERT @Reset
                SELECT old.JournalEntryLineId
                FROM   dbo.JournalEntryLine AS old
                       INNER JOIN
                       @Lines AS l
                       ON old.JournalEntryLineId = l.LineId
                WHERE  old.ReconciliationStatus <> 0
                       AND (old.AccountId <> l.AccountId
                            OR old.Debit <> l.Debit
                            OR old.Credit <> l.Credit
                            OR ISNULL(old.Quantity,0) <> ISNULL(l.Quantity,0)
                            OR ISNULL(old.SecurityId,0) <> ISNULL(l.SecurityId,0));
                UPDATE dbo.JournalEntry
                SET    AccountingDate  = @AccountingDate,
                       BankPostingDate = @BankPostingDate,
                       Payee           = @Payee,
                       Description     = @Description,
                       UpdateDate      = @Now
                WHERE  JournalEntryId = @JournalEntryId;
                DELETE old
                FROM   dbo.JournalEntryLine AS old
                WHERE  old.JournalEntryId = @JournalEntryId
                       AND NOT EXISTS (SELECT 1
                                       FROM   @Lines AS l
                                       WHERE  l.LineId = old.JournalEntryLineId);
                -- Move retained orders above both sets before reordering; keep keys and row identities.
                DECLARE @Offset AS BIGINT = (SELECT COALESCE (MAX(LineOrder), 0)
                                             FROM   dbo.JournalEntryLine
                                             WHERE  JournalEntryId = @JournalEntryId);
                SET @Offset = @Offset + (SELECT COALESCE (MAX(LineOrder), 0)
                                         FROM   @Lines) + 1;
                IF @Offset * 2 > 2147483647
                    THROW 51001, 'Line order is too large.', 1;
                UPDATE dbo.JournalEntryLine
                SET    LineOrder = LineOrder + CAST (@Offset AS INT)
                WHERE  JournalEntryId = @JournalEntryId;
                UPDATE old
                SET    AccountId            = l.AccountId,
                       LineOrder            = l.LineOrder,
                       Debit                = l.Debit,
                       Credit               = l.Credit,
                       SecurityId           = l.SecurityId,
                       Quantity             = l.Quantity,
                       ReconciliationStatus = CASE WHEN EXISTS (SELECT 1 FROM @Reset AS r WHERE r.LineId = old.JournalEntryLineId)
                                                       THEN 0 ELSE l.ReconciliationStatus END,
                       UpdateDate           = @Now
                FROM   dbo.JournalEntryLine AS old
                       INNER JOIN
                       @Lines AS l
                       ON l.LineId = old.JournalEntryLineId
                WHERE  old.JournalEntryId = @JournalEntryId;
            END
        INSERT dbo.JournalEntryLine (
            JournalEntryId,
            AccountId,
            LineOrder,
            Debit,
            Credit, SecurityId, Quantity,
            ReconciliationStatus
        )
        SELECT @JournalEntryId,
               AccountId,
               LineOrder,
               CAST (Debit AS DECIMAL (10, 2)),
               CAST (Credit AS DECIMAL (10, 2)), SecurityId, Quantity,
               ReconciliationStatus
        FROM   @Lines
        WHERE  LineId IS NULL;
        IF EXISTS (SELECT 1 FROM @Affected a
                   CROSS APPLY dbo.HoldingHistory(a.AccountId, a.SecurityId) h
                   WHERE h.Units < 0 OR h.CarryingAmount < 0
                      OR (h.Units = 0 AND h.CarryingAmount <> 0)
                      OR (h.Units <> 0 AND h.CarryingAmount = 0))
            THROW 51003, 'This change would overdraw a holding or strand units or carrying value.', 1;
        UPDATE dbo.Security SET PrecisionLocked = 1
        WHERE PrecisionLocked = 0 AND SecurityId IN (SELECT SecurityId FROM @Lines);
        UPDATE dbo.Book
        SET    CurrencyLocked = 1,
               UpdateDate     = @Now
        WHERE  BookId = @BookId
               AND CurrencyLocked = 0;
        -- Capture committed values while holding the locks; return only after confirmed commit.
        SELECT JournalEntryId,
               Version
        INTO   #SavedHeader
        FROM   dbo.JournalEntry
        WHERE  JournalEntryId = @JournalEntryId;
        SELECT l.JournalEntryLineId,
               l.Version,
               l.AccountId,
               l.LineOrder,
               l.Debit,
               l.Credit,
               l.ReconciliationStatus,
               CAST (CASE WHEN r.LineId IS NULL THEN 0 ELSE 1 END AS BIT) AS WasReset, l.SecurityId, l.Quantity
        INTO   #SavedLines
        FROM   dbo.JournalEntryLine AS l
               LEFT OUTER JOIN
               @Reset AS r
               ON r.LineId = l.JournalEntryLineId
        WHERE  l.JournalEntryId = @JournalEntryId;
        COMMIT TRANSACTION;
        SELECT *
        FROM   #SavedHeader;
        SELECT   *
        FROM     #SavedLines
        ORDER BY LineOrder;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK;
        THROW;
    END CATCH
END