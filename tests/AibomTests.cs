using System.Globalization;
using Xunit;

namespace Trysac.AiBomSystemCard.Tests;

/// <summary>Temporary directory used as an inert fixture (sample data, never executed).</summary>
internal sealed class Fixture : IDisposable
{
    public Fixture()
    {
        Root = Directory.CreateTempSubdirectory("aibom").FullName;
    }

    public string Root { get; }

    public string Write(string rel, string content)
    {
        var p = Path.Combine(Root, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllText(p, content);
        return p;
    }

    public void Dispose() => Directory.Delete(Root, true);
}

internal static class Harness
{
    public static (int Code, string Out, string Err) Invoke(params string[] args)
    {
        using var o = new StringWriter();
        using var e = new StringWriter();
        var code = Cli.Run(args, o, e);
        return (code, o.ToString(), e.ToString());
    }

    public static string Complete() => string.Join(
        "\n",
        "system: Support Bot",
        "version: 1.0.0",
        "review_date: 2025-01-15",
        "intended_use: Answer product questions",
        "prohibited_use: Medical advice",
        "limits: English only",
        "bias_evaluation: Reviewed quarterly",
        "components:",
        "  - name: gpt-4o-2024-08-06",
        "    kind: model",
        "    version: 2024-08-06",
        "    provider: openai",
        "    owner: ml-team",
        "  - name: openai",
        "    kind: provider",
        "    data_region: eu",
        "    owner: ml-team",
        "  - name: customer-faq",
        "    kind: dataset",
        "    license: CC-BY-4.0",
        "    owner: data-team",
        string.Empty);
}

/// <summary>Unit and end-to-end tests.</summary>
public class AibomTests
{
    [Fact]
    public void CompleteCardExitsZero()
    {
        using var fx = new Fixture();
        var path = fx.Write("aibom.yaml", Harness.Complete());
        var check = Harness.Invoke("check", path);
        Assert.Equal(0, check.Code);
        Assert.Equal(string.Empty, check.Out);
        var card = Harness.Invoke("card", path);
        Assert.Equal(0, card.Code);
        Assert.Contains("# System card", card.Out, StringComparison.Ordinal);
        Assert.Contains("English only", card.Out, StringComparison.Ordinal);
        Assert.Contains("None.", card.Out, StringComparison.Ordinal);
        var json = Harness.Invoke("card", path, "--format", "json");
        Assert.Equal(0, json.Code);
        Assert.Contains("\"gaps\": []", json.Out, StringComparison.Ordinal);
        var checkJson = Harness.Invoke("check", path, "--format", "json");
        Assert.Contains("\"findings\": []", checkJson.Out, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("    version: 2024-08-06\n", "SK056-R01")]
    [InlineData("    data_region: eu\n", "SK056-R02")]
    [InlineData("    license: CC-BY-4.0\n", "SK056-R03")]
    [InlineData("limits: English only\n", "SK056-R04")]
    [InlineData("intended_use: Answer product questions\n", "SK056-R04")]
    [InlineData("bias_evaluation: Reviewed quarterly\n", "SK056-R05")]
    [InlineData("    owner: data-team\n", "SK056-R06")]
    [InlineData("review_date: 2025-01-15\n", "SK056-R07")]
    public void MissingFieldTriggersOnlyItsRule(string removed, string rule)
    {
        using var fx = new Fixture();
        var path = fx.Write("aibom.yaml", Harness.Complete().Replace(removed, string.Empty, StringComparison.Ordinal));
        var r = Harness.Invoke("check", path);
        Assert.Equal(1, r.Code);
        var lines = r.Out.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Single(lines);
        Assert.Contains(rule, lines[0], StringComparison.Ordinal);
        Assert.StartsWith("aibom.yaml:", lines[0], StringComparison.Ordinal);
        var json = Harness.Invoke("check", path, "--format", "json");
        Assert.Contains(rule, json.Out, StringComparison.Ordinal);
        var card = Harness.Invoke("card", path);
        Assert.Equal(1, card.Code);
    }

    [Fact]
    public void CardMarksMissingFields()
    {
        using var fx = new Fixture();
        var path = fx.Write("aibom.yaml", "system: Bot\n");
        var r = Harness.Invoke("card", path);
        Assert.Equal(1, r.Code);
        Assert.Contains("_missing_", r.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void ScanDetectsProviderAndModel()
    {
        using var fx = new Fixture();
        fx.Write("app.py", "import openai\nclient.chat(model=\"gpt-4o\")\n");
        var r = Harness.Invoke("scan", fx.Root);
        Assert.Equal(1, r.Code);
        Assert.Contains("\"name\": \"openai\"", r.Out, StringComparison.Ordinal);
        Assert.Contains("\"name\": \"gpt-4o\"", r.Out, StringComparison.Ordinal);
        Assert.Contains("SK056-R01", r.Out, StringComparison.Ordinal);
        var md = Harness.Invoke("scan", fx.Root, "--format", "md");
        Assert.Contains("| model | gpt-4o |", md.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void ScanVersionedModelHasNoR01()
    {
        using var fx = new Fixture();
        fx.Write("app.ts", "const m = 'claude-3-5-sonnet-20241022';\n");
        var r = Harness.Invoke("scan", fx.Root);
        Assert.Contains("claude-3-5-sonnet-20241022", r.Out, StringComparison.Ordinal);
        Assert.DoesNotContain("SK056-R01", r.Out, StringComparison.Ordinal);
        Assert.Contains("\"provider\": \"anthropic\"", r.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void ScanDetectsDatasetWithoutLicense()
    {
        using var fx = new Fixture();
        fx.Write("train.py", "ds = load_dataset(\"imdb\")\n");
        var r = Harness.Invoke("scan", fx.Root);
        Assert.Contains("SK056-R03", r.Out, StringComparison.Ordinal);
        Assert.Contains("imdb", r.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void ScanWithoutAiComponentsHasNoFindings()
    {
        using var fx = new Fixture();
        fx.Write("notes.md", "nothing to see here\n");
        var r = Harness.Invoke("scan", fx.Root);
        Assert.Equal(0, r.Code);
        Assert.Contains("\"components\": []", r.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void EnvExampleNeverPrintsValues()
    {
        using var fx = new Fixture();
        fx.Write(".env.example", "OPENAI_API_KEY=sk-inert-sample-value\nexport ANTHROPIC_API_KEY=another-inert-value\nPLAIN=1\n");
        var r = Harness.Invoke("scan", fx.Root);
        Assert.Contains("\"name\": \"openai\"", r.Out, StringComparison.Ordinal);
        Assert.Contains("\"name\": \"anthropic\"", r.Out, StringComparison.Ordinal);
        Assert.DoesNotContain("inert", r.Out, StringComparison.Ordinal);
        Assert.DoesNotContain("inert", r.Err, StringComparison.Ordinal);
    }

    [Fact]
    public void ScanSkipsIgnoredFilesAndDirectories()
    {
        using var fx = new Fixture();
        fx.Write("node_modules/x/a.js", "gpt-4\n");
        fx.Write("blob.bin", "gpt-4\n");
        fx.Write("aibom.yaml", "components:\n  - name: gpt-4\n");
        fx.Write("big.txt", new string('a', (int)Scanner.MaxFileBytes + 10) + " gpt-4\n");
        var r = Harness.Invoke("scan", fx.Root);
        Assert.Equal(0, r.Code);
        var deep = string.Join("/", Enumerable.Repeat("d", Scanner.MaxDepth + 2));
        fx.Write(deep + "/f.py", "import cohere\n");
        Assert.Equal(0, Harness.Invoke("scan", fx.Root).Code);
    }

    [Fact]
    public void ScanMapsLlamaAndHuggingFace()
    {
        using var fx = new Fixture();
        fx.Write("a/b.py", "m = 'llama-3.1-8b-v2'  # huggingface\n");
        var r = Harness.Invoke("scan", fx.Root);
        Assert.Contains("\"name\": \"huggingface\"", r.Out, StringComparison.Ordinal);
        Assert.Contains("\"provider\": \"meta\"", r.Out, StringComparison.Ordinal);
        Assert.Contains("a/b.py:1", r.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void OutputIsByteIdenticalAcrossRuns()
    {
        using var fx = new Fixture();
        fx.Write("b.py", "import openai\nx = 'gpt-4o'\n");
        fx.Write("a.py", "import anthropic\nload_dataset('wiki')\n");
        var one = Harness.Invoke("scan", fx.Root);
        var two = Harness.Invoke("scan", fx.Root);
        Assert.Equal(one.Out, two.Out);
        var path = fx.Write("aibom.yaml", Harness.Complete());
        Assert.Equal(Harness.Invoke("card", path).Out, Harness.Invoke("card", path).Out);
    }

    [Fact]
    public void MissingDirectoryAndFileExitTwo()
    {
        var scan = Harness.Invoke("scan", "/nonexistent-dir-for-aibom-test");
        Assert.Equal(2, scan.Code);
        Assert.Contains("not_found", scan.Err, StringComparison.Ordinal);
        Assert.Equal(2, Harness.Invoke("check", "/nonexistent-dir-for-aibom-test/aibom.yaml").Code);
        var longName = new string('x', 500);
        Assert.True(Harness.Invoke("scan", longName).Err.Length < 250);
    }

    [Fact]
    public void UsageErrorsExitTwo()
    {
        Assert.Equal(2, Harness.Invoke().Code);
        Assert.Equal(2, Harness.Invoke("nope").Code);
        Assert.Equal(2, Harness.Invoke("rules", "--format").Code);
        Assert.Equal(2, Harness.Invoke("rules", "--format", "xml").Code);
        Assert.Equal(2, Harness.Invoke("rules", "--bogus").Code);
        Assert.Equal(2, Harness.Invoke("scan").Code);
        Assert.Equal(2, Harness.Invoke("rules", "extra").Code);
        Assert.Equal(2, Harness.Invoke("check", "a", "b").Code);
    }

    [Fact]
    public void RulesListsEveryRule()
    {
        var md = Harness.Invoke("rules");
        var json = Harness.Invoke("rules", "--format", "json");
        Assert.Equal(0, md.Code);
        Assert.Equal(7, Rules.All.Count);
        foreach (var r in Rules.All)
        {
            Assert.Contains(r.Id, md.Out, StringComparison.Ordinal);
            Assert.Contains(r.Id, json.Out, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void NullArgumentsAreRejected()
    {
        Assert.Throws<ArgumentNullException>(() => Cli.Run(null!, TextWriter.Null, TextWriter.Null));
        Assert.Throws<ArgumentNullException>(() => Cli.Run([], null!, TextWriter.Null));
        Assert.Throws<ArgumentNullException>(() => Cli.Run([], TextWriter.Null, null!));
        Assert.Throws<ArgumentNullException>(() => Rules.Check(null!));
        Assert.Throws<ArgumentNullException>(() => Rules.CheckComponents(null!));
        Assert.Throws<ArgumentNullException>(() => Scanner.Scan(null!));
        Assert.Throws<ArgumentNullException>(() => AibomYaml.Parse(null!, "f"));
        Assert.Throws<ArgumentNullException>(() => AibomYaml.Parse("a: b", null!));
    }

    [Theory]
    [InlineData("no colon here\n")]
    [InlineData("components: x\n")]
    [InlineData("  indented: x\n")]
    [InlineData("components:\n  stray: x\n")]
    [InlineData("components:\n  - kind: model\n")]
    public void MalformedYamlIsRejected(string text)
    {
        var e = Assert.Throws<AibomException>(() => AibomYaml.Parse(text, "aibom.yaml"));
        Assert.Equal("invalid_yaml", e.Code);
    }

    [Fact]
    public void YamlLimitsAreEnforced()
    {
        var big = Assert.Throws<AibomException>(() => AibomYaml.Parse(new string('a', AibomYaml.MaxBytes + 1), "f"));
        Assert.Equal("too_large", big.Code);
        var many = "components:\n" + string.Concat(Enumerable.Range(0, AibomYaml.MaxComponents + 1)
            .Select(i => "  - name: m" + i.ToString(CultureInfo.InvariantCulture) + "\n"));
        Assert.Equal("too_large", Assert.Throws<AibomException>(() => AibomYaml.Parse(many, "f")).Code);
    }

    [Fact]
    public void YamlHandlesQuotesCommentsAndBareDash()
    {
        var doc = AibomYaml.Parse("# c\nsystem: \"Bot\" # note\nreview_date: # none\ncomponents:\n  -\n    name: x\n    kind: Dataset\n", "f");
        Assert.Equal("Bot", doc.SystemName);
        Assert.Equal(string.Empty, doc.ReviewDate);
        Assert.Equal("dataset", doc.Components[0].Kind);
    }

    [Fact]
    public void ExceptionConstructors()
    {
        Assert.Equal("aibom_error", new AibomException().Code);
        Assert.Equal("m", new AibomException("m").Message);
        var cause = new InvalidOperationException("c");
        Assert.Same(cause, new AibomException("m", cause).InnerException);
        Assert.Equal("x", new AibomException("x", "m").Code);
    }
}
