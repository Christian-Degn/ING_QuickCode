using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using QuickCode.Core;

namespace QuickCode.Desktop;

public partial class MainWindow : Window
{
    private readonly List<Row> _rows = Row.Demo().ToList();
    private readonly EditSession<Row> _session = new(row => row.Original);
    private bool _expanded = true;
    private readonly Dictionary<(int, string), RowGroup> _groups = new();
    private static bool IsVisibleRow(Row row) => row.Group.Expanded;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
        SetupEditing();
        Refresh();
    }

    private void Refresh()
    {
        var query = Search.Text.Trim();
        foreach (var row in _rows)
        {
            row.Current = _session[row];
            var title = GroupBy.SelectedIndex switch
            {
                1 => row.Family,
                2 => $"{(row.Code == "" ? "Uden kode" : row.Code)} · {row.Category}",
                3 => row.IsMissing ? "Uden ID" : row.Id,
                _ => row.Category
            };
            var key = (GroupBy.SelectedIndex, title);
            if (!_groups.TryGetValue(key, out var group))
                _groups[key] = group = new RowGroup(title, _expanded);
            row.Group = group;
        }
        var rows = _rows.Where(r => r.Matches(query) && (Filter.SelectedIndex switch
            {
                1 => r.IsMissing,
                2 => r.IsChanged,
                _ => true
            }))
            .OrderBy(r => r.Group.Title).ThenBy(r => r.IsMissing).ThenBy(r => r.Id)
            .ThenBy(r => r.Family).ThenBy(r => r.Type).ThenBy(r => r.System).ToList();

        Row? previous = null;
        foreach (var row in rows)
        {
            row.IsGrey = previous != null && previous.Group == row.Group &&
                         (previous.IsGrey ^ (previous.Id != row.Id));
            previous = row;
        }
        var view = new ListCollectionView(rows);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        GridData.ItemsSource = view;
        var changes = _rows.Where(r => r.IsChanged).ToList();
        Status.Text = $"{rows.Count} rækker · {rows.Sum(r => r.Count)} objekter vist     " +
                      $"Ændret i alt: {changes.Count} rækker · {changes.Sum(r => r.Count)} objekter";
    }

    private void SearchChanged(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded) Refresh();
    }

    private void OptionsChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded) Refresh();
    }

    private void CollapseClick(object sender, RoutedEventArgs e)
    {
        _expanded = !_expanded;
        foreach (var group in _groups.Values) group.Expanded = _expanded;
        if (sender is Button button) button.Content = _expanded ? "Fold alle sammen" : "Fold alle ud";
    }

    private void Apply(IEnumerable<(Row Row, string Field, string Value)> edits)
    {
        try
        {
            _session.Apply(edits);
            // Wait until WPF has committed the cell and advanced the keyboard focus.
            Dispatcher.InvokeAsync(RefreshAfterEdit, System.Windows.Threading.DispatcherPriority.Background);
        }
        catch (ArgumentException)
        {
            Status.Text = "Ingen ændringer. Brug 3 cifre til kode, 1–3 til løbenummer og 6 til ID.";
        }
    }

    private void RefreshAfterEdit()
    {
        var cell = GridData.CurrentCell;
        Refresh();
        if (cell.IsValid && cell.Item is Row row && IsVisibleRow(row) && GridData.Items.Contains(cell.Item))
        {
            GridData.CurrentCell = cell;
            GridData.ScrollIntoView(cell.Item, cell.Column);
        }
    }

    private void UndoClick(object sender, RoutedEventArgs e)
    {
        _session.Undo();
        RefreshAfterEdit();
    }

    private void ResetClick(object sender, RoutedEventArgs e)
    {
        if (!_rows.Any(r => r.IsChanged) || MessageBox.Show(this,
                "Vil du kassere alle ændringer i demoen?", "QuickCode",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        _session.Reset();
        Refresh();
    }
}
