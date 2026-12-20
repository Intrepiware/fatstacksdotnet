using System.IO;
using FatStacks.Core.Connections;
using FatStacks.Core.Contracts;
using FatStacks.Infrastructure.Connections;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace FatStacks.SqlTests.Connections;

[TestClass]
public sealed class ConnectionTests
{
    private static ConnectionService Service() => new() { Transport = new() };
    [TestMethod]
    public async Task FailedDeploymentDoesNotPublishVersionOrLeaveApplicationTables()
    {
        await using var db = await Fixtures.BookDatabaseFixture.CreateAsync();
        var scripts = Path.Combine(Path.GetTempPath(), "FatStacks_Scripts_" + Guid.NewGuid().ToString("N"));
        var source = Path.Combine(Fixtures.BookDatabaseFixture.RepositoryRoot(), "database");
        try
        {
            foreach (var file in Directory.EnumerateFiles(source, "*.sql", SearchOption.AllDirectories))
            {
                var target = Path.Combine(scripts, Path.GetRelativePath(source, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target);
            }
            await File.WriteAllTextAsync(Path.Combine(scripts, "afterMigration", "998_Abort.sql"), "THROW 51002, 'Synthetic deployment failure', 1;");
            var setup = new DatabaseSetup { Transport = new(), Connections = Service(), ScriptDirectory = scripts };
            Assert.IsFalse((await setup.InitializeAsync(db.Settings, new("Test", "USD", "UTC"))).IsSuccess);
            await db.ExecuteAsync("IF OBJECT_ID('dbo.Book') IS NOT NULL OR OBJECT_ID('dbo.SchemaVersion') IS NOT NULL THROW 51003, 'Deployment did not roll back', 1;");
            Assert.IsFalse((await Service().TestAsync(db.Settings)).IsSuccess);
        }
        finally { if (Directory.Exists(scripts)) Directory.Delete(scripts, true); }
    }
    [TestMethod]
    public async Task EmptyDatabaseDoesNotOpenUntilExplicitSetupAndRepeatedSetupPreservesBook()
    {
        await using var db = await Fixtures.BookDatabaseFixture.CreateAsync();
        Assert.IsFalse((await Service().TestAsync(db.Settings)).IsSuccess);
        await db.InitializeAsync();
        var first = await Service().TestAsync(db.Settings);
        Assert.IsTrue(first.IsSuccess, first.Message);
        var repeated = await db.Setup().InitializeAsync(db.Settings, new("Different name", "EUR", "UTC"));
        Assert.IsTrue(repeated.IsSuccess, repeated.Message);
        Assert.AreEqual(first.Value!.StableIdentifier, repeated.Value!.StableIdentifier);
        Assert.AreEqual("USD", repeated.Value.CurrencyCode);
        Assert.AreEqual("Synthetic test book", repeated.Value.Name);
    }
    [TestMethod]
    public async Task DifferentBooksHaveDistinctIdentitiesAndMismatchIsRejected()
    {
        await using var a = await Fixtures.BookDatabaseFixture.CreateAsync();
        await a.InitializeAsync();
        await using var b = await Fixtures.BookDatabaseFixture.CreateAsync();
        await b.InitializeAsync("EUR");
        var first = (await Service().TestAsync(a.Settings)).Value!;
        var second = (await Service().TestAsync(b.Settings)).Value!;
        Assert.AreNotEqual(first.StableIdentifier, second.StableIdentifier);
        var profile = new ConnectionProfile(Guid.NewGuid(), "Test", b.Settings, first.StableIdentifier);
        Assert.AreEqual(Outcome.IdentityMismatch, (await Service().OpenAsync(profile)).Outcome);
        Assert.IsTrue((await Service().OpenAsync(profile with
        {
            ExpectedBookIdentifier = second.StableIdentifier
        })).IsSuccess);
    }
    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    public async Task MismatchedSchemaReportsRequiredVersionAndLeavesSessionDisconnected(int version)
    {
        await using var db = await Fixtures.BookDatabaseFixture.CreateAsync();
        await db.InitializeAsync();
        await db.ExecuteAsync($"UPDATE dbo.SchemaVersion SET Version={version}");
        var sessions = new BookSessionCoordinator { Connections = Service(), Profiles = new UnusedProfiles() };
        var result = await sessions.SwitchAsync(new(Guid.NewGuid(), "Synthetic", db.Settings),
            () => Task.FromResult(UnsavedDecision.Discard), () => Task.FromResult(true));
        Assert.IsFalse(result.IsSuccess);
        Assert.IsNull(sessions.Active);
        StringAssert.Contains(result.Message, $"requires schema version {SchemaCompatibility.ExpectedVersion}");
        StringAssert.Contains(result.Message, "explicit maintenance");
    }

    private sealed class UnusedProfiles : IProfileStore
    {
        public Task<OperationResult<ProfileConfiguration>> LoadAsync(CancellationToken cancellationToken = default) =>
            throw new AssertFailedException("A failed connection must not read startup preferences.");
        public Task<OperationResult<bool>> SaveAsync(ProfileConfiguration configuration, CancellationToken cancellationToken = default) =>
            throw new AssertFailedException("A failed connection must not change startup preferences.");
    }

    [TestMethod]
    [DataRow("DELETE dbo.SchemaVersion")]
    [DataRow("DROP TABLE dbo.SchemaVersion")]
    public async Task IncompatibleMissingOrUnreadableSchemaNeverOpens(string change)
    {
        await using var db = await Fixtures.BookDatabaseFixture.CreateAsync();
        await db.InitializeAsync();
        await db.ExecuteAsync(change);
        Assert.IsFalse((await Service().TestAsync(db.Settings)).IsSuccess);
    }
    [TestMethod]
    public async Task UnrelatedSchemaIsNotModified()
    {
        await using var db = await Fixtures.BookDatabaseFixture.CreateAsync();
        await db.ExecuteAsync("CREATE TABLE dbo.Unrelated(Id int NOT NULL)");
        var result = await db.Setup().InitializeAsync(db.Settings, new("Test", "USD", "UTC"));
        Assert.IsFalse(result.IsSuccess);
        await db.ExecuteAsync("IF OBJECT_ID('dbo.Book') IS NOT NULL THROW 51001,'Unexpected schema alteration',1;");
    }
    [TestMethod]
    public async Task SequenceOnlyDatabaseIsUnrelatedAndInitializationMakesNoChanges()
    {
        await using var db = await Fixtures.BookDatabaseFixture.CreateAsync();
        await db.ExecuteAsync("CREATE SEQUENCE dbo.UnrelatedSequence AS bigint START WITH 1 INCREMENT BY 1;");
        var result = await db.Setup().InitializeAsync(db.Settings, new("Test", "USD", "UTC"));
        Assert.IsFalse(result.IsSuccess, "A user-created sequence must prevent initialization of an unrelated database.");
        await db.ExecuteAsync("""
            IF OBJECT_ID(N'dbo.UnrelatedSequence', N'SO') IS NULL
                THROW 51004, 'The unrelated sequence was removed', 1;
            IF OBJECT_ID(N'dbo.Book', N'U') IS NOT NULL OR OBJECT_ID(N'dbo.SchemaVersion', N'U') IS NOT NULL
                THROW 51005, 'Initialization created application tables', 1;
            IF EXISTS (
                SELECT 1
                FROM sys.objects
                WHERE is_ms_shipped = 0
                  AND object_id <> OBJECT_ID(N'dbo.UnrelatedSequence', N'SO'))
                THROW 51006, 'Initialization created an unrelated or migration object', 1;
            """);
    }
    [TestMethod]
    [DataRow("CREATE SYNONYM dbo.UnrelatedSynonym FOR sys.objects", 1, 0)]
    [DataRow("CREATE TYPE dbo.UnrelatedType FROM int", 0, 1)]
    public async Task SynonymOrAliasTypePreventsInitialization(string createSql, int expectedObjects, int expectedTypes)
    {
        await using var db = await Fixtures.BookDatabaseFixture.CreateAsync();
        await db.ExecuteAsync(createSql);
        var result = await db.Setup().InitializeAsync(db.Settings, new("Test", "USD", "UTC"));
        Assert.IsFalse(result.IsSuccess);
        StringAssert.Contains(result.Message, "unrelated or incomplete schema");
        await db.ExecuteAsync($"""
            IF (SELECT COUNT(*) FROM sys.objects WHERE is_ms_shipped = 0) <> {expectedObjects}
                OR (SELECT COUNT(*) FROM sys.types WHERE is_user_defined = 1) <> {expectedTypes}
                THROW 51007, 'Initialization changed the database contents', 1;
            IF {expectedObjects} = 1 AND NOT EXISTS (
                SELECT 1 FROM sys.synonyms WHERE object_id = OBJECT_ID(N'dbo.UnrelatedSynonym')
                    AND base_object_name = N'[sys].[objects]')
                THROW 51008, 'The original synonym was changed', 1;
            IF {expectedTypes} = 1 AND NOT EXISTS (
                SELECT 1 FROM sys.types WHERE user_type_id = TYPE_ID(N'dbo.UnrelatedType')
                    AND system_type_id = TYPE_ID(N'int'))
                THROW 51009, 'The original alias type was changed', 1;
            """);
    }
    [TestMethod]
    [DataRow("CREATE SCHEMA Custom AUTHORIZATION dbo",
        "SELECT 1 FROM sys.schemas WHERE name = N'Custom' AND principal_id = USER_ID(N'dbo')")]
    [DataRow("CREATE TRIGGER ObserveCreate ON DATABASE FOR CREATE_TABLE AS RETURN",
        "SELECT 1 FROM sys.triggers WHERE name = N'ObserveCreate' AND parent_class = 0 AND is_disabled = 0")]
    public async Task SchemaOrDatabaseTriggerPreventsInitialization(string createSql, string originalObjectQuery)
    {
        await using var db = await Fixtures.BookDatabaseFixture.CreateAsync();
        await db.ExecuteAsync(createSql);
        var result = await db.Setup().InitializeAsync(db.Settings, new("Test", "USD", "UTC"));
        Assert.IsFalse(result.IsSuccess);
        StringAssert.Contains(result.Message, "unrelated or incomplete schema");
        await db.ExecuteAsync($"""
            IF NOT EXISTS ({originalObjectQuery})
                THROW 51010, 'Initialization changed the original schema or trigger', 1;
            IF EXISTS (SELECT 1 FROM sys.objects WHERE is_ms_shipped = 0)
                OR EXISTS (SELECT 1 FROM sys.types WHERE is_user_defined = 1)
                OR SCHEMA_ID(N'grate') IS NOT NULL
                THROW 51011, 'Initialization created application or migration objects', 1;
            """);
    }
    [TestMethod]
    public async Task CompatibleSchemaWithoutBookCanFinishSetup()
    {
        await using var db = await Fixtures.BookDatabaseFixture.CreateAsync();
        await db.InitializeAsync();
        await db.ExecuteAsync("DELETE dbo.Book");
        Assert.IsFalse((await Service().TestAsync(db.Settings)).IsSuccess);
        await db.InitializeAsync();
        Assert.IsTrue((await Service().TestAsync(db.Settings)).IsSuccess);
    }
}
