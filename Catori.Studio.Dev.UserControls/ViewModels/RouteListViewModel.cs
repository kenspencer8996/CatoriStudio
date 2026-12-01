using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace Catori.Studio.Dev.UserControls.ViewModels
{
    public class RouteListViewModel
    {
        public ObservableCollection<RouteViewModel> Routes { get; } = new ObservableCollection<RouteViewModel>();
        public void SetRoutes(List<RouteViewModel> routes)
        {
            Routes.Clear();
            foreach (var route in routes)
            {
                Routes.Add(route);
            }
        }
        public RouteListViewModel()
        {
        }
        public RouteViewModel AddRoute(RouteViewModel route)
        {
            if (route == null)
            {
                route = new RouteViewModel { RouteName = "New Route" };
            }
            if (!Routes.Contains(route))
            {
                Routes.Add(route);
            }
            return route;
        }
    }
}
