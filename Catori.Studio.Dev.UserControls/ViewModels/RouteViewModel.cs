using Catori.Studio.Dev.Data.Entities;
using System.Collections.ObjectModel;

namespace Catori.Studio.Dev.UserControls.ViewModels
{
    public class RouteViewModel
    {
        public RouteViewModel(RouteEntity route = null)
        {
            RouteId = route?.RouteId ?? 0;
            ViewId = route?.ViewId ?? 0;
            RouteName = route?.RouteName ?? string.Empty;
            Description = route?.Description ?? string.Empty;
            IsEnabled = route?.IsEnabled ?? 0;
        }
        public long RouteId { get; set; }
        public long ViewId { get; set; }
        public string RouteName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public long IsEnabled { get; set; }
        public ObservableCollection<ViewSceneViewModel> Scenes { get; set; } = new ObservableCollection<ViewSceneViewModel>();

        internal RouteEntity ToEntity()
        {
            return new RouteEntity
            {
                RouteId = RouteId,
                ViewId = ViewId,
                RouteName = RouteName,
                Description = Description,
                IsEnabled = IsEnabled
            };
        }
    }
}

