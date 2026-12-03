namespace Trysac.AiBomSystemCard;

/// <summary>The SK056 rules.</summary>
public static class Rules
{
    /// <summary>Gets every rule in id order.</summary>
    public static IReadOnlyList<RuleInfo> All { get; } = new RuleInfo[]
    {
        new("SK056-R01", "Model without version", "A model component has no version or dated snapshot."),
        new("SK056-R02", "Provider without data region", "A provider component does not state where data is processed."),
        new("SK056-R03", "Dataset without license", "A dataset component has no license."),
        new("SK056-R04", "No intended use or limits", "The system card has no intended use or no limits."),
        new("SK056-R05", "No bias or risk evaluation", "The system card has no bias or risk evaluation."),
        new("SK056-R06", "Component without owner", "A component has no responsible owner."),
        new("SK056-R07", "No review date", "The system card has no review date."),
    };

    /// <summary>Checks component-level rules (R01, R02, R03, R06).</summary>
    /// <param name="components">The components.</param>
    /// <returns>The findings in stable order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="components"/> is null.</exception>
    public static IReadOnlyList<Finding> CheckComponents(IEnumerable<Component> components)
    {
        ArgumentNullException.ThrowIfNull(components);
        var list = new List<Finding>();
        foreach (var c in components)
        {
            var name = Cli.Clip(c.Name);
            if (c.Kind == "model" && c.Version.Length == 0)
            {
                list.Add(New("SK056-R01", c, "model '" + name + "' has no version"));
            }
            if (c.Kind == "provider" && c.DataRegion.Length == 0)
            {
                list.Add(New("SK056-R02", c, "provider '" + name + "' has no data region"));
            }
            if (c.Kind == "dataset" && c.License.Length == 0)
            {
                list.Add(New("SK056-R03", c, "dataset '" + name + "' has no license"));
            }
            if (c.Owner.Length == 0)
            {
                list.Add(New("SK056-R06", c, "component '" + name + "' has no owner"));
            }
        }
        return Sort(list);
    }

    /// <summary>Checks every rule on a document.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The findings in stable order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> is null.</exception>
    public static IReadOnlyList<Finding> Check(AibomDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var list = new List<Finding>(CheckComponents(document.Components));
        var parts = new List<string>();
        if (document.IntendedUse.Length == 0)
        {
            parts.Add("intended_use");
        }
        if (document.Limits.Length == 0)
        {
            parts.Add("limits");
        }
        if (parts.Count > 0)
        {
            list.Add(new Finding("SK056-R04", document.File, 1, "system", "missing " + string.Join(" and ", parts)));
        }
        if (document.BiasEvaluation.Length == 0)
        {
            list.Add(new Finding("SK056-R05", document.File, 1, "system", "missing bias_evaluation"));
        }
        if (document.ReviewDate.Length == 0)
        {
            list.Add(new Finding("SK056-R07", document.File, 1, "system", "missing review_date"));
        }
        return Sort(list);
    }

    private static Finding New(string rule, Component c, string message) =>
        new(rule, c.File, c.Line, c.Name, message);

    private static List<Finding> Sort(List<Finding> list) =>
        list.OrderBy(f => f.File, StringComparer.Ordinal)
            .ThenBy(f => f.Line)
            .ThenBy(f => f.Rule, StringComparer.Ordinal)
            .ToList();
}
