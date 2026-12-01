using Catori.Studio.Dev.Data.Entities;
using System.IO;
using Catori.Studio.Dev.UserControls.ViewModels;
namespace ViewDesignerUserControls.ViewModels
{
    public class ViewModel
    {
        private bool _isCodeGenerationSelected;

        public ViewModel(ViewEntity location)
        {
            View = location;
        }
        public RouteListViewModel Routes { get;set; } = new RouteListViewModel();
        public ViewEntity View { get; }

        public ViewWorldType WorldType => View.WorldType;
        public long ViewId => View.ViewId;

        public string ViewName => View.ViewName;

        public string CreatedAt => View.CreatedAt;


        public string? Description => View.Description;

        public bool IsCodeGenerationSelected
        {
            get => _isCodeGenerationSelected;
            set => _isCodeGenerationSelected = value;
        }
        public string ViewType { get; set; } = "";
        public string LaunchButtonImagePath { get; set; } = "";
        public bool LaunchButtonTransparent { get; set; } = true;
        public bool CreateStartupButton { get; set; }
        public bool AutoBuildAndRun { get; set; }
    }
}
