namespace QuickCode.Core;

/// <summary>Stages a full paste or fill before publishing any changes.</summary>
public sealed class EditSession<TKey> where TKey : notnull
{
    private readonly Dictionary<TKey, Classification> _changes = new();
    private readonly Stack<Dictionary<TKey, Classification>> _undo = new();
    private readonly Func<TKey, Classification> _original;

    public EditSession(Func<TKey, Classification> original) => _original = original;

    public Classification this[TKey key] =>
        _changes.TryGetValue(key, out var value) ? value : _original(key);

    public void Apply(IEnumerable<(TKey Row, string Field, string Value)> edits)
    {
        var pending = new Dictionary<TKey, Classification>();
        foreach (var (row, field, value) in edits)
        {
            var current = pending.TryGetValue(row, out var staged) ? staged : this[row];
            pending[row] = current.Edit(field, value);
        }

        var before = pending.Keys.Where(k => this[k] != pending[k])
            .ToDictionary(k => k, k => this[k]);
        if (before.Count == 0) return;
        _undo.Push(before);
        foreach (var key in before.Keys) Set(key, pending[key]);
    }

    private void Set(TKey key, Classification value)
    {
        if (value == _original(key)) _changes.Remove(key);
        else _changes[key] = value;
    }

    public void Undo()
    {
        if (_undo.TryPop(out var previous))
            foreach (var (key, value) in previous) Set(key, value);
    }

    public void Reset()
    {
        _changes.Clear();
        _undo.Clear();
    }
}
