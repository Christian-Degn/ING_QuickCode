using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using QuickCode.Core;

namespace QuickCode.Desktop;

public partial class MainWindow
{
    private Thumb? _grip;
    private Row[] _fillRows = [];
    private DataGridCellInfo _source;
    private int _lastRow;
    private string _statusBeforeDrag = "";

    private void FillStart(object sender, DragStartedEventArgs e)
    {
        var grip = (Thumb)sender;
        if (grip.TemplatedParent is not DataGridCell cell || cell.DataContext is not Row row ||
            EditableField(cell.Column) == null || string.IsNullOrEmpty(CellText(row, cell.Column)))
        {
            grip.CancelDrag();
            return;
        }

        _source = new DataGridCellInfo(row, cell.Column);
        _fillRows = Sheet.FillRange(GridData.Items.OfType<Row>(), row, IsVisibleRow);
        _lastRow = 0;
        _grip = grip;
        _statusBeforeDrag = Status.Text;
        GridData.SelectedCells.Clear();
        GridData.SelectedCells.Add(_source);
    }

    private void FillMove(object sender, DragDeltaEventArgs e)
    {
        if (sender != _grip) return;
        var hit = GridData.InputHitTest(Mouse.GetPosition(GridData)) as FrameworkElement;
        var end = hit?.DataContext is Row row ? Array.IndexOf(_fillRows, row) : 0;
        end = Math.Max(0, end);
        if (end == _lastRow) return;

        while (_lastRow < end)
            GridData.SelectedCells.Add(new DataGridCellInfo(_fillRows[++_lastRow], _source.Column));
        while (_lastRow > end)
            GridData.SelectedCells.Remove(new DataGridCellInfo(_fillRows[_lastRow--], _source.Column));
        Status.Text = end == 0 ? _statusBeforeDrag : $"Kopiér til {end} rækker · Slip for at udfylde · Esc annullerer";
    }

    private void FillEnd(object sender, DragCompletedEventArgs e)
    {
        if (sender != _grip) return;
        _grip = null;
        Status.Text = _statusBeforeDrag;
        if (e.Canceled)
        {
            GridData.SelectedCells.Clear();
            GridData.SelectedCells.Add(_source);
        }
        else if (_lastRow > 0 && EditableField(_source.Column) is string field)
        {
            var value = CellText(_fillRows[0], _source.Column);
            Apply(Sheet.Fill(_fillRows.Skip(1).Take(_lastRow), field, value));
        }
        _fillRows = [];
    }
}
