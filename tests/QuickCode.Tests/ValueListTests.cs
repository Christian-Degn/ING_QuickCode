using QuickCode.Core;

namespace QuickCode.Tests;

public class ValueListTests
{
    [Fact]
    public void EmbeddedDanishListIncludesLeadingZerosAndAllThreeDigitCodes()
    {
        Assert.Equal(330, Enumerable.Range(0, 1000).Count(i => !new Classification(i.ToString("D3")).UnknownCode));
        Assert.Equal("FRI", new Classification("011").CodeDescription);
    }

    [Fact]
    public void DescriptionTracksAllInputsAndCannotBeOverwritten()
    {
        var item = new Classification().Edit("Code", "573");
        Assert.Equal("Kanal tilbehør", item.CodeDescription);
        Assert.Throws<ArgumentException>(() => item.Edit("CodeDescription", "Forkert"));
        item = item.Edit("Id", "253001");
        Assert.Equal("Stålbjælker", item.CodeDescription);
        item = item.Edit("Name", "999001 Prøve");
        Assert.True(item.UnknownCode);
        Assert.Empty(item.CodeDescription);
        Assert.Equal("Prøve", item.IdDescription);
        Assert.False(item.Edit("Code", "").UnknownCode);
    }
}
