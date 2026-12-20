using System.Diagnostics;
using FatStacks.Infrastructure.Accounts;
using FatStacks.Infrastructure.Connections;
using FatStacks.SqlTests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FatStacks.SqlTests.Diagnostics;

[TestClass]
[DoNotParallelize]
public sealed class RedactionTests
{
    [TestMethod]
    public async Task SqlCommandAndConnectionErrorsExposeOnlySafeCategories()
    {
        const string financial = "PRIVATE_ACCOUNT_4321_TRANSACTION_TOKEN";
        const string secret = "PRIVATE_PASSWORD_VALUE";
        await using var fixture = await BookDatabaseFixture.CreateAsync();
        await fixture.InitializeAsync();
        await fixture.ExecuteAsync("CREATE TRIGGER dbo.TestAccountFailure ON dbo.Account AFTER INSERT AS THROW 51099, 'PRIVATE_ACCOUNT_4321_TRANSACTION_TOKEN', 1;");
        using var output = new StringWriter();
        using var listener = new TextWriterTraceListener(output);
        Trace.Listeners.Add(listener);
        try
        {
            var service = new AccountService { Database = new(fixture.Settings) };
            var write = await service.SaveAsync(new(null, null, financial, 1, 1, new(2000, 1, 1), null));
            var open = await new ConnectionService { Transport = new() }.TestAsync(new()
            {
                ConnectionString = $"Unknown{financial}=1;Password={secret}"
            });
            Assert.IsFalse(write.IsSuccess);
            Assert.IsFalse(open.IsSuccess);
            listener.Flush();
            var evidence = output.ToString() + write.Message + open.Message;
            StringAssert.Contains(evidence, "operation=AccountSave");
            StringAssert.Contains(evidence, "operation=BookConnection");
            foreach (var sensitive in new[] { financial, secret, fixture.Settings.ConnectionString })
                Assert.IsFalse(evidence.Contains(sensitive, StringComparison.Ordinal));
        }
        finally { Trace.Listeners.Remove(listener); }
    }
}
