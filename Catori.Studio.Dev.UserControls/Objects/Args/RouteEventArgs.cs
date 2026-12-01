using Catori.Studio.Dev.UserControls.ViewModels;   // <- add this

namespace Catori.Studio.Dev.UserControls.Objects.Args
{
    public class RouteEventArgs
    {
        public RouteViewModel Route { get; }

        public RouteEventArgs(RouteViewModel route)
        {
            Route = route;
        }
    }
}


