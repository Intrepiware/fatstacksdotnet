using System.Text.RegularExpressions;
using FatStacks.SqlTests.Fixtures;
using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FatStacks.SqlTests.Deployment;

[TestClass]
public sealed class DefinitionTests
{
    // SQL Server stores CREATE OR ALTER as CREATE on a fresh database.
    private static string Normalize(string sql) => Regex.Replace(sql.ReplaceLineEndings().Trim(),
        @"^(CREATE(?: OR ALTER)?|ALTER)\s+(?=PROCEDURE |VIEW )", "CREATE ", RegexOptions.IgnoreCase);

    [TestMethod]
    public async Task DeployedDefinitionsMatchPackage()
    {
        await using var fixture = await BookDatabaseFixture.CreateAsync();
        await fixture.InitializeAsync();
        await using var connection = new SqlConnection(fixture.Settings.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT name, type, OBJECT_DEFINITION(object_id)
            FROM sys.objects
            WHERE schema_id = SCHEMA_ID('dbo') AND type IN ('P', 'V') AND is_ms_shipped = 0
            """;
        await using var reader = await command.ExecuteReaderAsync();
        var deployed = new Dictionary<string, string>();
        while (await reader.ReadAsync())
        {
            var folder = reader.GetString(1).Trim() == "P" ? "sprocs" : "views";
            deployed.Add(Path.Combine(folder, reader.GetString(0) + ".sql"), reader.GetString(2));
        }

        var root = Path.Combine(BookDatabaseFixture.RepositoryRoot(), "database");
        foreach (var folder in new[] { "sprocs", "views" })
        {
            var directory = Path.Combine(root, folder);
            if (!Directory.Exists(directory) && folder == "views")
                continue; // Git omits empty folders.
            foreach (var file in Directory.GetFiles(directory, "*.sql"))
            {
                Assert.IsTrue(deployed.Remove(Path.GetRelativePath(root, file), out var definition), file);
                Assert.AreEqual(Normalize(File.ReadAllText(file)), Normalize(definition), file);
            }
        }
        Assert.IsEmpty(deployed, "Found deployed objects without matching scripts.");
    }
}
