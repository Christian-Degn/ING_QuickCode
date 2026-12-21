namespace QuickCode.Core;

public static class Sheet
{
    // Length prefixes distinguish empty fields and values that contain the display separator.
    public static (string Key, string Title) Group(IReadOnlyList<string> values) =>
        (string.Concat(values.Select(v => $"{v.Length}:{v}")),
         string.Join(" · ", values.Select(v => v.Length == 0 ? "Uden værdi" : v)));

    public static T[] FillRange<T>(IEnumerable<T> rows, T source, Func<T, bool> visible) =>
        rows.Where(visible).SkipWhile(r => !EqualityComparer<T>.Default.Equals(r, source)).ToArray();

    public static (T Row, string Field, string Value)[] Fill<T>(
        IEnumerable<T> rows, string field, string value) =>
        rows.Distinct().Select(r => (r, field, value)).ToArray();
}
