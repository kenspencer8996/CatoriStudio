using System.Windows;
using System.Text.RegularExpressions;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneContainerWindow
{
    private Func<SceneGeometryViewModel, long>? saveChildProperties;
    public string ChildDescription => childEditor.ChildDescriptionInput.Text;

    public void ConfigurePropertySaving(Func<SceneGeometryViewModel, long> saveProperties)
    {
        saveChildProperties = saveProperties;
    }

    internal void SaveChildProperties_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            cancelSceneDrawing?.Invoke();
            if (saveChildProperties == null)
            {
                throw new InvalidOperationException("Property saving is not available for this scene.");
            }
            long editingId = creatingChild || readyForNextAdd ? 0 : EditingGeometryId;
            string name = ContainerChildNameInput.Text.Trim();
            if (!Regex.IsMatch(name, "^[A-Za-z_][A-Za-z0-9_]*$"))
            {
                throw new ArgumentException("Use letters, numbers and underscores; start the child name with a letter or underscore.");
            }
            if (geometry().Any(item => item.SceneGeometryId != editingId && item.ItemName == name))
            {
                throw new ArgumentException($"A geometry item named '{name}' already exists in this scene.");
            }
            if (!double.TryParse(ChildRotationInput.Text, out double angle) || !double.IsFinite(angle))
            {
                throw new ArgumentException("Enter a finite rotation angle in degrees.");
            }
            var existing = geometry().FirstOrDefault(item => item.SceneGeometryId == editingId);
            if (existing == null && selectedId == 0)
            {
                throw new ArgumentException("Select a container before saving a new child.");
            }
            var edited = existing == null ? new SceneGeometryViewModel { SceneId = sceneId, SceneContainerId = selectedId == 0 ? null : selectedId }
                : SceneGeometryViewModel.FromEntity(existing.ToEntity());
            edited.ItemName = name;
            edited.Notes = ChildDescription;
            edited.MajorItemType = ContainerChildTypeSelector.SelectedItem as string ?? existing?.MajorItemType;
            edited.ItemType = ContainerChildItemTypeSelector.SelectedItem as string ?? existing?.ItemType ?? "";
            if (string.IsNullOrWhiteSpace(edited.MajorItemType) || string.IsNullOrWhiteSpace(edited.ItemType))
            {
                throw new ArgumentException("Choose a major type and item type first.");
            }
            edited.RotationDegrees = angle;
            EditingGeometryId = saveChildProperties(edited);
            if (edited.ItemType is "Rectangle" or "Polygon" or "Path")
            {
                lastUsedGeometry = edited.ItemType;
            }
            creatingChild = false;
            Refresh();
            ShowChild(geometry().Single(item => item.SceneGeometryId == EditingGeometryId));
            ContainerStatus.Text = "Properties saved. The existing drawing is retained.";
            if (existing == null)
            {
                PrepareNextAdd(name, true);
            }
        }
        catch (Exception exception)
        {
            ContainerStatus.Text = exception.Message;
        }
    }

    private void ApplyChildRotationPreservingProperties()
    {
        string name = ContainerChildNameInput.Text;
        string description = ChildDescription;
        object? majorType = ContainerChildTypeSelector.SelectedItem;
        object? itemType = ContainerChildItemTypeSelector.SelectedItem;
        ApplyChildRotation();
        ContainerChildNameInput.Text = name;
        childEditor.ChildDescriptionInput.Text = description;
        ContainerChildTypeSelector.SelectedItem = majorType;
        ContainerChildItemTypeSelector.SelectedItem = itemType;
    }
}


