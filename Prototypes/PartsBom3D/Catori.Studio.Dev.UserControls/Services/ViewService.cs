using System.Collections.Generic;
using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.ViewModels;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.Data.Repositories;
using Catori.Studio.Dev.UserControls.ViewModels;
namespace ViewDesignerUserControls.Services
{
    public class ViewService
    {
        private readonly ViewRepository _repo;
        private readonly RouteSceneRepository _routeScenerepo;
        private readonly ViewSceneRepository _sceneRepo;
        private readonly RouteRepository _routerepo;
        public ViewService()
        {
            _repo = new ViewRepository();
            _routeScenerepo = new RouteSceneRepository();
            _routerepo = new RouteRepository();
            _sceneRepo = new ViewSceneRepository();
        }

        public ViewModel? Get(long locationId)
        {
            var entity = _repo.Get(locationId);
            ViewModel model = Map(entity);
            var routes = _routerepo.GetByViewId(locationId);
            foreach (var route in routes)
            { 
                var routeViewModel = new RouteViewModel(route);
                var scenes = _sceneRepo.GetByRouteId(route.RouteId);
                foreach (var scene in scenes)
                {
                    ViewSceneViewModel routesceneViewModel = new ViewSceneViewModel(scene);
                    routeViewModel.Scenes.Add(routesceneViewModel);
                }
                model.Routes.AddRoute(routeViewModel);
            }
            return model;
        }

        public List<ViewModel> GetAll()
        {
            var list = _repo.GetAll();
            var result = new List<ViewModel>(list.Count);
            foreach (var e in list)
                result.Add(Map(e));
            return result;
        }

        public ViewModel Insert(ViewModel viewModel)
        {
            _repo.Insert(viewModel.View);
            // repository sets ViewId on the entity; refresh view model from repo to ensure consistency
            return Get(viewModel.View.ViewId) ?? Map(viewModel.View);
        }

        public void Update(ViewModel viewModel)
        {
            _repo.Update(viewModel.View);
        }

        public void Upsert(ViewModel viewModel)
        {
            _repo.Upsert(viewModel.View);
        }

        public bool Delete(long locationId)
            => _repo.Delete(locationId);

        private static ViewModel Map(ViewEntity entity)
        {
            if (entity == null)
            {
                return null;
            }

          
            var vm = new ViewModel(entity)
            {
                ViewType = entity.ViewType,
                LaunchButtonImagePath = entity.LaunchButtonImagePath,
                LaunchButtonTransparent = entity.LaunchButtonTransparent,
                CreateStartupButton = entity.CreateStartupButton,
                AutoBuildAndRun = entity.AutoBuildAndRun
            };
            return vm;
        }
    }
}
