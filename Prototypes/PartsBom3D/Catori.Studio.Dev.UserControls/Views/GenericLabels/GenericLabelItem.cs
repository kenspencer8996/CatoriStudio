using System.Windows.Media;

namespace ViewDesignerUserControls.Views.GenericLabels;

public sealed class GenericLabelItem
{
    public string Indicator { get; init; } = string.Empty;
    public Brush Color { get; init; } = Brushes.Black;
    public string Name { get; init; } = string.Empty;
}
