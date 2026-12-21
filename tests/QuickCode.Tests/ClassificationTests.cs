using QuickCode.Core;

namespace QuickCode.Tests;

public class ClassificationTests
{
    [Fact]
    public void EmptyClassificationHasEmptyFields()
    {
        var classification = new Classification();

        Assert.Equal(string.Empty, classification.Code);
        Assert.Equal(string.Empty, classification.Number);
        Assert.Equal(string.Empty, classification.CodeDescription);
        Assert.Equal(string.Empty, classification.IdDescription);
        Assert.Equal(string.Empty, classification.Id);
        Assert.Equal(string.Empty, classification.Name);
    }

    [Fact]
    public void ConstructorAndRecordCopyNormalizeNumber()
    {
        var classification = new Classification("010", "7", "Category", "Door");

        var copy = classification with { Number = "12" };

        Assert.Equal("007", classification.Number);
        Assert.Equal("010007 Door", classification.Name);
        Assert.Equal("012", copy.Number);
        Assert.Equal("010012 Door", copy.Name);
    }

    [Theory]
    [InlineData("7", "007")]
    [InlineData("70", "070")]
    [InlineData("700", "700")]
    [InlineData(" 07 ", "007")]
    public void EditingNumberPadsItAndUpdatesIdAndName(string value, string expected)
    {
        var original = new Classification("010", "003", "Category", "Door");

        var edited = original.Edit(nameof(Classification.Number), value);

        Assert.Equal(expected, edited.Number);
        Assert.Equal("010" + expected, edited.Id);
        Assert.Equal("010" + expected + " Door", edited.Name);
        Assert.Equal("003", original.Number);
        Assert.Equal("010003 Door", original.Name);
    }

    [Fact]
    public void EditingComponentFieldsUpdatesOnlyTheirDependents()
    {
        var classification = new Classification("010", "007", "Category", "Door");

        var edited = classification.Edit(nameof(Classification.Code), " 020 ")
            .Edit(nameof(Classification.CodeDescription), " Openings ")
            .Edit(nameof(Classification.IdDescription), " Interior door ");

        Assert.Equal("020", edited.Code);
        Assert.Equal("007", edited.Number);
        Assert.Equal("Openings", edited.CodeDescription);
        Assert.Equal("Interior door", edited.IdDescription);
        Assert.Equal("020007", edited.Id);
        Assert.Equal("020007 Interior door", edited.Name);
        Assert.Equal("Category", classification.CodeDescription);
        Assert.Equal("Door", classification.IdDescription);
    }

    [Fact]
    public void EditingIdUpdatesCodeAndNumberAndPreservesDescriptions()
    {
        var classification = new Classification("010", "007", "Category", "Door");

        var edited = classification.Edit(nameof(Classification.Id), " 025042 ");

        Assert.Equal("025", edited.Code);
        Assert.Equal("042", edited.Number);
        Assert.Equal("Category", edited.CodeDescription);
        Assert.Equal("Door", edited.IdDescription);
        Assert.Equal("025042", edited.Id);
        Assert.Equal("025042 Door", edited.Name);
    }

    [Theory]
    [InlineData("025042 Interior door", "025", "042", "Interior door", "025042 Interior door")]
    [InlineData("025042\tInterior door", "025", "042", "Interior door", "025042 Interior door")]
    [InlineData("025042", "025", "042", "", "025042")]
    [InlineData("Interior door", "010", "007", "Interior door", "010007 Interior door")]
    public void EditingNameUpdatesItsComponents(
        string value, string code, string number, string description, string expectedName)
    {
        var classification = new Classification("010", "007", "Category", "Door");

        var edited = classification.Edit(nameof(Classification.Name), value);

        Assert.Equal(code, edited.Code);
        Assert.Equal(number, edited.Number);
        Assert.Equal("Category", edited.CodeDescription);
        Assert.Equal(description, edited.IdDescription);
        Assert.Equal(code + number, edited.Id);
        Assert.Equal(expectedName, edited.Name);
    }

    [Fact]
    public void IdRemainsEmptyUntilCodeAndNumberAreBothPresent()
    {
        var descriptionOnly = new Classification().Edit(nameof(Classification.Name), "Door");
        var partial = descriptionOnly.Edit(nameof(Classification.Code), "020");
        var complete = partial.Edit(nameof(Classification.Number), "4");

        Assert.Equal(string.Empty, descriptionOnly.Id);
        Assert.Equal("Door", descriptionOnly.Name);
        Assert.Equal(string.Empty, partial.Id);
        Assert.Equal("Door", partial.Name);
        Assert.Equal("020004", complete.Id);
        Assert.Equal("020004 Door", complete.Name);
    }

    [Fact]
    public void ReenteringADigitLeadingNameOnAnIncompleteClassificationPreservesIt()
    {
        var classification = new Classification("010", "", "Openings", "60 min door");

        var edited = classification.Edit(nameof(Classification.Name), classification.Name);

        Assert.Equal(classification, edited);
    }

    [Fact]
    public void ClearingCombinedFieldsClearsTheirComponents()
    {
        var classification = new Classification("010", "007", "Category", "Door");

        var clearedId = classification.Edit(nameof(Classification.Id), " ");
        var clearedName = classification.Edit(nameof(Classification.Name), " ");

        Assert.Equal(new Classification("", "", "Category", "Door"), clearedId);
        Assert.Equal("Door", clearedId.Name);
        Assert.Equal(new Classification("", "", "Category"), clearedName);
        Assert.Equal(string.Empty, clearedName.Name);
    }

    [Theory]
    [InlineData(nameof(Classification.Code), "12")]
    [InlineData(nameof(Classification.Code), "1234")]
    [InlineData(nameof(Classification.Code), "1A3")]
    [InlineData(nameof(Classification.Code), "１２３")]
    [InlineData(nameof(Classification.Number), "1234")]
    [InlineData(nameof(Classification.Number), "-1")]
    [InlineData(nameof(Classification.Number), "١")]
    [InlineData(nameof(Classification.Id), "01007")]
    [InlineData(nameof(Classification.Id), "0100A7")]
    [InlineData(nameof(Classification.Id), "010007 Door")]
    [InlineData(nameof(Classification.Name), "01007 Door")]
    [InlineData(nameof(Classification.Name), "010007Door")]
    [InlineData("code", "010")]
    public void InvalidEditThrowsArgumentException(string field, string value)
    {
        var classification = new Classification("010", "007", "Category", "Door");

        Assert.Throws<ArgumentException>(() => classification.Edit(field, value));
        Assert.Equal("010007 Door", classification.Name);
    }
}
