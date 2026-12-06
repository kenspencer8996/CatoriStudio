using System.Windows;

namespace ViewDesignerUserControls.Views;

public partial class ViewDesignerView
{
    private void ShowCurveTimings_Click(object sender, RoutedEventArgs e)
    {
        _controller.RefreshCurveTimings(true);
    }
}
