namespace QuickCode.Desktop;

internal enum RowFilter { All, Missing, Changed, Unknown }

internal static class SheetView
{
    internal static bool Matches(Row row, RowFilter filter) => filter switch
    {
        RowFilter.Missing => row.IsMissing,
        RowFilter.Changed => row.IsChanged,
        RowFilter.Unknown => row.UnknownCode,
        _ => true
    };

    internal static string Priority(int index, int count) =>
        index >= 0 && count > 1 ? $" {index + 1}" : "";

    internal static void ToggleSort<T>(List<(T Field, bool Descending)> sort, T field, bool additive)
    {
        if (!additive && sort.Count > 1) sort.Clear();
        var index = sort.FindIndex(s => EqualityComparer<T>.Default.Equals(s.Field, field));
        if (index < 0)
        {
            if (!additive) sort.Clear();
            sort.Add((field, false));
        }
        else if (sort[index].Descending) sort.RemoveAt(index);
        else sort[index] = (field, true);
    }

    internal static List<Row> Sort(IEnumerable<Row> source,
        IEnumerable<(Func<Row, object?> Value, bool Descending)> sort)
    {
        var ordered = source.OrderBy(r => r.Group.Title);
        foreach (var (value, descending) in sort)
            ordered = descending ? ordered.ThenByDescending(value) : ordered.ThenBy(value);
        return ordered.ThenBy(r => r.IsMissing).ThenBy(r => r.Id).ThenBy(r => r.Family)
            .ThenBy(r => r.Type).ThenBy(r => r.System).ToList();
    }
}
