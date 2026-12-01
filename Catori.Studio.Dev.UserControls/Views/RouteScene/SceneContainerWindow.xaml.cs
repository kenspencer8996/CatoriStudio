using Catori.Studio.Dev.UserControls.Objects.Args;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.ViewModels;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneContainerWindow : Window
{
    readonly long sceneId;
    readonly Func<List<SceneContainerEntity>> containers;
    readonly Func<List<SceneGeometryViewModel>> geometry;
    readonly Action<SceneContainerEntity, bool> save;
    readonly Action<SceneContainerEntity, string, string, string> child;
    readonly Action<long, long?> reparent;
    readonly Action<long, bool> delete;
    readonly Action<long> selectGeometry;
    readonly Action<SceneContainerEntity?> highlight;
    public long EditingGeometryId { get; private set; }
    private readonly Action<long, double>? rotateChild;
    long selectedId;
    bool refreshing;

    public SceneContainerWindow(long sceneId, Func<List<SceneContainerEntity>> containers, Func<List<SceneGeometryViewModel>> geometry,
        Action<SceneContainerEntity, bool> save, Action<SceneContainerEntity, string, string, string> child,
        Action<long, long?> reparent, Action<long, bool> delete, Action<long> selectGeometry, Action<SceneContainerEntity?>? highlight = null, Action<long, double>? rotateChild = null)
    {
        InitializeComponent();
        InitializeEditors();
        this.sceneId = sceneId;
        this.rotateChild = rotateChild;
        this.containers = containers;
        this.geometry = geometry;
        this.save = save;
        this.child = child;
        this.reparent = reparent;
        this.delete = delete;
        this.selectGeometry = selectGeometry;
        this.highlight = highlight ?? (_ => { });
        Closed += (_, _) => this.highlight(null);
        ContainerChildTypeSelector.ItemsSource = Enum.GetNames<MajorGeometryEnum>();
        ContainerChildItemTypeSelector.ItemsSource = new[] { "Rectangle", "Polygon", "Path" };
        ContainerChildItemTypeSelector.SelectedItem = "Rectangle";
        ContainerChildTypeSelector.SelectedItem = "Shelf";
        SceneToolbarGeometrySelector.ItemsSource = new[] { "Rectangle", "Polygon", "Path" };
        InitializeSceneZoom();
        Refresh();
    }

    private void Refresh()
    {
        var nodes = new List<SceneContainerTreeNode>
        {
            new() { Label = "Scene", IsMaster = true, Children = FilterTreeNodes(ApplyItemVisibility(SceneContainerTreeNode.Build(containers(), geometry())), ContainerTreeFilterInput.Text.Trim()) }
        };
        refreshing = true;
        ContainerTree.ItemsSource = nodes;
        refreshing = false;
        long id = selectedId;
        long geometryId = EditingGeometryId;
        ContainerTree.Dispatcher.BeginInvoke(new Action(() =>
        {
            if (selectedId == id && EditingGeometryId == geometryId)
            {
                RestoreTreeSelection(nodes, id, geometryId);
            }
        }));
        RefreshChildSelection(false);
        RefreshDrawingToolbar();
    }

    private void TreeSelected(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (refreshing)
        {
            return;
        }
        readyForNextAdd = false;
        creatingChild = false;
        if (e.NewValue is SceneContainerTreeNode { IsMaster: true })
        {
            SelectMasterNode();
            return;
        }
        if (e.NewValue is SceneContainerTreeNode { IsProduct: true } product)
        {
            SelectReadOnlyProduct(product);
            return;
        }
        if (e.NewValue is SceneContainerTreeNode { Container: { } container })
        {
            selectedId = container.SceneContainerId;
            RefreshChildSelection(true);
            highlight(container);
            ContainerNameInput.Text = container.Name;
            ContainerDescriptionInput.Text = container.Description;
            ContainerXInput.Text = container.X.ToString();
            ContainerYInput.Text = container.Y.ToString();
            ContainerWidthInput.Text = container.Width.ToString();
            ContainerHeightInput.Text = container.Height.ToString();
            ContainerRotationInput.Text = container.RotationDegrees.ToString();
            RefreshDrawingToolbar();
        }
        else if (e.NewValue is SceneContainerTreeNode { Geometry: { } item })
        {
            EditingGeometryId = item.SceneGeometryId;
            ContainerChildNameInput.Text = item.ItemName;
            ContainerChildTypeSelector.SelectedItem = item.MajorItemType;
            ContainerChildItemTypeSelector.SelectedItem = item.ItemType;

            if (item.SceneContainerId is long parentId)
            {
                var parent = containers().Single(candidate => candidate.SceneContainerId == parentId);
                selectedId = parentId;
                highlight(parent);
                ContainerNameInput.Text = parent.Name;
                ContainerDescriptionInput.Text = parent.Description;
                ContainerXInput.Text = parent.X.ToString();
                ContainerYInput.Text = parent.Y.ToString();
                ContainerWidthInput.Text = parent.Width.ToString();
                ContainerHeightInput.Text = parent.Height.ToString();
                ContainerRotationInput.Text = parent.RotationDegrees.ToString();
            }
            if (item.SceneContainerId == null)
            {
                selectedId = 0;
                highlight(null);
                ContainerNameInput.Clear();
                ContainerDescriptionInput.Clear();
                ContainerXInput.Clear();
                ContainerYInput.Clear();
                ContainerWidthInput.Clear();
                ContainerHeightInput.Clear();
                ContainerRotationInput.Text = "0";
            }
            RefreshChildSelection(false);
            ShowChild(item);
            selectGeometry(item.SceneGeometryId);
            ContainerStatus.Text = "Edit properties and click Save. Use the scene toolbar + to redraw.";
        }
    }

    public void ResumeAfterDrawing(SceneContainerEntity container, string message)
    {
        selectedId = container.SceneContainerId;
        highlight(container);
        Refresh();
        ContainerNameInput.Text = container.Name;
        ContainerDescriptionInput.Text = container.Description;
        ContainerXInput.Text = container.X.ToString();
        ContainerYInput.Text = container.Y.ToString();
        ContainerWidthInput.Text = container.Width.ToString();
        ContainerHeightInput.Text = container.Height.ToString();
        ContainerRotationInput.Text = container.RotationDegrees.ToString();
        ContainerStatus.Text = message;
        Show();
        RefreshDrawingToolbar();
        Activate();

    }

    private void TreeDoubleClick(object sender, MouseButtonEventArgs e)
    {
        EditFeature_Click(sender, e);
    }

    private SceneContainerEntity Read(bool drawing = false)
    {
        long editingId = readyForNextAdd && containerEditor.IsVisible ? 0 : selectedId;
        var existing = containers().FirstOrDefault(candidate => candidate.SceneContainerId == editingId);
        double x = existing?.X ?? 0;
        double y = existing?.Y ?? 0;
        double width = existing?.Width ?? 0;
        double height = existing?.Height ?? 0;
        if (!drawing && (!double.TryParse(ContainerXInput.Text, out x) || !double.TryParse(ContainerYInput.Text, out y)
            || !double.TryParse(ContainerWidthInput.Text, out width) || !double.TryParse(ContainerHeightInput.Text, out height)))
        {
            throw new ArgumentException("Enter numeric coordinates and dimensions.");
        }
        if (!double.TryParse(ContainerRotationInput.Text, out double rotation) || !double.IsFinite(rotation))
        {
            throw new ArgumentException("Enter a finite rotation angle in degrees.");
        }
        string name = ContainerNameInput.Text.Trim();
        if (!System.Text.RegularExpressions.Regex.IsMatch(name, "^[A-Za-z_][A-Za-z0-9_]*$"))
        {
            throw new ArgumentException("Enter a container name using letters, numbers and underscores; start with a letter or underscore.");
        }
        if (containers().Any(candidate => candidate.SceneContainerId != editingId && candidate.Name == name))
        {
            throw new ArgumentException($"A container named '{name}' already exists in this scene. Select it to edit it, or choose another name.");
        }
        return new SceneContainerEntity
        {
            SceneContainerId = editingId,
            SceneId = sceneId,
            Name = ContainerNameInput.Text.Trim(),
            Description = ContainerDescriptionInput.Text,
            LocationJSON = JsonSerializer.Serialize(new SceneContainerLocation { X = x, Y = y, Width = width, Height = height, RotationDegrees = rotation })
        };
    }

    private void Run(Action action, string message = "Saved. Children retain their sizes and relative positions.")
    {
        try
        {
            action();
            Refresh();
            ContainerStatus.Text = message;
        }
        catch (Exception exception)
        {
            ContainerStatus.Text = exception.Message;
        }
    }

    internal void New_Click(object sender, RoutedEventArgs e)
    {
        cancelSceneDrawing?.Invoke();
        readyForNextAdd = false;
        hasLastAddAction = true;
        lastAddWasChild = false;
        creatingChild = false;
        selectedId = 0;
        EditingGeometryId = 0;
        highlight(null);
        Refresh();
        ContainerNameInput.Clear();
        ContainerDescriptionInput.Clear();
        ContainerXInput.Text = "100";
        ContainerYInput.Text = "100";
        ContainerWidthInput.Text = "400";
        ContainerHeightInput.Text = "400";
        ContainerRotationInput.Text = "0";
        ContainerStatus.Text = "Enter a name and Save. Use the scene toolbar + to draw its bounds.";
        OpenContainerEditor();
    }

    internal void NewGeometry_Click(object sender, RoutedEventArgs e)
    {
        cancelSceneDrawing?.Invoke();
        readyForNextAdd = false;
        hasLastAddAction = true;
        lastAddWasChild = true;
        lastChildParentId = selectedId;
        creatingChild = true;
        lastUsedGeometry = "Polygon";
        ContainerChildItemTypeSelector.SelectedItem = "Polygon";
        ChildRotationInput.Text = "0";
        SaveChildRotationButton.IsEnabled = false;
        ContainerExistingItemSelector.IsEnabled = false;
        EditingGeometryId = 0;
        ContainerChildNameInput.Clear();
        childEditor.ChildDescriptionInput.Clear();
        ContainerExistingItemSelector.SelectedIndex = -1;
        ContainerStatus.Text = "Enter a new name and Save. Use the scene toolbar + to draw the new child.";
        RefreshDrawingToolbar();
        OpenChildEditor();
    }

    internal void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var item = Read();
            bool adding = item.SceneContainerId == 0;
            save(item, false);
            selectedId = item.SceneContainerId;
            highlight(item);
            Refresh();
            if (adding)
            {
                PrepareNextAdd(item.Name, false);
            }
            else
            {
                ContainerStatus.Text = "Saved. Children retain their sizes and relative positions.";
            }
        }
        catch (Exception exception)
        {
            ContainerStatus.Text = exception.Message;
        }
    }

    internal void RotationLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (selectedId == 0)
        {
            return;
        }
        try
        {
            highlight(Read());
            ContainerStatus.Text = "Rotation preview. Click Save / move / rotate to apply it to the container and its children.";
        }
        catch (Exception exception)
        {
            ContainerStatus.Text = exception.Message;
        }
    }

    internal void Draw_Click(object sender, RoutedEventArgs e)
    {
        Run(() =>
        {
            save(Read(drawing: true), true);
            HideEditorsForDrawing();
            ContainerStatus.Text = "Draw on the scene. Right-click the scene to complete a polygon or path.";
        }, "Drag across the container, or click its two opposite corners. Right-click cancels.");
    }

    internal void AddChild_Click(object sender, RoutedEventArgs e)
    {
        Run(() =>
        {
            if (ContainerChildTypeSelector.SelectedItem == null || ContainerChildItemTypeSelector.SelectedItem == null)
            {
                throw new ArgumentException("Choose a major type and item type first.");
            }
            var parent = containers().Single(item => item.SceneContainerId == selectedId);
            child(parent, ContainerChildNameInput.Text.Trim(), (string)ContainerChildTypeSelector.SelectedItem, (string)ContainerChildItemTypeSelector.SelectedItem);
            HideEditorsForDrawing();
            ContainerStatus.Text = "Draw on the scene. Right-click the scene to complete a polygon or path.";
        });
    }

    internal void Attach_Click(object sender, RoutedEventArgs e)
    {
        Run(() =>
        {
            if (selectedId == 0 || ContainerAttachItemSelector.SelectedItem is not SceneGeometryViewModel item)
            {
                throw new ArgumentException("Select a container and an existing item first.");
            }
            reparent(item.SceneGeometryId, selectedId);
        });
    }

    internal void Detach_Click(object sender, RoutedEventArgs e)
    {
        Run(() =>
        {
            if (ContainerExistingItemSelector.SelectedItem is not SceneGeometryViewModel item)
            {
                throw new ArgumentException("Select an existing item first.");
            }
            reparent(item.SceneGeometryId, null);
        });
    }

    private void Delete(bool withChildren)
    {
        Run(() =>
        {
            if (selectedId == 0)
            {
                throw new ArgumentException("Select a container first.");
            }
            if (MessageBox.Show(this, withChildren ? "Delete this container and all its children?" : "Delete this container and keep its children at their current scene positions?",
                "Delete container", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                delete(selectedId, withChildren);
                selectedId = 0;
                EditingGeometryId = 0;
                highlight(null);
            }
        });
    }

    private void ContainerTreeRightClick(object sender, MouseButtonEventArgs e)
    {
        DependencyObject? current = e.OriginalSource as DependencyObject;
        while (current != null && current is not TreeViewItem)
        {
            current = System.Windows.Media.VisualTreeHelper.GetParent(current);
        }
        if (current is TreeViewItem row)
        {
            row.IsSelected = true;
            row.Focus();
            if (row.DataContext is SceneContainerTreeNode { IsProduct: true })
            {
                e.Handled = true;
            }
        }
}

    private void ContainerRemovalMenuOpened(object sender, RoutedEventArgs e)
    {
        if (ContainerTree.SelectedItem is SceneContainerTreeNode { IsProduct: true })
        {
            ContainerRemovalContextMenu.IsOpen = false;
            return;
        }
        bool masterSelected = ContainerTree.SelectedItem is SceneContainerTreeNode { IsMaster: true };
        NewRootContainerMenuItem.Visibility = masterSelected ? Visibility.Visible : Visibility.Collapsed;
        NewFeatureMenuItem.Visibility = masterSelected ? Visibility.Collapsed : Visibility.Visible;
        EditFeatureMenuItem.Visibility = masterSelected ? Visibility.Collapsed : Visibility.Visible;
        DrawSelectedFeatureMenuItem.Visibility = masterSelected ? Visibility.Collapsed : Visibility.Visible;
        DrawSelectedFeatureMenuItem.IsEnabled = selectedId != 0 || EditingGeometryId != 0;
        bool containerSelected = ContainerTree.SelectedItem is SceneContainerTreeNode { Container: not null };
        CopyFeatureMenuItem.Visibility = masterSelected ? Visibility.Collapsed : Visibility.Visible;
        CopyFeatureMenuItem.IsEnabled = copyFeature != null && (containerSelected || EditingGeometryId != 0);
        NewChildMenuItem.IsEnabled = selectedId != 0;
        EditFeatureMenuItem.IsEnabled = containerSelected || ContainerTree.SelectedItem is SceneContainerTreeNode { Geometry: not null };
        DeleteChildMenuItem.Visibility = containerSelected || masterSelected ? Visibility.Collapsed : Visibility.Visible;
        DeleteChildMenuItem.IsEnabled = ContainerTree.SelectedItem is SceneContainerTreeNode { Geometry: not null };
        RemoveContainerKeepChildrenMenuItem.Visibility = containerSelected ? Visibility.Visible : Visibility.Collapsed;
        RemoveContainerWithChildrenMenuItem.Visibility = containerSelected ? Visibility.Visible : Visibility.Collapsed;
        RemoveContainerKeepChildrenMenuItem.IsEnabled = containerSelected;
        RemoveContainerWithChildrenMenuItem.IsEnabled = containerSelected;
    }

    internal void DeleteKeep_Click(object sender, RoutedEventArgs e)
    {
        Delete(false);
    }

    internal void DeleteChildren_Click(object sender, RoutedEventArgs e)
    {
        Delete(true);
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}





