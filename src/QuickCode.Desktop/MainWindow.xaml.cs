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
    private readonly Dictionary<string, RowGroup> _groups = new();
    private static bool IsVisibleRow(Row row) => row.Group.Expanded;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
        SetupGrouping();
        SetupEditing();
        Refresh();
    }

    private void Refresh()
    {
        var query = Search.Text.Trim();
        foreach (var row in _rows)
        {
            row.Current = _session[row];
            var values = _grouping.Select(field => field.Read(row)).ToArray();
            var (key, title) = Sheet.Group(values);
            if (!_groups.TryGetValue(key, out var group))
                _groups[key] = group = new RowGroup(title, _expanded);
            row.Group = group;
        }
        var matches = _rows.Where(r => r.Matches(query)).ToList();
        AllRows.Content = $"Alle  {matches.Count}";
        Missing.Content = $"Mangler kode  {matches.Count(r => r.IsMissing)}";
        Changed.Content = $"Ændret  {matches.Count(r => r.IsChanged)}";
        Unknown.Content = $"Ukendt kode  {matches.Count(r => r.UnknownCode)}";
        var filter = Missing.IsChecked == true ? RowFilter.Missing :
                     Changed.IsChecked == true ? RowFilter.Changed :
                     Unknown.IsChecked == true ? RowFilter.Unknown : RowFilter.All;
        var rows = SheetView.Sort(matches.Where(r => SheetView.Matches(r, filter)),
            _sort.Select(s => (new Func<Row, object?>(s.Field.Property.GetValue), s.Descending)));

        Row? previous = null;
        foreach (var row in rows)
        {
            row.IsGrey = previous != null && previous.Group == row.Group &&
                         (previous.IsGrey ^ (previous.Id != row.Id));
            previous = row;
        }
        var view = new ListCollectionView(rows);
        if (_grouping.Count > 0)
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        GridData.ItemsSource = view;
        UpdateSortIndicators();
        Totals.Text = $"{rows.Count} rækker · {rows.Sum(r => r.Count)} objekter";
        var changes = _rows.Where(r => r.IsChanged).ToList();
        Status.Text = "Demo · Ingen skrivning til Revit     " +
                      $"Ændret i alt: {changes.Count} rækker · {changes.Sum(r => r.Count)} objekter";
    }

    private void SearchChanged(object sender, TextChangedEventArgs e)
    {
        SearchHint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (IsLoaded) Refresh();
    }

    private void FilterChanged(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) Refresh();
    }

    private void CollapseClick(object sender, RoutedEventArgs e)
    {
        _expanded = !_expanded;
        foreach (var group in _groups.Values) group.Expanded = _expanded;
        UpdateFoldButton();
    }

    private void UpdateFoldButton()
    {
        FoldLabel.Text = _expanded ? "Fold alle sammen" : "Fold alle ud";
        FoldIcon.RenderTransform = new System.Windows.Media.RotateTransform(_expanded ? 0 : 180);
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
                "Vil du kassere alle ændringer i demoen?", "ING QuickCode",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        _session.Reset();
        Refresh();
    }
}
