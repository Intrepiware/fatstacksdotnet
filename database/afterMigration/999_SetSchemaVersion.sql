IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE SchemaVersionId = 1)
    INSERT dbo.SchemaVersion VALUES (1, 2);
ELSE IF EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE SchemaVersionId = 1 AND Version IN (1, 2))
    UPDATE dbo.SchemaVersion SET Version = 2 WHERE SchemaVersionId = 1;
ELSE
    THROW 51000, 'Schema version does not match this maintenance package.', 1;
