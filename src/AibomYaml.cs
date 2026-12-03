using System.Globalization;

namespace Trysac.AiBomSystemCard;

/// <summary>Parser of the small <c>aibom.yaml</c> subset: top-level scalars and a <c>components:</c> list of flat maps.</summary>
public static class AibomYaml
{
    /// <summary>Maximum accepted text length.</summary>
    public const int MaxBytes = 1024 * 1024;

    /// <summary>Maximum number of components.</summary>
    public const int MaxComponents = 500;

    /// <summary>Parses the text of an aibom.yaml file.</summary>
    /// <param name="text">The YAML text.</param>
    /// <param name="file">The file name used in findings.</param>
    /// <returns>The document.</returns>
    /// <exception cref="AibomException">The text is too large or malformed (code <c>too_large</c> or <c>invalid_yaml</c>).</exception>
    public static AibomDocument Parse(string text, string file)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(file);
        if (text.Length > MaxBytes)
        {
            throw new AibomException("too_large", "aibom.yaml exceeds " + MaxBytes.ToString(CultureInfo.InvariantCulture) + " characters");
        }
        var top = new Dictionary<string, string>(StringComparer.Ordinal);
        var items = new List<(Dictionary<string, string> Fields, int Line)>();
        Dictionary<string, string>? cur = null;
        var inComponents = false;
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var raw = lines[i].TrimEnd('\r');
            var t = raw.Trim();
            if (t.Length == 0 || t[0] == '#')
            {
                continue;
            }
            var n = i + 1;
            if (raw[0] != ' ' && raw[0] != '\t')
            {
                cur = null;
                var (k, v) = Split(t, n);
                if (k == "components")
                {
                    if (v.Length != 0)
                    {
                        throw Bad(n, "components must be a list");
                    }
                    inComponents = true;
                }
                else
                {
                    inComponents = false;
                    top[k] = v;
                }
                continue;
            }
            if (!inComponents)
            {
                throw Bad(n, "unexpected indentation");
            }
            if (t == "-" || t.StartsWith("- ", StringComparison.Ordinal))
            {
                if (items.Count >= MaxComponents)
                {
                    throw new AibomException("too_large", "more than " + MaxComponents.ToString(CultureInfo.InvariantCulture) + " components");
                }
                cur = new Dictionary<string, string>(StringComparer.Ordinal);
                items.Add((cur, n));
                t = t.Length > 2 ? t[2..].Trim() : string.Empty;
                if (t.Length == 0)
                {
                    continue;
                }
            }
            else if (cur is null)
            {
                throw Bad(n, "field outside a component");
            }
            var (ck, cv) = Split(t, n);
            cur[ck] = cv;
        }
        var components = new List<Component>();
        foreach (var (fields, line) in items)
        {
            var name = Get(fields, "name");
            if (name.Length == 0)
            {
                throw Bad(line, "component has no name");
            }
            var kind = Get(fields, "kind").ToLowerInvariant();
            components.Add(new Component(
                kind.Length == 0 ? "model" : kind,
                name,
                Get(fields, "version"),
                Get(fields, "provider"),
                Get(fields, "data_region"),
                Get(fields, "license"),
                Get(fields, "owner"),
                file,
                line));
        }
        return new AibomDocument(
            file,
            Get(top, "system"),
            Get(top, "version"),
            Get(top, "review_date"),
            Get(top, "intended_use"),
            Get(top, "prohibited_use"),
            Get(top, "limits"),
            Get(top, "bias_evaluation"),
            components);
    }

    private static string Get(Dictionary<string, string> map, string key) =>
        map.TryGetValue(key, out var v) ? v : string.Empty;

    private static AibomException Bad(int line, string message) =>
        new("invalid_yaml", "line " + line.ToString(CultureInfo.InvariantCulture) + ": " + message);

    private static (string Key, string Value) Split(string t, int line)
    {
        var idx = t.IndexOf(':');
        if (idx < 1)
        {
            throw Bad(line, "expected key: value");
        }
        return (t[..idx].Trim().ToLowerInvariant(), Clean(t[(idx + 1)..]));
    }

    private static string Clean(string value)
    {
        var v = value.Trim();
        if (v.Length >= 2 && (v[0] == '"' || v[0] == '\''))
        {
            var close = v.IndexOf(v[0], 1);
            if (close > 0)
            {
                var rest = v[(close + 1)..].Trim();
                if (rest.Length == 0 || rest[0] == '#')
                {
                    return v[1..close];
                }
            }
        }
        if (v.Length >= 2 && (v[0] == '"' || v[0] == '\'') && v[^1] == v[0])
        {
            return v[1..^1];
        }
        if (v.Length > 0 && v[0] == '#')
        {
            return string.Empty;
        }
        var c = v.IndexOf(" #", StringComparison.Ordinal);
        return c >= 0 ? v[..c].TrimEnd() : v;
    }
}
