using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Controls;
using CommunityDesigner.Models;
using CommunityDesigner.Services;
using CommunityDesigner.Views;
namespace CommunityDesigner.Controllers;
public sealed class StreetSpacingEditorController
{
    private readonly StreetSpacingEditor view;
    public ObservableCollection<CommunityStreetPosition> Rows { get; } = new();
    public ObservableCollection<CommunityStreetPosition> Columns { get; } = new();
    public StreetSpacingEditorController(StreetSpacingEditor view)
    {
        this.view = view;
        view.RowPositionsGrid.ItemsSource = Rows;
        view.ColumnPositionsGrid.ItemsSource = Columns;
        SetPositions(new[] { -240d, 240d }, new[] { -240d, 240d });
        UpdateMode();
    }
    public void UpdateMode()
    {
        bool even = view.EvenStreetSpacingRadio.IsChecked == true;
        view.EvenStreetSpacingFields.IsEnabled = even;
        view.SpecificStreetPositionFields.IsEnabled = !even;
        view.EvenStreetSpacingFields.Visibility = even ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        view.SpecificStreetPositionFields.Visibility = even ? System.Windows.Visibility.Collapsed : System.Windows.Visibility.Visible;
    }
    public void SetPositions(IReadOnlyList<double> rows, IReadOnlyList<double> columns)
    {
        Rows.Clear();
        Columns.Clear();
        foreach (double value in rows)
        {
            Rows.Add(new CommunityStreetPosition { Number = Rows.Count + 1, Position = value });
        }
        foreach (double value in columns)
        {
            Columns.Add(new CommunityStreetPosition { Number = Columns.Count + 1, Position = value });
        }
        view.RowCenterInput.Text = (rows.Count == 0 ? 0 : (rows[0] + rows[^1]) / 2).ToString("R", CultureInfo.InvariantCulture);
        view.ColumnCenterInput.Text = (columns.Count == 0 ? 0 : (columns[0] + columns[^1]) / 2).ToString("R", CultureInfo.InvariantCulture);
        if (rows.Count > 1)
        {
            view.RowGapInput.Text = ((rows[^1] - rows[0]) / (rows.Count - 1)).ToString("R", CultureInfo.InvariantCulture);
        }
        if (columns.Count > 1)
        {
            view.ColumnGapInput.Text = ((columns[^1] - columns[0]) / (columns.Count - 1)).ToString("R", CultureInfo.InvariantCulture);
        }
    }
    public void Resize(int rowCount, int columnCount)
    {
        ResizeAxis(Rows, rowCount);
        ResizeAxis(Columns, columnCount);
    }
    private static void ResizeAxis(ObservableCollection<CommunityStreetPosition> positions, int count)
    {
        while (positions.Count > count)
        {
            positions.RemoveAt(positions.Count - 1);
        }
        while (positions.Count < count)
        {
            positions.Add(new CommunityStreetPosition { Number = positions.Count + 1, Position = positions.Count == 0 ? 0 : positions[^1].Position + 480 });
        }
    }
    public CommunityStreetSpacing Read(int rowCount, int columnCount)
    {
        Resize(rowCount, columnCount);
        bool even = view.EvenStreetSpacingRadio.IsChecked == true;
        foreach (var grid in even ? Array.Empty<DataGrid>() : new[] { view.RowPositionsGrid, view.ColumnPositionsGrid })
        {
            if (!grid.CommitEdit(DataGridEditingUnit.Cell, true) || !grid.CommitEdit(DataGridEditingUnit.Row, true))
            {
                throw new ArgumentException("Enter valid numeric street positions before applying.");
            }
        }
        var spacing = new CommunityStreetSpacing(even, even ? Number(view.RowGapInput.Text) : 480, even ? Number(view.ColumnGapInput.Text) : 480, even ? Number(view.RowCenterInput.Text) : 0, even ? Number(view.ColumnCenterInput.Text) : 0, even ? "" : CommunityStreetPositions.Encode(Rows.Select(r => r.Position)), even ? "" : CommunityStreetPositions.Encode(Columns.Select(c => c.Position)));
        _ = CommunityStreetPositions.Rows(spacing, rowCount);
        _ = CommunityStreetPositions.Columns(spacing, columnCount);
        return spacing;
    }
    private static double Number(string text)
    {
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? value : throw new ArgumentException("Enter numeric spacing and center values in feet.");
    }
}
