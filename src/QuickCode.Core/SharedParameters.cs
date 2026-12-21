namespace QuickCode.Core;

public enum ParameterBindingKind
{
    Unbound,
    Instance,
    Type
}

public sealed record SharedParameterDefinition(Guid Guid, string Name)
{
    public const string TextDataType = "TEXT";
    public const string IdentityDataGroup = "Identity Data";

    public string DataType => TextDataType;
    public ParameterBindingKind Binding => ParameterBindingKind.Instance;
    public string Group => IdentityDataGroup;
}

/// <summary>One project parameter definition and its complete binding, using stable Revit category IDs.</summary>
/// <param name="Guid">The shared parameter GUID, or null for a non-shared parameter.</param>
/// <param name="Name">The parameter name in the project.</param>
/// <param name="DataType">The neutral data type, such as TEXT.</param>
/// <param name="Binding">The binding kind, including definitions that currently have no binding.</param>
/// <param name="Group">The neutral property group, such as Identity Data.</param>
/// <param name="CategoryIds">All categories bound to this definition.</param>
public sealed record ProjectParameter(
    Guid? Guid,
    string Name,
    string DataType,
    ParameterBindingKind Binding,
    string? Group,
    IReadOnlyCollection<long> CategoryIds);

[Flags]
public enum ParameterIssue
{
    None = 0,
    MissingDefinition = 1,
    NameConflict = 2,
    Renamed = 4,
    WrongDataType = 8,
    Unbound = 16,
    WrongBinding = 32,
    WrongGroup = 64,
    MissingCategories = 128,
    DuplicateGuid = 256
}

public enum ParameterAction
{
    None,
    CreateAndBind,
    BindExisting,
    ExtendBinding,
    Review
}

/// <summary>A read-only assessment. ExtendBinding requires preserving all existing categories and values.</summary>
public sealed record ParameterAssessment(
    SharedParameterDefinition Required,
    ParameterIssue Issues,
    ParameterAction Action,
    ProjectParameter? Existing,
    IReadOnlyList<ProjectParameter> NameConflicts,
    IReadOnlyList<long> TargetCategoryIds);

public static class SharedParameters
{
    // BIMTypeCode - Shared Parameters - 2022.txt, BIM7AA & BIM Stockholm.
    public static IReadOnlyList<SharedParameterDefinition> Definitions { get; } = Array.AsReadOnly(
        new SharedParameterDefinition[]
        {
            new(new Guid("8d5d6d46-5941-4a67-a6ab-68458526bfb0"), "BIMTypeCode"),
            new(new Guid("fbaedb8d-12e1-438b-bb1d-9b95c1ce0213"), "BIMTypeCode-Description"),
            new(new Guid("d6b7c152-dcbc-4c0d-b410-b8c8d5cead34"), "BIMTypeNumber"),
            new(new Guid("90152c58-6c18-44d4-9b86-cc99443abe2c"), "BIMTypeID"),
            new(new Guid("c31ffab0-b425-400a-957f-fda842767c9a"), "BIMTypeID-Description"),
            new(new Guid("215801fe-1104-46c3-a5f5-15c738582799"), "BIMTypeName")
        });

    /// <summary>Plans bindings for the selected, bindable categories without changing the project.</summary>
    public static IReadOnlyList<ParameterAssessment> Audit(
        IEnumerable<ProjectParameter> projectParameters,
        IEnumerable<long> selectedCategoryIds)
    {
        ArgumentNullException.ThrowIfNull(projectParameters);
        ArgumentNullException.ThrowIfNull(selectedCategoryIds);

        var parameters = projectParameters
            .Select(parameter => parameter with { CategoryIds = ReadOnlyCategoryIds(parameter.CategoryIds) })
            .ToArray();
        var parametersByGuid = parameters.ToLookup(parameter => parameter.Guid);
        var parametersByName = parameters.ToLookup(parameter => parameter.Name, StringComparer.OrdinalIgnoreCase);
        var categoryIds = ReadOnlyCategoryIds(selectedCategoryIds);

        return Array.AsReadOnly(Definitions.Select(required => Assess(
            required, parametersByGuid[required.Guid].ToArray(),
            parametersByName[required.Name].Where(parameter => parameter.Guid != required.Guid).ToArray(),
            categoryIds)).ToArray());
    }

    private static ParameterAssessment Assess(
        SharedParameterDefinition required,
        ProjectParameter[] matches,
        ProjectParameter[] conflicts,
        IReadOnlyList<long> selectedCategoryIds)
    {
        var issues = conflicts.Length > 0 ? ParameterIssue.NameConflict : ParameterIssue.None;
        var existing = matches.Length == 1 ? matches[0] : null;

        if (matches.Length > 1)
            issues |= ParameterIssue.DuplicateGuid;
        else if (existing is null)
            issues |= ParameterIssue.MissingDefinition;
        else
        {
            if (!string.Equals(existing.Name, required.Name, StringComparison.Ordinal))
                issues |= ParameterIssue.Renamed;
            if (!string.Equals(existing.DataType, required.DataType, StringComparison.OrdinalIgnoreCase))
                issues |= ParameterIssue.WrongDataType;

            if (existing.Binding == ParameterBindingKind.Unbound)
                issues |= ParameterIssue.Unbound;
            else
            {
                if (existing.Binding != required.Binding)
                    issues |= ParameterIssue.WrongBinding;
                if (!string.Equals(existing.Group, required.Group, StringComparison.Ordinal))
                    issues |= ParameterIssue.WrongGroup;
                if (selectedCategoryIds.Except(existing.CategoryIds).Any())
                    issues |= ParameterIssue.MissingCategories;
            }
        }

        var action = issues switch
        {
            ParameterIssue.None => ParameterAction.None,
            ParameterIssue.MissingDefinition when selectedCategoryIds.Count > 0 => ParameterAction.CreateAndBind,
            ParameterIssue.Unbound when selectedCategoryIds.Count > 0 => ParameterAction.BindExisting,
            ParameterIssue.MissingCategories => ParameterAction.ExtendBinding,
            ParameterIssue.MissingDefinition or ParameterIssue.Unbound => ParameterAction.None,
            _ => ParameterAction.Review
        };

        IReadOnlyList<long> targetCategoryIds = action switch
        {
            ParameterAction.CreateAndBind or ParameterAction.BindExisting => selectedCategoryIds,
            ParameterAction.ExtendBinding => ReadOnlyCategoryIds(existing!.CategoryIds.Concat(selectedCategoryIds)),
            _ => Array.Empty<long>()
        };

        return new(required, issues, action, existing, Array.AsReadOnly(conflicts), targetCategoryIds);
    }

    private static IReadOnlyList<long> ReadOnlyCategoryIds(IEnumerable<long> ids) =>
        Array.AsReadOnly(ids.Distinct().Order().ToArray());
}
