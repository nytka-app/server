using System.Diagnostics;

namespace Nytka.Server.Tests.Usage;

/// <summary>
/// <c>scripts/price-guard.py</c> is a copy of chargehand's (ADR 0110): the one price table is chargehand's, and no price of a model or an
/// engine lives in this repository. It runs against the tracked files of the repository, and fails on a pasted row.
/// </summary>
public class PriceGuardTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "scripts", "price-guard.py")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("scripts/price-guard.py not found above the test binaries.");
    }

    private static (int Exit, string Output) Run(string fileName, string workingDirectory, params string[] args)
    {
        var info = new ProcessStartInfo(fileName) { WorkingDirectory = workingDirectory, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in args)
        {
            info.ArgumentList.Add(arg);
        }

        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output);
    }

    [Fact]
    public void This_repository_holds_no_model_or_engine_price_table()
    {
        var root = Root();

        var (exit, output) = Run("python3", root, Path.Combine(root, "scripts", "price-guard.py"), root);

        Assert.True(exit == 0, output);
    }

    [Fact]
    public void A_pasted_row_of_prices_fails_it()
    {
        var directory = Directory.CreateTempSubdirectory("price-guard-");
        try
        {
            Directory.CreateDirectory(Path.Combine(directory.FullName, "src"));
            File.WriteAllText(
                Path.Combine(directory.FullName, "src", "p.ts"),
                "const P = {\n  \"soniox\": {\"audio_input_per_million\": 11, \"text_input_per_million\": 13},\n};\n");
            Run("git", directory.FullName, "init", "-q");
            Run("git", directory.FullName, "add", "-A");

            var (exit, output) = Run("python3", directory.FullName, Path.Combine(Root(), "scripts", "price-guard.py"), directory.FullName);

            Assert.Equal(1, exit);
            Assert.Contains("src/p.ts:2", output, StringComparison.Ordinal);
        }
        finally
        {
            directory.Delete(true);
        }
    }
}
