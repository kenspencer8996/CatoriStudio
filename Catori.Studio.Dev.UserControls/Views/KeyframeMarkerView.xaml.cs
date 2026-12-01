using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class KeyframeMarkerView : UserControl
{
    public static readonly DependencyProperty MarkerBrushProperty = DependencyProperty.Register(
        nameof(MarkerBrush), typeof(Brush), typeof(KeyframeMarkerView), new PropertyMetadata(Brushes.Cyan));
    public static readonly DependencyProperty MarkerNumberProperty = DependencyProperty.Register(
        nameof(MarkerNumber), typeof(int), typeof(KeyframeMarkerView), new PropertyMetadata(0));

    public Brush MarkerBrush
    {
        get => (Brush)GetValue(MarkerBrushProperty);
        set => SetValue(MarkerBrushProperty, value);
    }

    public int MarkerNumber
    {
        get => (int)GetValue(MarkerNumberProperty);
        set => SetValue(MarkerNumberProperty, value);
    }

    public KeyframeMarkerView()
    {
        InitializeComponent();
    }
}
