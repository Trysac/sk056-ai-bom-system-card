using System.Text.RegularExpressions;

namespace Trysac.AiBomSystemCard;

/// <summary>Detects providers, models and datasets in repository files. Reads files only, never environment variables.</summary>
public static class Scanner
{
    /// <summary>Maximum number of files read.</summary>
    public const int MaxFiles = 5000;

    /// <summary>Maximum size of a file read, in bytes.</summary>
    public const long MaxFileBytes = 512 * 1024;

    /// <summary>Maximum directory depth.</summary>
    public const int MaxDepth = 12;

    private static readonly string[] SkipDirs = [".git", "node_modules", "bin", "obj", ".venv", "__pycache__"];

    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".py", ".js", ".ts", ".tsx", ".json", ".txt", ".md", ".yaml", ".yml", ".toml", ".cfg", ".ini", ".cs", ".go", ".rs", ".java",
    };

    private static readonly string[] EnvFiles = [".env.example", ".env.sample", ".env.template"];

    // Detection patterns: data only, never executed.
    private static readonly (string Provider, string Keyword)[] ProviderKeywords =
    [
        ("openai", "openai"),
        ("anthropic", "anthropic"),
        ("google", "google-generativeai"),
        ("google", "google.generativeai"),
        ("google", "generative-ai"),
        ("google", "gemini"),
        ("cohere", "cohere"),
        ("mistral", "mistralai"),
        ("mistral", "mistral_api"),
        ("huggingface", "huggingface"),
        ("huggingface", "hf_token"),
        ("aws-bedrock", "bedrock"),
    ];

    private static readonly (string Prefix, string Provider)[] ModelProviders =
    [
        ("gpt-", "openai"),
        ("claude-", "anthropic"),
        ("gemini-", "google"),
        ("mistral-", "mistral"),
        ("command-", "cohere"),
        ("llama", "meta"),
    ];

    private static readonly char[] TrimChars = ['-', '.'];

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);

    private static readonly Regex ModelRegex = new(
        @"\b(?:gpt-[0-9][a-z0-9.\-]*|claude-[a-z0-9.\-]+|gemini-[a-z0-9.\-]+|mistral-[a-z0-9.\-]+|llama-?[0-9][a-z0-9.\-]*|command-[a-z0-9.\-]+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        Timeout);

    private static readonly Regex VersionRegex = new(
        @"[0-9]{4}-[0-9]{2}-[0-9]{2}|[0-9]{8}|v[0-9]+(?:\.[0-9]+)*$",
        RegexOptions.CultureInvariant,
        Timeout);

    private static readonly Regex DatasetRegex = new(
        @"load_dataset\(\s*[\x22']([^\x22']{1,200})[\x22']",
        RegexOptions.CultureInvariant,
        Timeout);

    private static readonly Regex EnvKeyRegex = new(
        @"^\s*(?:export\s+)?([A-Za-z_][A-Za-z0-9_]*)\s*=",
        RegexOptions.CultureInvariant,
        Timeout);

    /// <summary>Scans a directory.</summary>
    /// <param name="directory">The directory to scan.</param>
    /// <returns>Detected components sorted by kind and name.</returns>
    /// <exception cref="AibomException">The directory does not exist (code <c>not_found</c>).</exception>
    public static IReadOnlyList<Component> Scan(string directory)
    {
        ArgumentNullException.ThrowIfNull(directory);
        if (!Directory.Exists(directory))
        {
            throw new AibomException("not_found", "directory not found: " + Cli.Clip(directory));
        }
        var st = new State();
        Walk(directory, string.Empty, 0, st);
        return st.Items.Values
            .OrderBy(c => c.Kind, StringComparer.Ordinal)
            .ThenBy(c => c.Name, StringComparer.Ordinal)
            .ToList();
    }

    private static void Walk(string abs, string rel, int depth, State st)
    {
        if (depth > MaxDepth)
        {
            return;
        }
        string[] files;
        string[] dirs;
        try
        {
            files = Directory.GetFiles(abs);
            dirs = Directory.GetDirectories(abs);
        }
        catch (IOException)
        {
            return;
        }
        catch (UnauthorizedAccessException)
        {
            return;
        }
        Array.Sort(files, StringComparer.Ordinal);
        Array.Sort(dirs, StringComparer.Ordinal);
        foreach (var f in files)
        {
            if (st.Count >= MaxFiles)
            {
                return;
            }
            ScanFile(f, rel + Path.GetFileName(f), st);
        }
        foreach (var d in dirs)
        {
            var name = Path.GetFileName(d);
            if (SkipDirs.Contains(name, StringComparer.Ordinal) || new DirectoryInfo(d).LinkTarget is not null)
            {
                continue;
            }
            Walk(d, rel + name + "/", depth + 1, st);
        }
    }

    private static void ScanFile(string path, string rel, State st)
    {
        var name = Path.GetFileName(path);
        var isEnv = EnvFiles.Contains(name, StringComparer.Ordinal);
        if (!isEnv && !TextExtensions.Contains(Path.GetExtension(path)))
        {
            return;
        }
        if (name is "aibom.yaml" or "aibom.yml")
        {
            return;
        }
        string[] lines;
        try
        {
            if (new FileInfo(path).Length > MaxFileBytes)
            {
                return;
            }
            lines = File.ReadAllLines(path);
        }
        catch (IOException)
        {
            return;
        }
        catch (UnauthorizedAccessException)
        {
            return;
        }
        st.Count++;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var n = i + 1;
            if (isEnv)
            {
                // Only the key name is inspected; the value is never read into output.
                var key = EnvKeyRegex.Match(line);
                if (key.Success)
                {
                    AddProviders(key.Groups[1].Value.ToLowerInvariant(), rel, n, st);
                }
                continue;
            }
            foreach (Match m in ModelRegex.Matches(line))
            {
                AddModel(m.Value.TrimEnd(TrimChars).ToLowerInvariant(), rel, n, st);
            }
            foreach (Match m in DatasetRegex.Matches(line))
            {
                st.Add(new Component("dataset", m.Groups[1].Value, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, rel, n));
            }
            AddProviders(line.ToLowerInvariant(), rel, n, st);
        }
    }

    private static void AddProviders(string lower, string rel, int line, State st)
    {
        foreach (var (provider, keyword) in ProviderKeywords)
        {
            if (lower.Contains(keyword, StringComparison.Ordinal))
            {
                AddProvider(provider, rel, line, st);
            }
        }
    }

    private static void AddProvider(string provider, string rel, int line, State st) =>
        st.Add(new Component("provider", provider, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, rel, line));

    private static void AddModel(string name, string rel, int line, State st)
    {
        var provider = string.Empty;
        foreach (var (prefix, p) in ModelProviders)
        {
            if (name.StartsWith(prefix, StringComparison.Ordinal))
            {
                provider = p;
                break;
            }
        }
        var version = VersionRegex.Match(name);
        st.Add(new Component("model", name, version.Success ? version.Value : string.Empty, provider, string.Empty, string.Empty, string.Empty, rel, line));
        if (provider.Length > 0)
        {
            AddProvider(provider, rel, line, st);
        }
    }

    private sealed class State
    {
        public Dictionary<string, Component> Items { get; } = new(StringComparer.Ordinal);

        public int Count { get; set; }

        public void Add(Component c) => Items.TryAdd(c.Kind + "/" + c.Name, c);
    }
}
