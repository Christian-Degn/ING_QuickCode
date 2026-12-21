using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace QuickCode.Desktop;

public partial class MainWindow
{
    private readonly List<(Parameter Field, bool Descending)> _sort = [];
    private sealed record ColumnLayout(string Field, double Width);
    private static readonly string LayoutPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ING QuickCode", "columns.json");

    private void LoadLayout()
    {
        Closed += (_, _) => SaveLayout();
        if (!File.Exists(LayoutPath)) return;
        try
        {
            var layout = JsonSerializer.Deserialize<ColumnLayout[]>(File.ReadAllText(LayoutPath));
            if (layout == null) return;
            var fields = new List<Parameter>();
            foreach (var item in layout)
            {
                if (item == null) continue;
                var field = _available.Find(p => p.Property.Name == item.Field);
                if (field == null || fields.Contains(field)) continue;
                fields.Add(field);
                if (item.Width is >= 30 and <= 4096) field.Column.Width = item.Width;
            }
            if (fields.Count > 0) SetColumns(fields, false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // An unreadable preference file must not block opening the demo.
        }
    }

    private void SaveLayout()
    {
        try
        {
            var layout = _available.Where(p => p.Column.Visibility == Visibility.Visible)
                .OrderBy(p => p.Column.DisplayIndex)
                .Select(p => new ColumnLayout(p.Property.Name, p.Column.Width.IsStar ? 0 : p.Column.ActualWidth));
            Directory.CreateDirectory(Path.GetDirectoryName(LayoutPath)!);
            File.WriteAllText(LayoutPath, JsonSerializer.Serialize(layout));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine(ex.Message);
        }
    }

    private void SetColumns(List<Parameter> selected, bool refresh = true)
    {
        if (selected.Count == 0) return;
        for (int i = 0; i < selected.Count; i++)
        {
            selected[i].Column.Visibility = Visibility.Visible;
            selected[i].Column.DisplayIndex = i;
        }
        foreach (var p in _available.Except(selected)) p.Column.Visibility = Visibility.Collapsed;
        _sort.RemoveAll(s => !selected.Contains(s.Field));
        if (refresh) Refresh();
    }

    private void HeaderMenu(object sender, MouseButtonEventArgs e)
    {
        if (sender is not DataGridColumnHeader { Column: { } column }) return;
        var keep = _available.Where(p => p.Column != column && p.Column.Visibility == Visibility.Visible)
            .OrderBy(p => p.Column.DisplayIndex).ToList();
        var menu = new ContextMenu { PlacementTarget = (UIElement)sender };
        var hide = new MenuItem { Header = "Skjul kolonne", IsEnabled = keep.Count > 0 };
        hide.Click += (_, _) => SetColumns(keep);
        menu.Items.Add(hide);
        menu.IsOpen = true;
        e.Handled = true;
    }

    private void SortGrid(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        var field = _available.Single(p => p.Column == e.Column);
        SheetView.ToggleSort(_sort, field, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
        Refresh();
    }

    public static readonly DependencyProperty SortPriorityProperty = DependencyProperty.RegisterAttached(
        "SortPriority", typeof(string), typeof(MainWindow), new PropertyMetadata(""));

    public static string GetSortPriority(DependencyObject target) => (string)target.GetValue(SortPriorityProperty);
    public static void SetSortPriority(DependencyObject target, string value) => target.SetValue(SortPriorityProperty, value);

    private void UpdateSortIndicators()
    {
        foreach (var p in _available)
        {
            var index = _sort.FindIndex(s => s.Field == p);
            SetSortPriority(p.Column, SheetView.Priority(index, _sort.Count));
            p.Column.SortDirection = index < 0 ? null : _sort[index].Descending
                ? ListSortDirection.Descending : ListSortDirection.Ascending;
        }
    }
}
