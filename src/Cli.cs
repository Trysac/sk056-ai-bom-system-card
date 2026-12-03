using System.Globalization;

namespace Trysac.AiBomSystemCard;

/// <summary>The <c>aibom</c> command line: scan, card, check and rules.</summary>
public static class Cli
{
    /// <summary>Maximum size of an aibom.yaml file, in bytes.</summary>
    public const long MaxYamlFileBytes = AibomYaml.MaxBytes;

    private const string Usage =
        "usage: aibom scan <dir> [--format json|md] | card <aibom.yaml> [--format json|md] | check <aibom.yaml> [--format json|md] | rules [--format json|md]";

    /// <summary>Runs the command line.</summary>
    /// <param name="args">The arguments, without the program name.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>0 without findings, 1 with findings, 2 on a usage error.</returns>
    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        try
        {
            return Dispatch(args, output);
        }
        catch (AibomException e)
        {
            error.WriteLine("error[" + e.Code + "]: " + e.Message);
            return 2;
        }
    }

    internal static string Clip(string s) => s.Length <= 100 ? s : s[..100] + "...";

    private static int Dispatch(IReadOnlyList<string> args, TextWriter output)
    {
        if (args.Count == 0)
        {
            throw new AibomException("usage", Usage);
        }
        string? format = null;
        var positional = new List<string>();
        for (var i = 1; i < args.Count; i++)
        {
            var a = args[i];
            if (a == "--format")
            {
                if (i + 1 >= args.Count)
                {
                    throw new AibomException("usage", "--format needs a value");
                }
                format = args[++i];
                if (format != "json" && format != "md")
                {
                    throw new AibomException("usage", "unsupported format: " + Clip(format));
                }
            }
            else if (a.StartsWith("--", StringComparison.Ordinal))
            {
                throw new AibomException("usage", "unknown flag: " + Clip(a));
            }
            else
            {
                positional.Add(a);
            }
        }
        switch (args[0])
        {
            case "rules":
                Expect(positional, 0);
                output.Write(Report.RenderRules(format == "json"));
                return 0;
            case "scan":
                {
                    Expect(positional, 1);
                    var comps = Scanner.Scan(positional[0]);
                    var doc = new AibomDocument(string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, comps);
                    var findings = Rules.CheckComponents(comps);
                    output.Write(Report.Render(doc, findings, "AI-BOM", false, format != "md"));
                    return findings.Count == 0 ? 0 : 1;
                }
            case "card":
                {
                    Expect(positional, 1);
                    var doc = Load(positional[0]);
                    var findings = Rules.Check(doc);
                    output.Write(Report.Render(doc, findings, "System card", true, format == "json"));
                    return findings.Count == 0 ? 0 : 1;
                }
            case "check":
                {
                    Expect(positional, 1);
                    var findings = Rules.Check(Load(positional[0]));
                    output.Write(Report.RenderFindings(findings, format == "json"));
                    return findings.Count == 0 ? 0 : 1;
                }
            default:
                throw new AibomException("usage", "unknown command: " + Clip(args[0]));
        }
    }

    private static void Expect(List<string> positional, int count)
    {
        if (positional.Count != count)
        {
            throw new AibomException("usage", "expected " + count.ToString(CultureInfo.InvariantCulture) + " argument(s)");
        }
    }

    private static AibomDocument Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new AibomException("not_found", "file not found: " + Clip(path));
        }
        if (new FileInfo(path).Length > MaxYamlFileBytes * 4)
        {
            throw new AibomException("too_large", "aibom.yaml is too large");
        }
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (IOException)
        {
            throw new AibomException("not_found", "cannot read file: " + Clip(path));
        }
        return AibomYaml.Parse(text, Path.GetFileName(path));
    }
}
