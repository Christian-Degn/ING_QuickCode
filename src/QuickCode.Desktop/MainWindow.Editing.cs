using QuickCode.Core;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace QuickCode.Desktop;

public partial class MainWindow
{
    private bool _fillOnCommit;

    private void SetupEditing()
    {
        GridData.CellEditEnding += GridCellEditEnding;
        GridData.PreviewKeyDown += GridPreviewKeyDown;
    }

    private void GridCellEditEnding(object? sender, DataGridCellEditEndingEventArgs e)
    {
        if (e.EditAction != DataGridEditAction.Commit ||
            e.Row.Item is not Row row ||
            e.EditingElement is not TextBox editor ||
            EditableField(e.Column) is not string field)
        {
            return;
        }

        var value = editor.Text;
        var edits = _fillOnCommit
            ? FillEdits(new DataGridCellInfo(row, e.Column), field, value)
            : [(row, field, value)];

        // The one-time binding leaves the model untouched. Apply schedules the view refresh.
        Apply(edits);
    }

    private void GridPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _grip != null)
        {
            _grip.CancelDrag();
            e.Handled = true;
            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.None && e.Key == Key.Enter &&
            e.OriginalSource is TextBox && GridData.SelectedCells.Count > 1)
        {
            e.Handled = true;
            FillSelectedCells(true);
            return;
        }

        if (Keyboard.Modifiers != ModifierKeys.Control)
            return;

        var editing = e.OriginalSource is TextBox;
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            FillSelectedCells(editing);
        }
        else if (!editing)
        {
            switch (e.Key)
            {
                case Key.C:
                    e.Handled = true;
                    RunClipboardAction(CopyCells);
                    break;
                case Key.V:
                    e.Handled = true;
                    RunClipboardAction(PasteCells);
                    break;
                case Key.Z:
                    e.Handled = true;
                    UndoClick(sender, e);
                    break;
            }
        }
    }

    private void FillSelectedCells(bool editing)
    {
        var cell = GridData.CurrentCell;
        if (!cell.IsValid || cell.Item is not Row row || EditableField(cell.Column) is not string field)
            return;

        if (editing)
        {
            _fillOnCommit = true;
            try
            {
                GridData.CommitEdit(DataGridEditingUnit.Row, true);
            }
            finally
            {
                _fillOnCommit = false;
            }
        }
        else
        {
            Apply(FillEdits(cell, field, CellText(row, cell.Column)));
        }
    }

    private (Row Row, string Field, string Value)[] FillEdits(
        DataGridCellInfo cell, string field, string value)
    {
        var rows = GridData.SelectedCells
            .Append(cell)
            .Where(selected => selected.Item is Row row && IsVisibleRow(row) &&
                               EditableField(selected.Column) == field)
            .Select(selected => (Row)selected.Item);
        return Sheet.Fill(rows, field, value);
    }

    private void CopyCells()
    {
        var (rows, columns, selected) = GetGridSelection();
        if (selected.Count == 0)
            return;

        var firstRow = selected.Min(cell => cell.RowIndex);
        var lastRow = selected.Max(cell => cell.RowIndex);
        var firstColumn = selected.Min(cell => cell.ColumnIndex);
        var lastColumn = selected.Max(cell => cell.ColumnIndex);
        var text = new StringBuilder();
        for (var rowIndex = firstRow; rowIndex <= lastRow; rowIndex++)
        {
            if (rowIndex > firstRow)
                text.Append("\r\n");

            for (var columnIndex = firstColumn; columnIndex <= lastColumn; columnIndex++)
            {
                if (columnIndex > firstColumn)
                    text.Append('\t');

                if (selected.Contains((rowIndex, columnIndex)))
                    text.Append(QuoteClipboardCell(CellText(rows[rowIndex], columns[columnIndex])));
            }
        }

        Clipboard.SetText(text.ToString(), TextDataFormat.UnicodeText);
    }

    private void PasteCells()
    {
        var (rows, columns, selected) = GetGridSelection();
        if (selected.Count == 0 || !Clipboard.ContainsText())
            return;

        var values = ParseClipboardCells(Clipboard.GetText());
        var edits = new List<(Row Row, string Field, string Value)>();
        if (values.Count == 1 && values[0].Count == 1)
        {
            foreach (var (rowIndex, columnIndex) in selected.OrderBy(cell => cell.RowIndex)
                         .ThenBy(cell => cell.ColumnIndex))
            {
                if (EditableField(columns[columnIndex]) is string field)
                    edits.Add((rows[rowIndex], field, values[0][0]));
            }
        }
        else
        {
            var firstRow = selected.Min(cell => cell.RowIndex);
            var firstColumn = selected.Min(cell => cell.ColumnIndex);
            if (values.Count > rows.Length - firstRow ||
                values.Any(row => row.Count > columns.Length - firstColumn))
            {
                Status.Text = "Udklipsholderens indhold kan ikke være i tabellen fra den valgte celle.";
                return;
            }

            for (var rowOffset = 0; rowOffset < values.Count; rowOffset++)
            {
                var row = rows[firstRow + rowOffset];
                var rowEdits = new List<(Row Row, string Field, string Value)>();
                for (var columnOffset = 0; columnOffset < values[rowOffset].Count; columnOffset++)
                {
                    if (EditableField(columns[firstColumn + columnOffset]) is string field)
                        rowEdits.Add((row, field, values[rowOffset][columnOffset]));
                }

                // Preserve explicit components when a copied range also includes derived columns.
                var fields = rowEdits.Select(edit => edit.Field).ToHashSet();
                var hasIdParts = fields.Contains(nameof(Row.Code)) && fields.Contains(nameof(Row.Number));
                var hasNameParts = (hasIdParts || fields.Contains(nameof(Row.Id))) &&
                                   fields.Contains(nameof(Row.IdDescription));
                edits.AddRange(rowEdits
                    .Where(edit => !(hasIdParts && edit.Field == nameof(Row.Id)) &&
                                   !(hasNameParts && edit.Field == nameof(Row.Name)))
                    .OrderBy(edit => edit.Field switch
                    {
                        nameof(Row.Name) => 0,
                        nameof(Row.Id) => 1,
                        _ => 2
                    }));
            }
        }

        if (edits.Count == 0)
            Status.Text = "Indsætningsområdet har ingen redigerbare celler.";
        else
            Apply(edits);
    }

    private (Row[] Rows, DataGridColumn[] Columns, HashSet<(int RowIndex, int ColumnIndex)> Selected)
        GetGridSelection()
    {
        var rows = GridData.Items.OfType<Row>().Where(IsVisibleRow).ToArray();
        var columns = GridData.Columns.Where(column => column.Visibility == Visibility.Visible)
            .OrderBy(column => column.DisplayIndex)
            .ToArray();
        var rowIndexes = new Dictionary<Row, int>(ReferenceEqualityComparer.Instance);
        for (var index = 0; index < rows.Length; index++)
            rowIndexes.Add(rows[index], index);

        var columnIndexes = columns.Select((column, index) => (column, index))
            .ToDictionary(item => item.column, item => item.index);
        var selection = GridData.SelectedCells.Count > 0
            ? GridData.SelectedCells
            : [GridData.CurrentCell];
        var selected = new HashSet<(int RowIndex, int ColumnIndex)>();
        foreach (var cell in selection)
        {
            if (cell.IsValid && cell.Item is Row row &&
                rowIndexes.TryGetValue(row, out var rowIndex) &&
                columnIndexes.TryGetValue(cell.Column, out var columnIndex))
            {
                selected.Add((rowIndex, columnIndex));
            }
        }

        return (rows, columns, selected);
    }

    private static string? EditableField(DataGridColumn column)
    {
        if (column.IsReadOnly || column is not DataGridTextColumn { Binding: Binding binding })
            return null;

        var field = binding.Path?.Path;
        return field is nameof(Row.Code) or nameof(Row.Number) or
            nameof(Row.IdDescription) or nameof(Row.Id) or nameof(Row.Name)
            ? field
            : null;
    }

    private static string CellText(Row row, DataGridColumn column)
        => column.OnCopyingCellClipboardContent(row)?.ToString() ?? string.Empty;

    private void RunClipboardAction(Action action)
    {
        try
        {
            action();
        }
        catch (ExternalException)
        {
            Status.Text = "Udklipsholderen er ikke tilgængelig. Prøv igen.";
        }
        catch (FormatException error)
        {
            Status.Text = error.Message;
        }
    }

    private static string QuoteClipboardCell(string value)
    {
        return value.Length == 0 || value.Contains('\t') || value.Contains('\r') ||
               value.Contains('\n') || value.Contains('"')
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }

    private static List<List<string>> ParseClipboardCells(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var value = new StringBuilder();
        var quoted = false;
        var atStartOfCell = true;
        var endedWithRowBreak = false;

        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            endedWithRowBreak = false;
            if (quoted)
            {
                if (character != '"')
                    value.Append(character);
                else if (index + 1 < text.Length && text[index + 1] == '"')
                {
                    value.Append('"');
                    index++;
                }
                else
                    quoted = false;
            }
            else if (atStartOfCell && character == '"')
            {
                quoted = true;
                atStartOfCell = false;
            }
            else if (character is '\t' or '\r' or '\n')
            {
                row.Add(value.ToString());
                value.Clear();
                atStartOfCell = true;
                if (character != '\t')
                {
                    if (character == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                        index++;
                    rows.Add(row);
                    row = [];
                    endedWithRowBreak = true;
                }
            }
            else
            {
                value.Append(character);
                atStartOfCell = false;
            }
        }

        if (quoted)
            throw new FormatException("Udklipsholderen indeholder en celle med et uafsluttet anførselstegn.");

        if (!endedWithRowBreak)
        {
            row.Add(value.ToString());
            rows.Add(row);
        }

        return rows;
    }
}
