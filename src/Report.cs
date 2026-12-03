using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Trysac.AiBomSystemCard;

internal static class Report
{
    private const string Missing = "_missing_";

    internal static string FormatFinding(Finding f) =>
        f.File + ":" + f.Line.ToString(CultureInfo.InvariantCulture) + ": " + f.Rule + " " + f.Message;

    internal static string Render(AibomDocument doc, IReadOnlyList<Finding> findings, string title, bool card, bool json) =>
        json ? RenderJson(doc, findings) : RenderMarkdown(doc, findings, title, card);

    internal static string RenderFindings(IReadOnlyList<Finding> findings, bool json)
    {
        if (json)
        {
            return Json(w =>
            {
                w.WriteStartObject();
                w.WriteStartArray("findings");
                foreach (var f in findings)
                {
                    WriteFinding(w, f);
                }
                w.WriteEndArray();
                w.WriteEndObject();
            });
        }
        var sb = new StringBuilder();
        foreach (var f in findings)
        {
            sb.Append(FormatFinding(f)).Append('\n');
        }
        return sb.ToString();
    }

    internal static string RenderRules(bool json)
    {
        if (json)
        {
            return Json(w =>
            {
                w.WriteStartArray();
                foreach (var r in Rules.All)
                {
                    w.WriteStartObject();
                    w.WriteString("id", r.Id);
                    w.WriteString("title", r.Title);
                    w.WriteString("description", r.Description);
                    w.WriteEndObject();
                }
                w.WriteEndArray();
            });
        }
        var sb = new StringBuilder();
        foreach (var r in Rules.All)
        {
            sb.Append("- ").Append(r.Id).Append(": ").Append(r.Title).Append(" - ").Append(r.Description).Append('\n');
        }
        return sb.ToString();
    }

    private static string Json(Action<Utf8JsonWriter> body)
    {
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, NewLine = "\n" }))
        {
            body(w);
        }
        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    private static void WriteFinding(Utf8JsonWriter w, Finding f)
    {
        w.WriteStartObject();
        w.WriteString("rule", f.Rule);
        w.WriteString("subject", f.Subject);
        w.WriteString("message", f.Message);
        w.WriteString("file", f.File);
        w.WriteNumber("line", f.Line);
        w.WriteEndObject();
    }

    private static string RenderJson(AibomDocument doc, IReadOnlyList<Finding> findings) => Json(w =>
    {
        w.WriteStartObject();
        w.WriteString("tool", "aibom");
        w.WriteString("schema", "aibom/1");
        w.WriteStartObject("system");
        w.WriteString("name", doc.SystemName);
        w.WriteString("version", doc.Version);
        w.WriteString("reviewDate", doc.ReviewDate);
        w.WriteEndObject();
        w.WriteStartArray("components");
        foreach (var c in doc.Components)
        {
            w.WriteStartObject();
            w.WriteString("kind", c.Kind);
            w.WriteString("name", c.Name);
            w.WriteString("version", c.Version);
            w.WriteString("provider", c.Provider);
            w.WriteString("dataRegion", c.DataRegion);
            w.WriteString("license", c.License);
            w.WriteString("owner", c.Owner);
            w.WriteString("source", c.File.Length == 0 ? string.Empty : c.File + ":" + c.Line.ToString(CultureInfo.InvariantCulture));
            w.WriteEndObject();
        }
        w.WriteEndArray();
        w.WriteStartObject("limits");
        w.WriteString("intendedUse", doc.IntendedUse);
        w.WriteString("prohibitedUse", doc.ProhibitedUse);
        w.WriteString("limits", doc.Limits);
        w.WriteString("biasEvaluation", doc.BiasEvaluation);
        w.WriteEndObject();
        w.WriteStartArray("gaps");
        foreach (var f in findings)
        {
            WriteFinding(w, f);
        }
        w.WriteEndArray();
        w.WriteEndObject();
    });

    private static string RenderMarkdown(AibomDocument doc, IReadOnlyList<Finding> findings, string title, bool card)
    {
        var sb = new StringBuilder();
        sb.Append("# ").Append(title).Append("\n\n");
        if (card)
        {
            Bullet(sb, "System", doc.SystemName);
            Bullet(sb, "Version", doc.Version);
            Bullet(sb, "Review date", doc.ReviewDate);
            sb.Append('\n');
            Section(sb, "Intended use", doc.IntendedUse);
            Section(sb, "Prohibited use", doc.ProhibitedUse);
            Section(sb, "Limits", doc.Limits);
            Section(sb, "Bias and risk evaluation", doc.BiasEvaluation);
        }
        sb.Append("## Components\n\n| Kind | Name | Version | Provider | Data region | License | Owner |\n|---|---|---|---|---|---|---|\n");
        foreach (var c in doc.Components)
        {
            sb.Append("| ").Append(Cell(c.Kind)).Append(" | ").Append(Cell(c.Name)).Append(" | ").Append(Cell(c.Version))
                .Append(" | ").Append(Cell(c.Provider)).Append(" | ").Append(Cell(c.DataRegion)).Append(" | ")
                .Append(Cell(c.License)).Append(" | ").Append(Cell(c.Owner)).Append(" |\n");
        }
        sb.Append("\n## Gaps\n\n");
        if (findings.Count == 0)
        {
            sb.Append("None.\n");
        }
        foreach (var f in findings)
        {
            sb.Append("- ").Append(FormatFinding(f)).Append('\n');
        }
        return sb.ToString();
    }

    private static void Bullet(StringBuilder sb, string label, string value) =>
        sb.Append("- **").Append(label).Append(":** ").Append(value.Length == 0 ? Missing : value).Append('\n');

    private static void Section(StringBuilder sb, string label, string value) =>
        sb.Append("## ").Append(label).Append("\n\n").Append(value.Length == 0 ? Missing : value).Append("\n\n");

    private static string Cell(string v) =>
        v.Length == 0 ? "-" : v.Replace("|", "\\|", StringComparison.Ordinal);
}
