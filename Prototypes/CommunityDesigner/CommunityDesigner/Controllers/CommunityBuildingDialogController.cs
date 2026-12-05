using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using CommunityDesigner.Services;
using CommunityDesigner.Views;
namespace CommunityDesigner.Controllers;
public sealed class CommunityBuildingDialogController
{
    private readonly CommunityBuildingDialog view;
    private readonly CommunityDesignerWindow owner;
    private readonly bool populate;
    private readonly CommunityBuildingLibrary library;
    public CommunityBuildingDialogController(CommunityBuildingDialog view, CommunityDesignerWindow owner, bool populate)
    {
        this.view = view;
        this.owner = owner;
        this.populate = populate;
        library = CommunityBuildingLibrary.Read();
        view.BuildingTypeSelector.ItemsSource = new[] { CommunityBuildingLibrary.RandomType }.Concat(library.Buildings.Select(b => b.Type).Distinct().Order()).ToArray();
        view.BuildingTypeSelector.SelectedIndex = 0;
        Filter();
        view.BuildingSelectionHelp.Text = populate ? "Add residential lots on unused straight-street frontage and populate compatible empty lots. Houses use residential lots; industrial buildings use industrial lots. Existing buildings and their contents are preserved. Buildings fit proportionally within each lot and face its frontage street." : "If a lot is selected, add the building there. Otherwise click OK, then click a clear location on the design surface. Escape cancels placement.";
        view.BuildingLibraryStatus.Text = $"{library.Buildings.Count} definitions from {CommunityBuildingLibrary.DefinitionDirectory}. {library.Skipped.Count} unsupported/invalid files ignored. Furniture: {CommunityBuildingLibrary.FurnitureDirectory}";
    }
    public void Filter()
    {
        string type = view.BuildingTypeSelector.SelectedItem as string ?? CommunityBuildingLibrary.RandomType;
        view.BuildingDefinitionSelector.ItemsSource = new[] { new CommunityBuildingChoice("", "Random within selected type", "", null, Rect3D.Empty) }.Concat(library.Buildings.Where(b => type == CommunityBuildingLibrary.RandomType || b.Type == type)).ToArray();
        view.BuildingDefinitionSelector.SelectedIndex = 0;
    }
    public void Accept()
    {
        try
        {
            string type = view.BuildingTypeSelector.SelectedItem as string ?? CommunityBuildingLibrary.RandomType;
            var choice = view.BuildingDefinitionSelector.SelectedItem as CommunityBuildingChoice;
            var request = new CommunityBuildingRequest(type, choice?.Definition is null ? null : choice, view.FurnishNewHousesCheckBox.IsChecked == true);
            if (owner.Controller.Buildings.Configure(request, library, populate))
            {
                view.DialogResult = true;
            }
            else
            {
                view.BuildingLibraryStatus.Text = owner.CommunityStatus.Text;
            }
        }
        catch (Exception error) when (error is System.IO.IOException or ArgumentException or InvalidOperationException or FormatException)
        {
            view.BuildingLibraryStatus.Text = error.Message;
        }
    }
}
