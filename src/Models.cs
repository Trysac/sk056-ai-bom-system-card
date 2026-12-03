namespace Trysac.AiBomSystemCard;

/// <summary>One component of the AI system.</summary>
/// <param name="Kind">model, provider, dataset or library.</param>
/// <param name="Name">The component name.</param>
/// <param name="Version">The version, empty when unknown.</param>
/// <param name="Provider">The provider name, empty when unknown.</param>
/// <param name="DataRegion">The data region, empty when unknown.</param>
/// <param name="License">The license, empty when unknown.</param>
/// <param name="Owner">The responsible owner, empty when unknown.</param>
/// <param name="File">The file where the component was found.</param>
/// <param name="Line">The 1-based line in the file.</param>
public sealed record Component(
    string Kind,
    string Name,
    string Version,
    string Provider,
    string DataRegion,
    string License,
    string Owner,
    string File,
    int Line);

/// <summary>The AI-BOM and system card data.</summary>
/// <param name="File">The source file name.</param>
/// <param name="SystemName">The system name.</param>
/// <param name="Version">The system version.</param>
/// <param name="ReviewDate">The review date.</param>
/// <param name="IntendedUse">The intended use.</param>
/// <param name="ProhibitedUse">The prohibited use.</param>
/// <param name="Limits">The known limits.</param>
/// <param name="BiasEvaluation">The bias and risk evaluation.</param>
/// <param name="Components">The components.</param>
public sealed record AibomDocument(
    string File,
    string SystemName,
    string Version,
    string ReviewDate,
    string IntendedUse,
    string ProhibitedUse,
    string Limits,
    string BiasEvaluation,
    IReadOnlyList<Component> Components);

/// <summary>A rule violation.</summary>
/// <param name="Rule">The rule id.</param>
/// <param name="File">The file.</param>
/// <param name="Line">The 1-based line.</param>
/// <param name="Subject">The component name or <c>system</c>.</param>
/// <param name="Message">The message.</param>
public sealed record Finding(string Rule, string File, int Line, string Subject, string Message);

/// <summary>Description of a rule.</summary>
/// <param name="Id">The rule id.</param>
/// <param name="Title">Short title.</param>
/// <param name="Description">What the rule checks.</param>
public sealed record RuleInfo(string Id, string Title, string Description);
