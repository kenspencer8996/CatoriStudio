using Catori.Studio.Dev.UserControls.Objects.Args;
using Catori.Studio.Dev.UserControls.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class RouteListUserControl : UserControl
{
    public RouteListViewModel model;
    public long ViewId { get; set; }
    public event EventHandler<RouteEventArgs>? AddRouteEvent;
    public event EventHandler<RouteEventArgs>? RouteSelectedEvent;

    public RouteListUserControl()
    {
        InitializeComponent();
        model = new RouteListViewModel();
        RouteDataGrid.ItemsSource = model.Routes;
    }

    public void AddRouteModel(RouteListViewModel route)
    {
        model = route;
        RouteDataGrid.ItemsSource = model.Routes;
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewId <= 0)
        {
            return;
        }
        ShowRouteEditView(new RouteViewModel { ViewId = ViewId, RouteName = "New Route" }, true);
    }

    private void DataGrid_SelectionChanged_1(object sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, RouteDataGrid)
            || e.AddedItems.Count == 0 || e.AddedItems[0] is not RouteViewModel route)
        {
            return;
        }
        RouteDataGrid.UnselectAll();
        ShowRouteEditView(route, false);
    }

    private void ShowRouteEditView(RouteViewModel route, bool isNew)
    {
        var edited = new RouteViewModel(route.ToEntity());
        var view = new RouteEditView(edited) { Owner = Window.GetWindow(this) };
        if (view.ShowDialog() != true)
        {
            if ((view.HasDeletedScenes || view.HasEditedScenes) && !isNew)
            {
                route.Scenes = new System.Collections.ObjectModel.ObservableCollection<ViewSceneViewModel>(
                    new ViewDesignerTool.Objects.Data.ViewSceneRepository().GetByRouteId(route.RouteId)
                        .Select(ViewSceneViewModel.FromEntity));
                RouteSelectedEvent?.Invoke(this, new RouteEventArgs(route));
                RouteDataGrid.Items.Refresh();
            }
            return;
        }
        if (isNew)
        {
            model.AddRoute(edited);
            AddRouteEvent?.Invoke(this, new RouteEventArgs(edited));
        }
        else
        {
            int index = model.Routes.IndexOf(route);
            model.Routes[index] = edited;
            RouteSelectedEvent?.Invoke(this, new RouteEventArgs(edited));
        }
        RouteDataGrid.Items.Refresh();
    }
}
