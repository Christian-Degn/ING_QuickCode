using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;

namespace QuickCode.Desktop;

public partial class MainWindow
{
    private sealed record Parameter(string Label, PropertyDescriptor Property, DataGridColumn Column)
    {
        public string Read(Row row) => Property.GetValue(row)?.ToString() ?? "";
    }

    private readonly List<Parameter> _available = [];
    private List<Parameter> _grouping = [];
    private List<Parameter> _draft = [];

    private void SetupGrouping()
    {
        // Use the fields supplied by this data source. Count is an aggregate.
        var properties = TypeDescriptor.GetProperties(typeof(Row));
        foreach (var column in GridData.Columns.OfType<DataGridTextColumn>())
        {
            if (column.Binding is not Binding binding ||
                properties[binding.Path.Path] is not { } property)
                continue;
            var label = property.Name switch
            {
                nameof(Row.System) => "System Abbreviation",
                nameof(Row.Category) or nameof(Row.Family) => property.Name,
                _ => column.Header.ToString()!
            };
            _available.Add(new(label, property, column));
        }
        _defaults = _available.Where(p => p.Column.Visibility == Visibility.Visible).ToList();
        LoadLayout();
        _grouping = _available.Where(p => p.Property.Name == nameof(Row.Category)).ToList();
        ShowChips();
    }

    private bool _choosingColumns;
    private List<Parameter> _defaults = [];

    private void GroupClick(object sender, RoutedEventArgs e) => OpenPicker(false);
    private void ColumnsClick(object sender, RoutedEventArgs e) => OpenPicker(true);

    private void OpenPicker(bool columns)
    {
        _choosingColumns = columns;
        GroupPopup.PlacementTarget = columns ? ChooseColumns : GroupBy;
        PickerTitle.Text = columns ? "Kolonner" : "Gruppér efter";
        PickerReset.Content = columns ? "Gendan standard" : "Ryd alle";
        GroupPopup.IsOpen = true;
    }

    private void ShowChips()
    {
        Chips.Children.Clear();
        foreach (var field in _grouping)
        {
            var chip = new Button
            {
                Content = field.Label + "   ×", Margin = new Thickness(3, 0, 3, 0),
                Padding = new Thickness(10, 4, 10, 4), BorderThickness = new Thickness(0),
                Background = System.Windows.Media.Brushes.AliceBlue, ToolTip = "Fjern gruppering"
            };
            chip.Click += (_, _) =>
            {
                _grouping.Remove(field);
                UpdateGrouping();
            };
            Chips.Children.Add(chip);
        }
    }

    private void GroupOpened(object sender, EventArgs e)
    {
        _draft = _choosingColumns
            ? _available.Where(p => p.Column.Visibility == Visibility.Visible).OrderBy(p => p.Column.DisplayIndex).ToList()
            : [.. _grouping];
        ParameterSearch.Clear();
        ShowParameters();
        ParameterSearch.Focus();
    }

    private void ParameterSearchChanged(object sender, TextChangedEventArgs e) => ShowParameters();

    private void ShowParameters()
    {
        PickerApply.IsEnabled = !_choosingColumns || _draft.Count > 0;
        Parameters.Children.Clear();
        var query = ParameterSearch.Text.Trim();
        foreach (var field in _draft.Concat(_available.Except(_draft)))
        {
            if (!_choosingColumns && field.Property.Name == nameof(Row.Count)) continue;
            if (!field.Label.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !field.Column.Header.ToString()!.Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
            var index = _draft.IndexOf(field);
            var line = new DockPanel { Height = 32, Tag = field };
            if (index >= 0)
            {
                var grip = new Thumb
                {
                    Style = (Style)FindResource("ParameterGripStyle"),
                    ToolTip = "Træk op eller ned", Margin = new Thickness(0, 0, 8, 0)
                };
                grip.DragCompleted += (_, args) =>
                {
                    if (args.Canceled) return;
                    var point = Mouse.GetPosition(Parameters);
                    var target = Parameters.Children.OfType<DockPanel>()
                        .FirstOrDefault(panel => panel.RenderSize.Height > 0 &&
                            new Rect(panel.TranslatePoint(new Point(), Parameters), panel.RenderSize).Contains(point));
                    if (target?.Tag is not Parameter other || !_draft.Contains(other) || other == field)
                        return;
                    var destination = _draft.IndexOf(other);
                    _draft.Remove(field);
                    _draft.Insert(destination, field);
                    ShowParameters();
                };
                line.Children.Add(grip);
            }
            var check = new CheckBox
            {
                Content = index < 0 ? field.Label : $"{index + 1}.  {field.Label}",
                VerticalAlignment = VerticalAlignment.Center, IsChecked = index >= 0
            };
            check.Click += (_, _) =>
            {
                if (check.IsChecked == true) _draft.Add(field);
                else _draft.Remove(field);
                ShowParameters();
            };
            line.Children.Add(check);
            Parameters.Children.Add(line);
        }
        if (Parameters.Children.Count == 0)
            Parameters.Children.Add(new TextBlock { Text = "Ingen parametre fundet" });
    }

    private void ClearGrouping(object sender, RoutedEventArgs e)
    {
        _draft = _choosingColumns ? [.. _defaults] : [];
        ShowParameters();
    }

    private void ApplyGrouping(object sender, RoutedEventArgs e)
    {
        if (!PickerApply.IsEnabled) return;
        GroupPopup.IsOpen = false;
        if (_choosingColumns)
        {
            SetColumns(_draft);
            return;
        }
        _grouping = [.. _draft];
        UpdateGrouping();
    }

    private void UpdateGrouping()
    {
        _groups.Clear();
        _expanded = true;
        UpdateFoldButton();
        CollapseGroups.IsEnabled = _grouping.Count != 0;
        ShowChips();
        Refresh();
    }

    private void GroupKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) GroupPopup.IsOpen = false;
        else if (e.Key == Key.Enter) ApplyGrouping(sender, e);
        else return;
        e.Handled = true;
    }
}
