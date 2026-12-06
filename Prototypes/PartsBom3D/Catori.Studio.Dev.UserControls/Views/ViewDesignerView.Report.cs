using System.Windows;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Repositories;
using Catori.Studio.Dev.UserControls.Services;
using Catori.Studio.Dev.UserControls.Views;
using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.ViewModels;

namespace ViewDesignerUserControls.Views;

public partial class ViewDesignerView
{
    private void ScenePathReport_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (View == null)
            {
                throw new InvalidOperationException("Save and open a location before viewing its scene/path report.");
            }
            long locationId = View.View.ViewId;
            var scenes = new ViewSceneRepository().GetForView(locationId);
            var items = new SceneGeometryRepository().GetSceneGeometrys(locationId)
                .Select(SceneGeometryViewModel.FromEntity).ToDictionary(item => item.SceneGeometryId);
            foreach (var item in _controller.sceneGeometrys)
            {
                items[item.SceneGeometryId] = item;
            }
            var settingsService = new PathProductionSettingsService();
            var settings = items.Values.Where(item => item.ItemType == "Path")
                .ToDictionary(item => item.SceneGeometryId, item => settingsService.Get(item.SceneGeometryId));
            string report = ScenePathReportBuilder.Build(View.ViewName, scenes, items.Values,
                new SceneControlRepository().GetAll(), settings);
            var window = new GenerationReportWindow(report, "Scenes and paths — " + View.ViewName)
            {
                Owner = Window.GetWindow(this)
            };
            window.ShowDialog();
        }
        catch (Exception exception)
        {
            StudioMessageBox.Show("Could not create the scene/path report.\n\n" + exception.Message, "Scene/path report");
        }
    }
}
