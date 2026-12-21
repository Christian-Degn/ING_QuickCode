using QuickCode.Core;

namespace QuickCode.Tests;

public class SheetTests
{
    [Fact]
    public void FillDownCopiesTheNumberAcrossVisibleRowsAndUndoesAsOneAction()
    {
        var session = new EditSession<int>(i => new("573", i.ToString()));
        var rows = Sheet.FillRange(new[] { 9, 3, 5, 6, 8, 1 }, 3, r => r != 5);
        Assert.Equal(new[] { 3, 6, 8, 1 }, rows);
        session.Apply(Sheet.Fill(rows.Skip(1).Take(2), "Number", session[3].Number));
        Assert.Equal("573003", session[6].Id);
        Assert.Equal("573003", session[8].Id);
        Assert.Equal("573005", session[5].Id);
        Assert.Equal("573001", session[1].Id);
        session.Undo();
        Assert.Equal("573006", session[6].Id);
        Assert.Equal("573008", session[8].Id);
    }

    [Fact]
    public void DisjointSelectionIncludesActiveRowOnce()
    {
        var edits = Sheet.Fill(new[] { 1, 3, 3 }, "Id", "573001");
        Assert.Equal(2, edits.Length);
        var session = new EditSession<int>(_ => new());
        session.Apply(edits);
        Assert.Equal("573", session[1].Code);
        Assert.Equal("001", session[3].Number);
        Assert.Empty(session[2].Id);
    }

    [Fact]
    public void GroupingFollowsParameterOrderAndPreservesEmptyValues()
    {
        Assert.Equal("573 · Duct Accessories", Sheet.Group(["573", "Duct Accessories"]).Title);
        Assert.Equal("Duct Accessories · Uden værdi", Sheet.Group(["Duct Accessories", ""]).Title);
        Assert.NotEqual(Sheet.Group(["a · b", "c"]).Key, Sheet.Group(["a", "b · c"]).Key);
        Assert.NotEqual(Sheet.Group(["", "a"]).Key, Sheet.Group(["a", ""]).Key);
        Assert.Empty(Sheet.Group([]).Title);
    }
}
