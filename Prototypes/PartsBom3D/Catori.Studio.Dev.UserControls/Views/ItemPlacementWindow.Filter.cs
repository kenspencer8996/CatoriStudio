using System.Windows;
using Catori.Studio.Dev.UserControls.Objects;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class ItemPlacementWindow
{
    private PlacementItemFilter fieldFilter = new();

    private void AdvancedFilter_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new PlacementItemFilterWindow(fieldFilter, store) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            fieldFilter = dialog.Filter;
            RefreshFieldFilter();
        }
    }

    private void RefreshFieldFilter()
    {
        PlacementFieldFilterStatus.Text = fieldFilter.IsActive ? "Field filter active" : "";
        catalogView?.Refresh();
        UpdateCount();
    }
}
