using Xunit;

namespace Trysac.AiBomSystemCard.Tests;

public class AcceptanceLiteralsTests
{
    private static string? FindRoot([System.Runtime.CompilerServices.CallerFilePath] string? source = null)
    {
        foreach (var start in new[] { Path.GetDirectoryName(source), Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var d = start is null ? null : new DirectoryInfo(start);
            while (d is not null && !File.Exists(Path.Combine(d.FullName, "README.md")))
            {
                d = d.Parent;
            }

            if (d is not null)
            {
                return d.FullName;
            }
        }

        return null;
    }

    [Theory]
    [InlineData("--format json")]
    [InlineData("--format md")]
    public void FormatFlagWorks(string flag)
    {
        using var f = new Fixture();
        f.Write("requirements.txt", "openai==1.0.0\n");
        var parts = flag.Split(' ');
        var r = Harness.Invoke("scan", f.Root, parts[0], parts[1]);
        Assert.True(r.Code is 0 or 1);
        Assert.NotEmpty(r.Out);
    }

    [Fact]
    public void ReadmeHasSectionsWithinLimit()
    {
        var root = FindRoot();
        Assert.NotNull(root);
        var lines = File.ReadAllLines(Path.Combine(root!, "README.md"));
        Assert.True(lines.Length <= 70);
        var text = string.Join("\n", lines);
        foreach (var h in new[] { "## Install", "## Usage", "## Exit codes" })
        {
            Assert.Contains(h, text);
        }
    }

    [Fact]
    public void DocsExist()
    {
        var root = FindRoot()!;
        foreach (var rel in new[] { "docs/usage.md", "docs/rules.md" })
        {
            Assert.True(File.Exists(Path.Combine(root, rel)));
        }
    }

    [Fact]
    public void LiteSkillUsesDescriptionVerbatim()
    {
        var root = FindRoot()!;
        var text = File.ReadAllText(Path.Combine(root, "skill/ai-bom-system-card/SKILL.md"));
        Assert.Contains("name: ai-bom-system-card", text);
        Assert.Contains("Use when", text);
    }

    [Fact]
    public void PublicDocsDoNotReferencePrivatePack()
    {
        var root = FindRoot()!;
        var text = File.ReadAllText(Path.Combine(root, "README.md"));
        foreach (var s in new[] { "pro/ai-bom-system-card/", "templates/report.md", "pro/listing.md" })
        {
            Assert.DoesNotContain(s, text);
        }
    }
}
