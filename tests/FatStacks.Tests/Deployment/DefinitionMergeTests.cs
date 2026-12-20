using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FatStacks.Tests.Deployment;

[TestClass]
public sealed class DefinitionMergeTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "FatStacks.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root missing.");
    }

    [TestMethod]
    [DataRow("sprocs", "PROCEDURE")]
    [DataRow("views", "VIEW")]
    public void SeparateEditsRequireExplicitResolution(string folder, string kind)
    {
        var repo = Directory.CreateTempSubdirectory();
        string Git(string args, int expected = 0)
        {
            var start = new ProcessStartInfo("git", args)
            {
                WorkingDirectory = repo.FullName,
                RedirectStandardOutput = true,
                UseShellExecute = false
            };
            foreach (var key in start.Environment.Keys.Where(k => k.StartsWith("GIT_", StringComparison.Ordinal)).ToArray())
                start.Environment.Remove(key);
            start.Environment["GIT_CONFIG_GLOBAL"] = Path.Combine(repo.FullName, "unused.config");
            start.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            Assert.AreEqual(expected, process.ExitCode, args + output);
            return output;
        }

        try
        {
            Git("init -b main");
            Git("config user.name Fixture");
            Git("config user.email fixture@example.invalid");
            Git("config commit.gpgsign false");
            File.Copy(Path.Combine(Root(), ".gitattributes"), Path.Combine(repo.FullName, ".gitattributes"));
            var path = $"database/{folder}/Example.sql";
            var file = Path.Combine(repo.FullName, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            var sql = $"CREATE {kind} dbo.Example AS\nSELECT 1 AS A,\n2 AS B,\n3 AS C,\n4 AS D,\n5 AS E;\n";
            File.WriteAllText(file, sql);
            Git("add .");
            Git("commit -m initial");
            Git("switch -qc other");
            File.WriteAllText(file, sql.Replace("1 AS", "11 AS"));
            StringAssert.Contains(Git("diff"), "+SELECT 11 AS A");
            Git("commit -am first");
            Git("switch -q main");
            File.WriteAllText(file, sql.Replace("5 AS", "55 AS"));
            Git("commit -am last");
            Git("merge other --no-edit", 1);
            Assert.AreEqual(path, Git("diff --name-only --diff-filter=U").Trim());
        }
        finally
        {
            // Git marks loose objects read-only on Windows.
            if (OperatingSystem.IsWindows())
                foreach (var file in repo.EnumerateFiles("*", SearchOption.AllDirectories))
                    file.IsReadOnly = false;
            repo.Delete(true);
        }
    }

    [TestMethod]
    public void PublishedMigrationsRemainUnchanged()
    {
        var folder = Path.Combine(Root(), "database", "up");
        var published = new Dictionary<string, string>
        {
            ["001_CreateBookAndCatalogs.sql"] = "A02B08F323D5BCCFECB4F7AAE1F6EE58A0D10E4844ECD6D48383E2658446E555",
            ["002_CreateAccounts.sql"] = "F3EF61225191451DABAE2C7BC654E26AA039492B95C109AE71CB391134FE3EA5",
            ["003_CreateJournal.sql"] = "35F24041BE44E31D4B9287FCB67A044E5E92F0E049E866DFF3FD95CECD72D3F3",
            ["004_CreateSecurities.sql"] = "C89763D99CC0098828DDEC635609BA980D1E95394E76F8DB12A767E50AB64156",
            ["005_SecurityPrecisionLock.sql"] = "7DAC76A7265DBC6591489D2465F0681F933632986F478C285458C81B6E2FDB47",
            ["006_HoldingHistory.sql"] = "DB3E4A10C7180D15A39B47B731BE2D70D0841616286167B43049353281A87895",
        };
        foreach (var (name, expected) in published)
        {
            var sql = File.ReadAllText(Path.Combine(folder, name)).ReplaceLineEndings("\n");
            Assert.AreEqual(expected, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sql))), name);
        }
    }
}
