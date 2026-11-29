using System.IO;
using System.Diagnostics;
using FatStacks.Infrastructure.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FatStacks.WindowsChecks;

[TestClass]
[DoNotParallelize]
public sealed class DiagnosticsTests
{
    [TestMethod]
    public void GlobalFailureReportOmitsExceptionAndInnerExceptionValues()
    {
        using var output = new StringWriter();
        using var listener = new TextWriterTraceListener(output);
        Trace.Listeners.Add(listener);
        try
        {
            var message = DatabaseErrors.ReportApplicationFailure(new Exception("PRIVATE_FINANCIAL_TEXT",
                new InvalidOperationException("Password=PRIVATE_SECRET;Token=PRIVATE_TOKEN")));
            listener.Flush();
            var report = output.ToString() + message;
            StringAssert.Contains(report, "operation=Application");
            Assert.IsFalse(report.Contains("PRIVATE_", StringComparison.Ordinal));
        }
        finally { Trace.Listeners.Remove(listener); }
    }
}
