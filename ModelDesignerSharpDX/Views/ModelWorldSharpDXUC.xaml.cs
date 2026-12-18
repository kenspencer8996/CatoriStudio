using HelixToolkit.Maths;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;
using Microsoft.Win32;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
//using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media.Media3D;
namespace ModelDesignerSharpDX.Views;

public partial class ModelWorldSharpDXUC : UserControl, IDisposable
{
    public WorldPathCollection Paths { get; } = new();
    public bool AllowModelManipulation
    {
        get;
        set;
    } = true;
    public WorldPathPlayback Playback { get; private set; } = null!;
    private WorldPathDefinition? SelectedPath => WorldPathSelector.SelectedItem as WorldPathDefinition;
    public WorldPathDefinition? SelectedWorldPath => SelectedPath ?? Paths.Items.FirstOrDefault();
    private bool drawingPath;
    private LineGeometryModel3D pathLine = null!;
    private LineGeometryModel3D selectedPathHighlight = null!;
    private GroupModel3D otherPaths = null!;
    private string otherPathsStamp = "";
    private PointGeometryModel3D pathDots = null!;
    private WorldPathDrag wholePathDrag = null!;

    private readonly GroupModel3D handles;
    private bool selecting;
    private bool isEditing;
    private bool hasFramedWorld;
    private void World_Loaded(object sender, RoutedEventArgs e)
    {
        System.Windows.Media.CompositionTarget.Rendering -= PathCamera_Rendering;
        System.Windows.Media.CompositionTarget.Rendering += PathCamera_Rendering;
        if (!hasFramedWorld && Models.Items.Count > 0)
        {
            FitWorld();
            hasFramedWorld = true;
        }
        LoadImagesToButtons();
        UpdateAutoPathMode();
    }
    private void LoadImagesToButtons()
    {
        Cnc3DPrinterButtonImage.Source = BitmapHelpers.GetBitmap(Path.Combine(Global.StudioImagesPath, "Cnc3DPrinter.png"));
CncLathe3DButtonImage.Source = BitmapHelpers.GetBitmap(Path.Combine(Global.StudioImagesPath, "CncLathe3D.png"));
CncMillingMachine3DButtonImage.Source = BitmapHelpers.GetBitmap(Path.Combine(Global.StudioImagesPath, "CncMillingMachine3D.png"));
DeliveryTruck3DButtonImage.Source = BitmapHelpers.GetBitmap(Path.Combine(Global.StudioImagesPath, "DeliveryTruck3D.png"));
Forklift3DButtonImage.Source = BitmapHelpers.GetBitmap(Path.Combine(Global.StudioImagesPath, "Forklift3D.png"));
        Pallet3DButtonImage.Source = BitmapHelpers.GetBitmap(Path.Combine(Global.StudioImagesPath, "Pallet3D.png"));
        FilamentSpool3DButtonImage.Source = BitmapHelpers.GetBitmap(Path.Combine(Global.StudioImagesPath, "FilamentSpool3D.png"));
        CurvedConveyor3DButtonImage.Source = BitmapHelpers.GetBitmap(Path.Combine(Global.StudioImagesPath, "CurvedConveyor3D.png"));
        ConveyorOffloader3DButtonImage.Source = BitmapHelpers.GetBitmap(Path.Combine(Global.StudioImagesPath, "ConveyorOffloader3D.png"));
        SnowGlobe3DButtonImage.Source = BitmapHelpers.GetBitmap(Path.Combine(Global.StudioImagesPath, "SnowGlobe3D.png"));
        FidgetSpinner3DButtonImage.Source = BitmapHelpers.GetBitmap(Path.Combine(Global.StudioImagesPath, "FidgetSpinner3D.png"));
    }
    public ModelWorld Models { get; private set; } = null!;
    public ModelWorldInteraction Interaction { get; private set; } = null!;
    public ModelDesignerSharpDXUC Designer => EditorViewer;
    public bool IsEditing
    {
        get => isEditing;
        set
        {
            isEditing = value;
            if (ActionZones is not null)
            {
                ActionZones.IsEditing = value;
            }
            WorldPathsButton.Visibility = ShowToolButtons && (value || Paths.Items.Count > 0) ? Visibility.Visible : Visibility.Collapsed;
            WorldToolsButton.Visibility = value && ShowToolButtons ? Visibility.Visible : Visibility.Collapsed;
            if (!value)
            {
                WorldToolsPopup.IsOpen = false;
                WorldPathsPanel.Visibility = Visibility.Collapsed;
                drawingPath = false;
                EditorViewer.Viewport.Cursor = null;
                EndPathPointDrag();
                Interaction.End();
            }
            WorldNewPathButton.IsEnabled = value;
            WorldDeletePathButton.IsEnabled = value;
            WorldDrawPathButton.IsEnabled = value;
            WorldFinishPathButton.IsEnabled = value;
            WorldPathDetails.IsEnabled = value && SelectedPath is not null;
            UpdateHandles();
            RefreshPathVisuals();
            UpdateAutoPathMode();
        }
    }
    public ModelWorldSharpDXUC()
    {
        InitializeComponent();
        EditorViewer = WorldViewer;
        Models = new ModelWorld(EditorViewer);
        Interaction = new ModelWorldInteraction(EditorViewer.Viewport, Models);
        handles = (GroupModel3D)FindResource("WorldHandles");
        EditorViewer.AddObject(handles);
        Interaction.Handles = handles;
        WorldModelsGrid.ItemsSource = Models.Items;
        InitializePaths();
        InitializeInspection();
        Buildings = new ModelDesignerSharpDX.Controllers.WorldBuildingController(this);
        Streets = new ModelDesignerSharpDX.Controllers.WorldStreetController(this);
        ObjectSelection = new ModelDesignerSharpDX.Controllers.WorldObjectSelectionController(this);
        InitializeSelectionHighlights();
        Arrangement = new ModelDesignerSharpDX.Controllers.WorldArrangementController(this);
        OwnedPaths = new ModelDesignerSharpDX.Controllers.WorldOwnedPathController(this);
        PathInteractions = new ModelDesignerSharpDX.Controllers.WorldPathInteractionController(this);
        InitializeActionZones(null);
        EditorViewer.Viewport.CameraChanged += PathCamera_Changed;
        EditorViewer.Viewport.CameraChanged += HandlesCamera_Changed;
        EditorViewer.Viewport.SizeChanged += HandlesViewport_SizeChanged;
        EditorViewer.Viewport.PreviewMouseDown += Viewport_PreviewMouseDown;
        Models.SelectionChanged += SelectionChanged;
        Models.TransformChanged += UpdateHandles;
        IsEditing = false;
        Unloaded += (_, _) =>
        {
            System.Windows.Media.CompositionTarget.Rendering -= PathCamera_Rendering;
            EndPathPointDrag();
            Interaction.End();
            Playback.Stop();
        };
    }



    private void SelectionChanged()
    {
        selecting = true;
        if (Models.Selected is null)
        {
            WorldModelsGrid.SelectedItems.Clear();
        }
        else if (!WorldModelsGrid.SelectedItems.Contains(Models.Selected))
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) == 0)
            {
                WorldModelsGrid.SelectedItems.Clear();
            }
            WorldModelsGrid.SelectedItems.Add(Models.Selected);
        }
        selecting = false;
        UpdateHandles();
        if (Models.Selected is { } selected)
        {
            WorldStatusText.Text = selected.Name;
        }
    }
    private void UpdateHandles()
    {
        RefreshSelectionHighlights();
        if (Models.Selected is not { IsVisible: true } selected || !IsEditing || !AllowModelManipulation)
        {
            handles.Visibility = Visibility.Collapsed;
            UpdateSizeDisplay(Rect3D.Empty);
            return;
        }
        handles.Visibility = Visibility.Visible;
        var bounds = Models.GetControl(selected.InstanceId).WorldBounds;
        double size = Math.Max(0.02, Math.Max(bounds.SizeX, Math.Max(bounds.SizeY, bounds.SizeZ)) * 0.025);
        var center = Models.GetControl(selected.InstanceId).Transform.Transform(Models.GetControl(selected.InstanceId).Pivot);
        size = WorldTransformHandlePicking.Size(EditorViewer.Viewport, center, size);
        for (int index = 0; index < handles.Children.Count; index++)
        {
            var transform = new Transform3DGroup();
            transform.Children.Add(new ScaleTransform3D(size, size, size));
            transform.Children.Add(new TranslateTransform3D(index is 0 or 2 ? bounds.X + bounds.SizeX + size * 1.5 : center.X,
                index is 1 or 2 ? bounds.Y - size * 1.5 : center.Y,
                bounds.Z + bounds.SizeZ + size * (index == 2 ? 4 : 2)));
            handles.Children[index].Transform = transform;
        }
        UpdateSizeDisplay(bounds);
    }
    private void WorldModel_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!selecting)
        {
            Models.Select(e.AddedItems.OfType<WorldModelInstance>().LastOrDefault() ?? WorldModelsGrid.SelectedItems.OfType<WorldModelInstance>().FirstOrDefault());
        }
    }
    private void WorldTools_MouseEnter(object sender, MouseEventArgs e)
    {
        WorldToolsPopup.IsOpen = IsEditing;
    }

    private void WorldTools_Click(object sender, RoutedEventArgs e)
    {
        WorldToolsPopup.IsOpen = IsEditing;
    }
    private void AddWorldModel_Click(object sender, RoutedEventArgs e)
    {
        var picker = new OpenFileDialog { Filter = "3D models (*.glb;*.obj)|*.glb;*.obj", CheckFileExists = true, Title = "Add a model to this View's world" };
        if (picker.ShowDialog(Window.GetWindow(this)) == true)
        {
            try
            {
                new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance { Name = Path.GetFileNameWithoutExtension(picker.FileName), ModelPath = StudioModelLibrary.Import(picker.FileName), SourceYUp = WorldImportYUpCheckBox.IsChecked == true }, 20);
                WorldToolsPopup.IsOpen = false;
            }
            catch (Exception exception)
            {
                WorldStatusText.Text = exception.Message;
            }
        }
    }
    private void DeleteWorldModel_Click(object sender, RoutedEventArgs e)
    {
        Interaction.End();
        ObjectSelection.Delete();
    }
    public void FitWorld()
    {
        var bounds = Rect3D.Empty;
        foreach (var model in Models.Items.Where(model => model.IsVisible))
        {
            bounds.Union(Models.GetControl(model.InstanceId).WorldBounds);
        }
        if (!ReferenceEquals(EditorViewer, WorldViewer))
        {
            bounds.Union(EditorViewer.Viewport.FindBounds3D());
        }
        EditorViewer.FitBounds(bounds);
    }
    private void FitWorld_Click(object sender, RoutedEventArgs e)
    {
        FitWorld();
        WorldToolsPopup.IsOpen = false;
    }
    private void World_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (IsEditing)
        {
            EditorViewer.Viewport.Focus();
        }
        WorldPathJointToolTip.IsOpen = false;
        if (IsEditing && WorldGestureComboBox.SelectedValue as string == "Pan" && InspectionMouseDown(e)) return;
        if (!IsEditing && Models.ActivateKiosk(EditorViewer.Viewport.FindHits(e.GetPosition(EditorViewer.Viewport)).OrderBy(hit => hit.Distance).FirstOrDefault()?.ModelHit))
        {
            e.Handled = true;
            return;
        }
        if (IsEditing && drawingPath && TryBeginPathEdit(e.GetPosition(EditorViewer.Viewport), false))
        {
            e.Handled = true;
            return;
        }
        if (ActionZones.Click(e.GetPosition(EditorViewer.Viewport)))
        {
            e.Handled = true;
            return;
        }
        if (InspectionMouseDown(e))
        {
            return;
        }
        if (!IsEditing)
        {
            return;
        }
        if (!drawingPath && e.ChangedButton == MouseButton.Left
            && ObjectSelection.TrySelect(e.GetPosition(EditorViewer.Viewport), Keyboard.Modifiers))
        {
            e.Handled = true;
            return;
        }
        if (Interaction.BeginHandle(e.GetPosition(EditorViewer.Viewport), WorldAxisComboBox.SelectedValue as string ?? "XY"))
        {
            Playback.Stop();
            EditorViewer.CaptureMouse();
            e.Handled = true;
            return;
        }
        if (TryBeginPathEdit(e.GetPosition(EditorViewer.Viewport), (Keyboard.Modifiers & ModifierKeys.Control) != 0))
        {
            e.Handled = true;
            return;
        }
        if (IsEditing && AllowModelManipulation && Interaction.Begin(e.GetPosition(EditorViewer.Viewport), WorldGestureComboBox.SelectedValue as string ?? "Move", WorldAxisComboBox.SelectedValue as string ?? "XY"))
        {
            Playback.Stop();
            EditorViewer.CaptureMouse();
            e.Handled = true;
        }
    }

    private void World_MouseMove(object sender, MouseEventArgs e)
    {
        if (ActionZones.IsDrawing)
        {
            ActionZones.Move(e.GetPosition(EditorViewer.Viewport));
            e.Handled = true;
            return;
        }
        if (InspectionMouseMove(e))
        {
            return;
        }
        UpdatePathJointToolTip(e);
        if (IsEditing && e.LeftButton == MouseButtonState.Pressed && (keyframeEditing.Move(e.GetPosition(EditorViewer.Viewport)) || MovePathPoint(e.GetPosition(EditorViewer.Viewport), true)))
        {
            e.Handled = true;
            return;
        }
        if (IsEditing && AllowModelManipulation && e.LeftButton == MouseButtonState.Pressed)
        {
            Interaction.Move(e.GetPosition(EditorViewer.Viewport));
        }
    }
    private void World_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (e is not null && IsEditing && Interaction.IsDragging && Interaction.HasMoved && Interaction.Mode == "Move")
        {
            Buildings.DropComponent(e.GetPosition(EditorViewer.Viewport), Interaction.Axis == "Z");
        }
        inspection.EndPan();
        keyframeEditing.End();
        wholePathDrag.End();
        EndPathPointDrag();
        Interaction.End();
        EditorViewer.ReleaseMouseCapture();
    }
    private void World_LostCapture(object sender, MouseEventArgs e)
    {
        inspection.EndPan();
        keyframeEditing.End();
        wholePathDrag.End();
        EndPathPointDrag();
        Interaction.End();
    }
    public void Dispose()
    {
        if (worldDisposed)
        {
            return;
        }
        worldDisposed = true;
        PathInteractions.Dispose();
        OwnedPaths.Dispose();
        System.Windows.Media.CompositionTarget.Rendering -= PathCamera_Rendering;
        DetachEditorContext();
        selectionHighlights.Dispose();
        Paths.Dispose();
        WorldViewer.Dispose();
    }

    private void WorldPathsPanel_DragDelta(object sender, DragDeltaEventArgs e)
    {
        WorldPathsPanelOffset.X = Math.Clamp(WorldPathsPanelOffset.X + e.HorizontalChange, -Math.Max(0, ActualWidth - WorldPathsPanel.ActualWidth - 24), 0);
        WorldPathsPanelOffset.Y = Math.Clamp(WorldPathsPanelOffset.Y + e.VerticalChange, 0, Math.Max(0, ActualHeight - WorldPathsPanel.ActualHeight - 24));
    }
    public ModelDesignerSharpDX.InternalPaths.WorldInternalPathController InternalPaths { get; private set; } = null!;
    public ModelDesignerSharpDX.Parts.Part3DWorld Parts { get; private set; } = null!;
    public event Action? PartsChanged;
    public void UpdateRuntime(Action update)
    {
        bool previous = startingPlayback;
        startingPlayback = true;
        try
        {
            update();
        }
        finally
        {
            startingPlayback = previous;
        }
    }
    private void InitializePaths()
    {
        Playback = new WorldPathPlayback(Models, this);
        Playback.Changed += RefreshSelectionHighlights;
        Playback.PathResolver = () => Paths.Items.ToArray();
        Parts = new ModelDesignerSharpDX.Parts.Part3DWorld(this);
        Parts.Changed += () => PartsChanged?.Invoke();
        InternalPaths = new ModelDesignerSharpDX.InternalPaths.WorldInternalPathController(this);
        wholePathDrag = new WorldPathDrag(EditorViewer.Viewport);
        pointDrag = new WorldPathPointDrag(EditorViewer.Viewport);
        keyframeEditing = new WorldKeyframeMarkerEditing(EditorViewer.Viewport);
        var visual = (GroupModel3D)FindResource("WorldPathVisuals");
        otherPaths = visual.Children.OfType<GroupModel3D>().FirstOrDefault(g=>g.Name=="OtherWorldPaths") ?? new GroupModel3D {Name="OtherWorldPaths"};
        if (!visual.Children.Contains(otherPaths)) visual.Children.Add(otherPaths);
        pathLine = (LineGeometryModel3D)visual.Children[0];
        pathDots = (PointGeometryModel3D)visual.Children[1];
        keyframeDots = (PointGeometryModel3D)visual.Children[2];
        EditorViewer.AddObject(visual);
        var selectionVisual = (TopMostGroup3D)FindResource("WorldPathSelectionVisuals");
        selectedPathHighlight = (LineGeometryModel3D)selectionVisual.Children[0];
        EditorViewer.AddObject(selectionVisual);
        WorldPathSelector.ItemsSource = Paths.Items;
        WorldPathTargetSelector.ItemsSource = new System.Windows.Data.ListCollectionView(Models.Items)
        {
            Filter = item => item is WorldModelInstance model
                && !StreetDocument.IsStreet(model.ModelPath)
                && !IndustrialLotDocument.IsLot(model.ModelPath)
        };
        Paths.Changed += PathsChanged;
        Models.Changed += StopForModelEdit;
    }
    public void LoadPaths(string json)
    {
        var paths = WorldPathSerialization.Read(json);
        EndPathPointDrag();
        Playback.Stop();
        Paths.Load(paths);
        var internalDefinitions = ModelDesignerSharpDX.InternalPaths.ControlInternalPathSceneDocument.Read(json);
        foreach (var model in Models.Items)
        {
            if (internalDefinitions.TryGetValue(model.InstanceId, out string? definition))
            {
                model.InternalPathDefinitionJson = definition;
            }
        }
        InternalPaths.Refresh();
        foreach (var saved in ModelDesignerSharpDX.Parts.Part3DSceneDocument.ReadInstances(json))
        {
            var current = Models.Items.SingleOrDefault(item => item.InstanceId == saved.InstanceId);
            if (current is not null)
            {
                current.PartKey = saved.PartKey;
                current.PartRootInstanceId = saved.PartRootInstanceId;
                current.PartInstanceKey = saved.PartInstanceKey;
                current.ParentInstanceId = saved.ParentInstanceId;
                current.AttachmentTransform = saved.AttachmentTransform;
            }
        }
        Models.RefreshHierarchy();
        Parts.Load(ModelDesignerSharpDX.Parts.Part3DSceneDocument.Read(json));
        if (ownsActionZones)
        {
            ActionZones.Load(ActionZoneDocument.Read(json));
            var avatars = ActionZoneDocument.ReadAvatarIds(json);
            foreach (var model in Models.Items)
            {
                model.IsAvatar = avatars.Contains(model.InstanceId);
            }
        }
        ActionZones.ResetAvatars();
        WorldPathSelector.SelectedItem = Paths.Items.FirstOrDefault();
        RefreshPathVisuals();
    }
    public void ExecutePathAction(Guid modelId, string action, double angle, double seconds)
    {
        Models.GetControl(modelId).Actions.Execute(action, angle, seconds);
    }
    public void ExecuteKeyframeAction(Guid modelId, string json)
    {
        ModelDesignerSharpDX.Controllers.WorldKeyframeExecutionController.Execute(this, modelId, json);
    }
    private void PathsChanged()
    {
        RefreshActionChoices();
        if (!startingPlayback && !Playback.IsUpdatingRouteSelection)
        {
            Playback.Stop();
        }
        WorldPathSelector.SelectedItem ??= Paths.Items.FirstOrDefault();
        RefreshPathVisuals();
    }
    private void RefreshPathVisuals()
    {
        WorldPathsButton.Visibility = ShowToolButtons && (IsEditing || Paths.Items.Count > 0) ? Visibility.Visible : Visibility.Collapsed;
        pathLine.Visibility = IsEditing ? Visibility.Visible : Visibility.Collapsed;
        pathDots.Visibility = IsEditing ? Visibility.Visible : Visibility.Collapsed;
        string stamp=SelectedPath?.PathId+":"+IsEditing+":"+string.Join(";",Paths.Items.Select(p=>p.PathId+":"+p.Color+":"+StreetPathGeneration.Fingerprint(p)));
        if(stamp!=otherPathsStamp)
        {
            otherPathsStamp=stamp;
        foreach (var child in otherPaths.Children.ToArray()) child.Dispose();
        otherPaths.Children.Clear();
        otherPaths.Visibility = IsEditing ? Visibility.Visible : Visibility.Collapsed;
        foreach (var path in Paths.Items.Where(p=>p.PathId!=SelectedPath?.PathId && p.Points.Count>=2))
        {
            var builder = new LineBuilder();
            for(int i=1;i<path.Points.Count;i++) builder.AddLine(new Vector3((float)path.Points[i-1].X,(float)path.Points[i-1].Y,(float)path.Points[i-1].Z),new Vector3((float)path.Points[i].X,(float)path.Points[i].Y,(float)path.Points[i].Z));
            var color=(System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(path.Color);
            otherPaths.Children.Add(new LineGeometryModel3D {Geometry=builder.ToLineGeometry3D(),Color=System.Windows.Media.Color.FromArgb(140,color.R,color.G,color.B),Thickness=1.5,IsHitTestVisible=false});
        }
        }
        var positions = SelectedPath?.Points.Select(point => new Vector3((float)point.X, (float)point.Y, (float)point.Z)).ToArray() ?? Array.Empty<Vector3>();
        var lines = new LineBuilder();
        for (int index = 1; index < positions.Length; index++)
        {
            lines.AddLine(positions[index - 1], positions[index]);
        }
        pathLine.Color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(SelectedPath?.Color ?? "DeepSkyBlue");
        pathLine.Geometry = lines.ToLineGeometry3D();
        selectedPathHighlight.Geometry = pathLine.Geometry;
        selectedPathHighlight.Visibility = IsEditing && positions.Length >= 2 ? Visibility.Visible : Visibility.Collapsed;
        pathDots.Geometry = new PointGeometry3D { Positions = new(positions) };
        RefreshKeyframeMarkers();
    }
    private void WorldPaths_Click(object sender, RoutedEventArgs e)
    {
        TogglePathsPanel();
    }
    private void AddWorldAirliner_Click(object sender, RoutedEventArgs e)
    {
        new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
        {
            Name = "Airliner",
            ModelPath = AirlinerModel3D.AssetReference,
            SourceYUp = false
        }, 144);
    }
    private void AddWorldConveyor_Click(object sender, RoutedEventArgs e)
    {
        new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).AddConveyor();
    }
    private void AddRolling3dRobot_Click(object sender, RoutedEventArgs e)
    {
        new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
        {
            Name = "Rolling robot",
            ModelPath = RollingRobot3D.AssetReference,
            SourceYUp = false
        }, 3);
    }
    private void WorldDeleteModel_Click(object sender, RoutedEventArgs e)
    {
        if (Models.Selected is { } model)
        {
            Playback.Stop();
            //
            //Models.Remove(model);
        }
    }
    private void AddWorkTable3D_Click(object sender, RoutedEventArgs e)
    {
        new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
        {
            Name = "Work table",
            ModelPath = WorkTable3D.AssetReference,
            SourceYUp = false
        }, 6);
    }
private void AddCnc3DPrinterButton_Click(object sender, RoutedEventArgs e)
{
    new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
    {
        Name = "Cnc3DPrinter",
        ModelPath = Cnc3DPrinter.AssetReference,
        SourceYUp = false
    }, 6);
}private void AddCncLathe3DButton_Click(object sender, RoutedEventArgs e)
{
    new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
    {
        Name = "CncLathe3D",
        ModelPath = CncLathe3D.AssetReference,
        SourceYUp = false
    }, 6);
}private void AddCncMillingMachine3DButton_Click(object sender, RoutedEventArgs e)
{
    new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
    {
        Name = "CncMillingMachine3D",
        ModelPath = CncMillingMachine3D.AssetReference,
        SourceYUp = false
    }, 6);
}private void AddDeliveryTruck3DButton_Click(object sender, RoutedEventArgs e)
{
    new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
    {
        Name = "DeliveryTruck3D",
        ModelPath = DeliveryTruck3D.AssetReference,
        SourceYUp = false
    }, 6);
}private void AddForklift3DButton_Click(object sender, RoutedEventArgs e)
    {
        new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
        {
            Name = "Forklift3D",
            ModelPath = Forklift3D.AssetReference,
            SourceYUp = false
        }, 6);
    }
private void AddFilamentSpool3DButton_Click(object sender, RoutedEventArgs e)
{
    new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
    {
        Name = "FilamentSpool3D",
        ModelPath = FilamentSpool3D.AssetReference,
        SourceYUp = false
    }, 6);
}
private void AddCurvedConveyor3DButton_Click(object sender, RoutedEventArgs e)
{
    new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
    {
        Name = "CurvedConveyor3D",
        ModelPath = CurvedConveyor3D.AssetReference,
        SourceYUp = false
    }, 6);
}
private void AddConveyorOffloader3DButton_Click(object sender, RoutedEventArgs e)
{
    new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
    {
        Name = "ConveyorOffloader3D",
        ModelPath = ConveyorOffloader3D.AssetReference,
        SourceYUp = false
    }, 6);
}
private void AddSnowGlobe3DButton_Click(object sender, RoutedEventArgs e)
{
    new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
    {
        Name = "SnowGlobe3D",
        ModelPath = SnowGlobe3D.AssetReference,
        SourceYUp = false
    }, 6);
}
private void AddFidgetSpinner3DButton_Click(object sender, RoutedEventArgs e)
{
    new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
    {
        Name = "FidgetSpinner3D",
        ModelPath = FidgetSpinner3D.AssetReference,
        SourceYUp = false
    }, 6);
}
   private void AddRobotButton_Click(object sender, RoutedEventArgs e)
    {
        new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
        {
            Name = "Robot arm",
            ModelPath = Robot3D.AssetReference,
            SourceYUp = false
        }, 6);
    }
    private void AddPaintBoothButton_Click(object sender, RoutedEventArgs e)
    {
        new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
        {
            Name = "Paint booth",
            ModelPath = PaintMachine3D.AssetReference,
            SourceYUp = false
        }, 12);
    }
    private void AddAssemblyMachineButton_Click(object sender, RoutedEventArgs e)
    {
        new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
        {
            Name = "Assembly machine",
            ModelPath = AssemblyMachine3D.AssetReference,
            SourceYUp = false
        }, 10);
    }
    private void AddDeliveryDroneButton_Click(object sender, RoutedEventArgs e)
    {
        new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance
        {
            Name = "Delivery drone",
            ModelPath = DeliveryDrone3D.AssetReference,
            SourceYUp = false
        }, 6);
    }
    private void WorldNewPath_Click(object sender, RoutedEventArgs e)
    {
        var path = new WorldPathDefinition { Name = "Path " + (Paths.Items.Count + 1), TargetInstanceId = Models.Selected?.InstanceId ?? Guid.Empty };
        Paths.Items.Add(path);
        WorldPathSelector.SelectedItem = path;
    }
    private void WorldDeletePath_Click(object sender, RoutedEventArgs e)
    {
        drawingPath = false;
        EditorViewer.Viewport.Cursor = null;
        if (SelectedPath is { } path)
        {
            Playback.Stop();
            Paths.Items.Remove(path);
        }
    }
    private void WorldPath_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(e.Source, WorldPathSelector))
        {
            return;
        }
        drawingPath = false;
        EditorViewer.Viewport.Cursor = null;
        EndPathPointDrag();
        keyframeEditing.End();
        KeyframeMarkerMenu.IsOpen = false;
        WorldPathJointToolTip.IsOpen = false;
        WorldPathDetails.DataContext = SelectedPath;
        WorldPathDetails.IsEnabled = IsEditing && SelectedPath is not null;
        WorldPathPointsGrid.ItemsSource = SelectedPath?.Points;
        RefreshActionChoices();
        RefreshPathVisuals();
        UpdateAutoPathMode();
    }
    private void WorldDrawPath_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (SelectedPath is null)
            {
                WorldNewPath_Click(sender, e);
            }
            _ = DrawingHeight();
            Playback.Stop();
            inspection.EndPan();
            inspectionMode = "";
            WorldGestureComboBox.SelectedValue = "Move";
            drawingPath = true;
            EditorViewer.Viewport.Cursor = Cursors.Cross;
            UpdateDrawingStatus(true);
        }
        catch (Exception exception)
        {
            WorldStatusText.Text = exception.Message;
        }
    }
    private double DrawingHeight()
    {
        if (!double.TryParse(WorldPathHeightTextBox.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double value) || !double.IsFinite(value))
        {
            throw new ArgumentException("Enter a finite drawing height.");
        }
        return value;
    }
    private void WorldFinishPath_Click(object sender, RoutedEventArgs e)
    {
        try { CommitPathEdits(); } catch (InvalidOperationException error) { WorldStatusText.Text=error.Message; return; }
        drawingPath = false;
        EditorViewer.Viewport.Cursor = null;
        WorldStatusText.Text = "Path finished. Edit point altitude, assign a model and press Play.";
    }
    private void WorldPlayPath_Click(object sender, RoutedEventArgs e)
    {
        StartPathPlayback(false);
    }
    private void WorldPausePath_Click(object sender, RoutedEventArgs e)
    {
        Playback.Pause();
    }
    private void WorldResumePath_Click(object sender, RoutedEventArgs e)
    {
        Playback.Resume();
    }
    private void WorldStopPath_Click(object sender, RoutedEventArgs e)
    {
        Playback.Stop();
    }
    private void WorldDeletePoint_Click(object sender, RoutedEventArgs e)
    {
        if (WorldPathPointsGrid.SelectedItem is WorldPathPoint point)
        {
            SelectedPath?.Points.Remove(point);
        }
    }
    private void WorldPointUp_Click(object sender, RoutedEventArgs e)
    {
        int index = WorldPathPointsGrid.SelectedIndex;
        if (index > 0)
        {
            SelectedPath?.Points.Move(index, index - 1);
        }
    }
    private void WorldPathPoint_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (WorldPathPointsGrid.SelectedItem is WorldPathPoint point)
        {
            WorldStatusText.Text = $"Point: {point.X:0.##}, {point.Y:0.##}, altitude {point.Z:0.##}";
            UpdateAutoPathMode();
        }
    }
    private void WorldAddKeyframe_Click(object sender, RoutedEventArgs e)
    {
        KeyframeActions.Composer.Add(this, SelectedPath);
    }
    private void WorldDeleteKeyframe_Click(object sender, RoutedEventArgs e)
    {
        if (WorldPathKeyframesGrid.SelectedItem is WorldPathKeyframe frame)
        {
            SelectedPath?.Keyframes.Remove(frame);
        }
    }

    private void UserControl_MouseDown(object sender, MouseButtonEventArgs e)
    {
    }
    private void Viewport_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
    }
}






