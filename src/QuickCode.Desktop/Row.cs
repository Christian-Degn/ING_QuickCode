using QuickCode.Core;

namespace QuickCode.Desktop;

internal sealed class Row(string category, string family, string type, string system,
    int count, Classification original)
{
    public string Category => category;
    public string Family => family;
    public string Type => type;
    public string System => system;
    public int Count => count;
    public Classification Original { get; } = original;
    public Classification Current { get; set; } = original;
    public string Code => Current.Code;
    public string Number => Current.Number;
    public string CodeDescription => Current.CodeDescription;
    public string IdDescription => Current.IdDescription;
    public string Id => Current.Id;
    public string Name => Current.Name;
    public bool UnknownCode => Current.UnknownCode;
    public string SystemClassification => System switch { "VI" => "Supply Air", "VU" => "Exhaust Air", _ => "" };
    public string TypeMark => $"{Family} · {Type}";
    public string Level => Category == "Structural Framing" ? "Tag" : "Stue";
    public bool IsMissing => Id.Length == 0;
    public bool IsChanged => Current != Original;
    public bool IsGrey { get; set; }
    public RowGroup Group { get; set; } = null!;

    public bool Matches(string query) =>
        string.Join(" ", Category, Family, Type, System, Level, TypeMark, SystemClassification, Code, Number, CodeDescription, Name)
            .Contains(query, StringComparison.OrdinalIgnoreCase);

    public static IEnumerable<Row> Demo()
    {
        foreach (var (system, number) in new[] { ("VI", "001"), ("VU", "002") })
        {
            foreach (var (size, count) in new[] { (125, 4), (160, 12), (200, 8), (250, 1) })
            {
                yield return new("Duct Accessories", "EKOS-I", $"EKOS-I-{size}", system, count,
                    new("573", number, $"Indreguleringsspjæld, {system}"));
                yield return new("Duct Accessories", "SLU50-900", $"SLU {size} 900 50", system, count,
                    new("573", system == "VI" ? "301" : "302", $"Lyddæmper, {system}"));
            }
        }
        foreach (var size in new[] { 125, 160, 200 })
            yield return new("Duct Accessories", "VRU", $"VRU-{size}-MF", "VI", 4, new());
        yield return new("Duct Accessories", "Brandspjæld", "EI 60 Ø200", "VU", 7, new());
        yield return new("Duct Insulations", "Isolering", "50 mm", "VI", 15, new());
        yield return new("Structural Framing", "IPE", "IPE 240", "", 13,
            new("253", "001", "Tagbjælke"));
        yield return new("Structural Framing", "HEB", "HEB 200", "", 8, new());
        yield return new("Windows", "Facade", "1200 × 1500", "", 22, new());
    }
}

internal sealed class RowGroup(string title, bool expanded) : System.ComponentModel.INotifyPropertyChanged
{
    public string Title => title;
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    public bool Expanded
    {
        get => expanded;
        set
        {
            if (expanded == value) return;
            expanded = value;
            PropertyChanged?.Invoke(this, new(nameof(Expanded)));
        }
    }
}
