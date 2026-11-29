ALTER TABLE dbo.Security ADD PrecisionLocked bit NOT NULL CONSTRAINT DF_Security_PrecisionLocked DEFAULT 0;
GO
UPDATE dbo.Security SET PrecisionLocked = 1
WHERE EXISTS (SELECT 1 FROM dbo.JournalEntryLine l WHERE l.SecurityId = dbo.Security.SecurityId);
