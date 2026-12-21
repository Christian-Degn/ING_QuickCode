using QuickCode.Core;
using Xunit;

namespace QuickCode.Tests;

public sealed class ParameterTests
{
    private static SharedParameterDefinition Definition => SharedParameters.Definitions[0];

    [Theory]
    [InlineData("BIMTypeCode", "8d5d6d46-5941-4a67-a6ab-68458526bfb0")]
    [InlineData("BIMTypeCode-Description", "fbaedb8d-12e1-438b-bb1d-9b95c1ce0213")]
    [InlineData("BIMTypeNumber", "d6b7c152-dcbc-4c0d-b410-b8c8d5cead34")]
    [InlineData("BIMTypeID", "90152c58-6c18-44d4-9b86-cc99443abe2c")]
    [InlineData("BIMTypeID-Description", "c31ffab0-b425-400a-957f-fda842767c9a")]
    [InlineData("BIMTypeName", "215801fe-1104-46c3-a5f5-15c738582799")]
    public void DefinitionMatchesSuppliedGuidAndBinding(string name, string guid)
    {
        Assert.Equal(6, SharedParameters.Definitions.Count);
        var definition = Assert.Single(SharedParameters.Definitions, definition => definition.Name == name);
        Assert.Equal(Guid.Parse(guid), definition.Guid);
        Assert.Equal("TEXT", definition.DataType);
        Assert.Equal(ParameterBindingKind.Instance, definition.Binding);
        Assert.Equal("Identity Data", definition.Group);
    }

    [Fact]
    public void MissingDefinitionsAreCreatedForSelectedCategories()
    {
        var plan = SharedParameters.Audit([], [5, -2, 5]);

        Assert.All(plan, assessment =>
        {
            Assert.Equal(ParameterIssue.MissingDefinition, assessment.Issues);
            Assert.Equal(ParameterAction.CreateAndBind, assessment.Action);
            Assert.Equal(new long[] { -2, 5 }, assessment.TargetCategoryIds);
        });
    }

    [Fact]
    public void UnboundGuidIsReusedAndEmptySelectionProducesNoBindingAction()
    {
        var existing = MatchingParameter() with { Binding = ParameterBindingKind.Unbound, Group = null, CategoryIds = [] };

        var assessment = SharedParameters.Audit([existing], [1])[0];

        Assert.Equal(ParameterIssue.Unbound, assessment.Issues);
        Assert.Equal(ParameterAction.BindExisting, assessment.Action);
        Assert.Equal(existing.Guid, assessment.Existing!.Guid);
        Assert.Equal(new long[] { 1 }, assessment.TargetCategoryIds);
        Assert.All(SharedParameters.Audit([existing], []), item => Assert.Equal(ParameterAction.None, item.Action));
    }

    [Fact]
    public void ExtensionPreservesCategoriesOutsideTheSelection()
    {
        var existing = MatchingParameter() with { CategoryIds = [1, 3] };

        var assessment = SharedParameters.Audit([existing], [1, 2])[0];

        Assert.Equal(ParameterIssue.MissingCategories, assessment.Issues);
        Assert.Equal(ParameterAction.ExtendBinding, assessment.Action);
        Assert.Equal(new long[] { 1, 2, 3 }, assessment.TargetCategoryIds);
        Assert.Equal(ParameterIssue.None, SharedParameters.Audit([existing], [1])[0].Issues);
    }

    [Fact]
    public void DetectsMultipleMismatchesOnTheOfficialGuid()
    {
        var existing = MatchingParameter() with
        {
            Name = "Renamed code",
            DataType = "INTEGER",
            Binding = ParameterBindingKind.Type,
            Group = "Other"
        };

        var assessment = SharedParameters.Audit([existing], [2])[0];

        Assert.Equal(ParameterIssue.Renamed | ParameterIssue.WrongDataType | ParameterIssue.WrongBinding |
            ParameterIssue.WrongGroup | ParameterIssue.MissingCategories, assessment.Issues);
        Assert.Equal(ParameterAction.Review, assessment.Action);
        Assert.Equal(existing.Guid, assessment.Existing!.Guid);
        Assert.Empty(assessment.TargetCategoryIds);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("30249045-fe10-4a9e-849f-74c638fca83e")]
    public void SameNameWithDifferentIdentityBlocksCreation(string? guid)
    {
        var conflict = MatchingParameter() with { Guid = guid is null ? null : Guid.Parse(guid), Name = "bimtypecode" };

        var assessment = SharedParameters.Audit([conflict], [1])[0];

        Assert.Equal(ParameterIssue.MissingDefinition | ParameterIssue.NameConflict, assessment.Issues);
        Assert.Equal(ParameterAction.Review, assessment.Action);
        Assert.Null(assessment.Existing);
        Assert.Equal(conflict.Guid, Assert.Single(assessment.NameConflicts).Guid);
    }

    [Fact]
    public void ConflictIsReportedEvenWhenOfficialGuidIsPresent()
    {
        var existing = MatchingParameter();
        var renamed = existing with { Name = "Renamed code" };
        var conflict = existing with { Guid = null };

        var assessment = SharedParameters.Audit([renamed, conflict], [1])[0];

        Assert.Equal(ParameterIssue.Renamed | ParameterIssue.NameConflict, assessment.Issues);
        Assert.Equal(ParameterAction.Review, assessment.Action);
        Assert.Equal(existing.Guid, assessment.Existing!.Guid);
        Assert.Single(assessment.NameConflicts);
    }

    [Fact]
    public void DuplicateOfficialGuidRequiresReview()
    {
        var existing = MatchingParameter();

        var assessment = SharedParameters.Audit([existing, existing], [1])[0];

        Assert.Equal(ParameterIssue.DuplicateGuid, assessment.Issues);
        Assert.Equal(ParameterAction.Review, assessment.Action);
        Assert.Null(assessment.Existing);
    }

    private static ProjectParameter MatchingParameter() => new(
        Definition.Guid, Definition.Name, Definition.DataType, Definition.Binding, Definition.Group, [1]);
}
