using System.Windows;
using System.Windows.Controls.Primitives;

namespace ViewDesignerUserControls.Views;

public partial class ViewDesignerView
{
    private bool _pathRailPositioned;

    private void ShowPathPanel_Click(object sender, RoutedEventArgs e)
    {
        RefreshPathRail();
    }

    private void HidePathRail_Click(object sender, RoutedEventArgs e)
    {
        ShowPathPanelCheckBox.IsChecked = false;
        PathRail.Visibility = Visibility.Collapsed;
    }

    private void PathRailDragStarted(object sender, DragStartedEventArgs e)
    {
        Point origin = PathRail.TranslatePoint(new Point(), DesignerWorkspace);
        PathRail.HorizontalAlignment = HorizontalAlignment.Left;
        PathRail.VerticalAlignment = VerticalAlignment.Top;
        PathRail.Margin = new Thickness(origin.X, origin.Y, 0, 0);
        _pathRailPositioned = true;
        e.Handled = true;
    }

    private void PathRailDragDelta(object sender, DragDeltaEventArgs e)
    {
        PositionPathRail(PathRail.Margin.Left + e.HorizontalChange, PathRail.Margin.Top + e.VerticalChange);
        e.Handled = true;
    }

    private void PositionPathRail(double left, double top)
    {
        double maxLeft = Math.Max(0, DesignerWorkspace.ActualWidth - PathRail.ActualWidth);
        double maxTop = Math.Max(0, DesignerWorkspace.ActualHeight - PathRail.ActualHeight);
        PathRail.Margin = new Thickness(Math.Clamp(left, 0, maxLeft), Math.Clamp(top, 0, maxTop), 0, 0);
    }

    private void PathRail_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_pathRailPositioned)
        {
            PositionPathRail(PathRail.Margin.Left, PathRail.Margin.Top);
        }
    }

    private void PathRailWorkspace_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_pathRailPositioned)
        {
            PositionPathRail(PathRail.Margin.Left, PathRail.Margin.Top);
        }
    }
}

