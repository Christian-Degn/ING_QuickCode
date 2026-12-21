using QuickCode.Desktop;

namespace QuickCode.Tests;

public class SheetViewTests
{
    [Fact]
    public void SortIndicatorsFollowShiftClickOrderAndRenumberAfterRemoval()
    {
        var sort = new List<(string Field, bool Descending)>();
        string Priority(string field) => SheetView.Priority(sort.FindIndex(s => s.Field == field), sort.Count);
        SheetView.ToggleSort(sort, "Code", false);
        Assert.Empty(Priority("Code"));
        SheetView.ToggleSort(sort, "Type", true);
        SheetView.ToggleSort(sort, "Count", true);
        Assert.Equal(" 3", Priority("Count"));
        Assert.Empty(Priority("Family"));
        SheetView.ToggleSort(sort, "Type", true);
        Assert.Equal(("Type", true), sort[1]);
        SheetView.ToggleSort(sort, "Type", true);
        Assert.Empty(Priority("Type"));
        Assert.Equal(" 1", Priority("Code"));
        Assert.Equal(" 2", Priority("Count"));
        SheetView.ToggleSort(sort, "Family", false);
        Assert.Equal(("Family", false), Assert.Single(sort));
        Assert.Empty(Priority("Family"));
        SheetView.ToggleSort(sort, "Family", false);
        Assert.True(sort[0].Descending);
        SheetView.ToggleSort(sort, "Family", false);
        Assert.Empty(sort);
    }

    [Fact]
    public void SortKeepsGroupsTogetherAndUsesNumbersThenSecondaryKey()
    {
        var a = new RowGroup("A", true);
        var b = new RowGroup("B", true);
        var rows = new Row[]
        {
            new("B", "Y", "1", "", 15, new()) { Group = b },
            new("A", "X", "2", "", 2, new()) { Group = a },
            new("A", "X", "3", "", 12, new()) { Group = a },
            new("A", "X", "1", "", 2, new()) { Group = a }
        };
        var sorted = SheetView.Sort(rows, [(r => r.Count, true), (r => r.Type, false)]);
        Assert.Equal(new[] { rows[2], rows[3], rows[1], rows[0] }, sorted);
    }

    [Fact]
    public void StatusFiltersDistinguishUnknownFromMissingAndTrackChanges()
    {
        var row = Row.Demo().First(r => r.IsMissing);
        Assert.True(SheetView.Matches(row, RowFilter.Missing));
        Assert.False(SheetView.Matches(row, RowFilter.Unknown));
        row.Current = row.Current.Edit("Id", "999001");
        Assert.True(SheetView.Matches(row, RowFilter.Unknown));
        Assert.True(SheetView.Matches(row, RowFilter.Changed));
        Assert.False(SheetView.Matches(row, RowFilter.Missing));
        row.Current = row.Current.Edit("Code", "573");
        Assert.False(SheetView.Matches(row, RowFilter.Unknown));
        Assert.True(row.Matches("Kanal tilbehør"));
    }
}
