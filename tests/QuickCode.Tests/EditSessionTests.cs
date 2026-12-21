using QuickCode.Core;
using Xunit;

namespace QuickCode.Tests;

public class EditSessionTests
{
    [Fact]
    public void InvalidCellRejectsWholePasteWithoutChangingUndoHistory()
    {
        var session = new EditSession<int>(_ => new());
        session.Apply([(1, "Code", "573"), (1, "Number", "1")]);
        Assert.ThrowsAny<ArgumentException>(() =>
            session.Apply([(1, "Number", "301"), (2, "Code", "abc")]));
        Assert.Equal("573001", session[1].Id);
        Assert.Equal(new Classification(), session[2]);
        session.Undo();
        Assert.Equal(new Classification(), session[1]);
    }

    [Fact]
    public void UndoRestoresDifferentOriginalValuesAfterMassEdit()
    {
        var session = new EditSession<int>(i => new("573", i.ToString("D3")));
        session.Apply(Enumerable.Range(1, 999).Select(i => (i, "Id", "573301")));
        Assert.All(Enumerable.Range(1, 999), i => Assert.Equal("573301", session[i].Id));
        session.Undo();
        Assert.All(Enumerable.Range(1, 999), i => Assert.Equal($"573{i:D3}", session[i].Id));
    }
}
