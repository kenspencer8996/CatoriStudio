using Catori.Studio.Dev.UserControls.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace ViewDesignerUserControls.Views;

public partial class ViewDesignerView
{
    private readonly DispatcherTimer _routeFlyoutCloseTimer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private bool _updatingRouteSelection;

    private void InitializeRouteFlyout()
    {
        _routeFlyoutCloseTimer.Tick += (_, _) =>
        {
            _routeFlyoutCloseTimer.Stop();
            if (!RouteFlyoutHotspot.IsMouseOver && !RouteFlyoutPanel.IsMouseOver)
            {
                RouteFlyoutPopup.IsOpen = false;
            }
        };
        Unloaded += (_, _) =>
        {
            _routeFlyoutCloseTimer.Stop();
            RouteFlyoutPopup.IsOpen = false;
        };
    }

    internal void SetRouteChoices(IReadOnlyList<RouteViewModel> routes, RouteViewModel? selectedRoute)
    {
        _updatingRouteSelection = true;
        try
        {
            RouteFlyoutListBox.ItemsSource = routes;
            RouteFlyoutListBox.SelectedItem = selectedRoute;
            SelectedRouteNameText.Text = selectedRoute?.RouteName ?? "All scenes";
            ShowAllRouteScenesButton.Content = selectedRoute == null ? "All scenes (selected)" : "All scenes";
            NoRoutesText.Visibility = routes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        finally
        {
            _updatingRouteSelection = false;
        }
    }

    private void RouteFlyoutHotspot_MouseEnter(object sender, MouseEventArgs e)
    {
        _routeFlyoutCloseTimer.Stop();
        _controller.RefreshRouteChoices();
        RouteFlyoutPopup.IsOpen = true;
    }

    private void RouteFlyoutPanel_MouseEnter(object sender, MouseEventArgs e)
    {
        _routeFlyoutCloseTimer.Stop();
    }

    private void RouteFlyoutArea_MouseLeave(object sender, MouseEventArgs e)
    {
        _routeFlyoutCloseTimer.Start();
    }

    private void RouteFlyoutListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_updatingRouteSelection && RouteFlyoutListBox.SelectedItem is RouteViewModel route)
        {
            if (_controller.SelectRoute(route))
            {
                RouteFlyoutPopup.IsOpen = false;
            }
        }
    }

    private void ShowAllRouteScenesButton_Click(object sender, RoutedEventArgs e)
    {
        if (_controller.SelectRoute(null))
        {
            RouteFlyoutPopup.IsOpen = false;
        }
    }
}
