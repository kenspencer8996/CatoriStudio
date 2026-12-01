using Catori.Studio.Dev.Data.Repositories;
using ViewDesignerUserControls.Views;
using System;
using System.Collections.Generic;
using System.Text;

namespace Catori.Studio.Dev.UserControls.Controllers
{
    public class ViewEditViewController
    {
        private RouteRepository _routeRepository = new RouteRepository();
        private ViewEditView _view;
        public ViewEditViewController(ViewEditView view)
        {
            _view = view;
        }
        public async Task Loading()
        {
            await LoadRoutes();
        }
        private async Task LoadRoutes()
        {

        }
    }
}
