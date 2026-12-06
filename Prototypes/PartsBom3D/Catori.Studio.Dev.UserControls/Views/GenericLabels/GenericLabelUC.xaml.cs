using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ViewDesignerUserControls.Views.GenericLabels;

public partial class GenericLabelUC : UserControl
{
    public static readonly DependencyProperty IndicatorProperty = DependencyProperty.Register(
        nameof(Indicator), typeof(string), typeof(GenericLabelUC), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
        nameof(Color), typeof(Brush), typeof(GenericLabelUC), new PropertyMetadata(Brushes.Black));

    public static readonly DependencyProperty LabelNameProperty = DependencyProperty.Register(
        nameof(LabelName), typeof(string), typeof(GenericLabelUC), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ShowOnlyIndicatorProperty = DependencyProperty.Register(
        nameof(ShowOnlyIndicator), typeof(bool), typeof(GenericLabelUC), new PropertyMetadata(true));

    public GenericLabelUC()
    {
        InitializeComponent();
    }

    public string Indicator
    {
        get => (string)GetValue(IndicatorProperty);
        set => SetValue(IndicatorProperty, value);
    }

    public Brush Color
    {
        get => (Brush)GetValue(ColorProperty);
        set {
                SetValue(ColorProperty, value);
                SetBackground();
            }
    }

    private void SetBackground()
    { 
        this.Background = GetLabelBackground(((SolidColorBrush)Color).Color);
    }
    private Brush GetLabelBackground(Color color)
    {
        double brightness =
            (0.299 * color.R) +
            (0.587 * color.G) +
            (0.114 * color.B);

        return brightness > 160
            ? Brushes.Black
            : Brushes.White;
    }
    public string LabelName
    {
        get => (string)GetValue(LabelNameProperty);
        set => SetValue(LabelNameProperty, value);
    }

    // UserControl already owns FrameworkElement.Name. This alias preserves the requested API
    // while LabelName remains the bindable dependency property used by the control.
    public new string Name
    {
        get => LabelName;
        set => LabelName = value;
    }

    public bool ShowOnlyIndicator
    {
        get => (bool)GetValue(ShowOnlyIndicatorProperty);
        set => SetValue(ShowOnlyIndicatorProperty, value);
    }
}
