using HelixToolkit.Wpf.SharpDX;
using RoomDesignerSharpDX.Services;
using System;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using System.Windows;
using CatoriUCLibrary.Views.Room3D;
using System.Windows.Input;

namespace RoomDesignerSharpDX.Views;

public partial class StudioRoomSharpDXUC : UserControl
{
    private bool configuring;
    private bool legacyWorldDrag;
    private ModelVisual3D GeometrySource = null!;
    private ModelDesignerSharpDX.Services.WpfGeometryBridge? bridge;
    private ModelVisual3D SceneChildrenVisual = null!;
    private ModelVisual3D SceneDrawingPreviewVisual = null!;
    private HelixToolkit.Wpf.SphereVisual3D ChildMoveHandle = null!;
    private HelixToolkit.Wpf.SphereVisual3D[] resizeHandles = null!;
    private HelixToolkit.Wpf.TubeVisual3D ChildRotationArc = null!;
    private HelixToolkit.Wpf.ArrowVisual3D ChildRotationArrow = null!;
    private HelixToolkit.Wpf.BoundingBoxVisual3D ChildSelectionBounds = null!;
    private ModelVisual3D ImportedEnvironment = null!;
    private ModelVisual3D SampleEnvironment = null!;
    private ModelVisual3D SampleFurniture = null!;
    private ModelVisual3D SampleDemonstration = null!;
    private TranslateTransform3D CharacterPosition = null!;
    private T GeometryResource<T>(string name) where T : DependencyObject
    {
        return (T)FindResource(name);
    }
    public Room3DEditor Editor { get; } = new();
    public ModelDesignerSharpDX.Services.ModelScene Models { get; }
    public ModelDesignerSharpDX.Services.SceneComponentScene Components { get; }
    public SceneComponentInteraction ComponentInteraction { get; }
    public event Action? Changed;
    public ModelDesignerSharpDX.Views.ModelDesignerSharpDXUC Designer => RoomViewport;
    public ModelDesignerSharpDX.Views.ModelWorldSharpDXUC WorldEditor => RoomNativeEditor;
    public SharpDXRoomInteraction Interaction { get; }
    public SharpDXRoomNavigation Navigation { get; }
    private bool isEditing;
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
            if (RoomNativeEditor is not null)
            {
                RoomNativeEditor.IsEditing = value;
            }
            RoomEditingPanel.Visibility = value && !UsesWorldEditing ? Visibility.Visible : Visibility.Collapsed;
            if (bridge is not null)
            {
                UpdateSelection();
            }
        }
    }
    private bool usesWorldEditing;
    public bool UsesWorldEditing
    {
        get => usesWorldEditing;
        set
        {
            usesWorldEditing = value;
            RoomEditingPanel.Visibility = IsEditing && !value ? Visibility.Visible : Visibility.Collapsed;
        }
    }
    private bool showSampleContent = true;
    public bool ShowSampleContent
    {
        get => showSampleContent;
        set
        {
            showSampleContent = value;
            foreach (var grid in GeometrySource.Children.OfType<HelixToolkit.Wpf.GridLinesVisual3D>())
            {
                double scale = value ? 1 : 0;
                grid.Transform = new ScaleTransform3D(scale, scale, scale);
            }
            UpdateDemonstration();
        }
    }

    public bool ShowInformationOverlay
    {
        get => SceneInformationOverlay.Visibility == Visibility.Visible;
        set => SceneInformationOverlay.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
    }
    public event Action<long>? SceneTransitionRequested;
    public static readonly DependencyProperty SceneDefinitionJsonProperty = DependencyProperty.Register(nameof(SceneDefinitionJson), typeof(string), typeof(StudioRoomSharpDXUC), new PropertyMetadata("", DefinitionChanged));

    public string SceneDefinitionJson
    {
        get => (string)GetValue(SceneDefinitionJsonProperty);
        set => SetValue(SceneDefinitionJsonProperty, value);
    }
    public static readonly DependencyProperty ModelPathProperty = DependencyProperty.Register(nameof(ModelPath), typeof(string), typeof(StudioRoomSharpDXUC), new PropertyMetadata("", ModelConfigurationChanged));
    public static readonly DependencyProperty SourceYUpProperty = DependencyProperty.Register(nameof(SourceYUp), typeof(bool), typeof(StudioRoomSharpDXUC), new PropertyMetadata(true, ModelConfigurationChanged));

    public string ModelPath
    {
        get => (string)GetValue(ModelPathProperty);
        set => SetValue(ModelPathProperty, value);
    }

    public bool SourceYUp
    {
        get => (bool)GetValue(SourceYUpProperty);
        set => SetValue(SourceYUpProperty, value);
    }

    public Model3DGroup? SceneModel => ImportedEnvironment.Content as Model3DGroup;
    public string ModelStatus => ModelStatusText.Text;

    public StudioRoomSharpDXUC()
    {
        InitializeComponent();
        Models = new ModelDesignerSharpDX.Services.ModelScene(RoomViewport);
        Components = new ModelDesignerSharpDX.Services.SceneComponentScene(RoomViewport, Models);
        Components.KioskPurchaseRequested += PurchaseSceneKiosk;
        ComponentInteraction = new SceneComponentInteraction(this);
        ComponentInteraction.Status += message => ModelStatusText.Text = message;
        Components.Changed += () => Changed?.Invoke();
        Editor.Changed += () => Changed?.Invoke();
        Models.Changed += () => Changed?.Invoke();
        GeometrySource = (ModelVisual3D)FindResource("RoomGeometrySource");
        SceneChildrenVisual = GeometryResource<ModelVisual3D>("SceneChildrenVisual");
        SceneDrawingPreviewVisual = GeometryResource<ModelVisual3D>("SceneDrawingPreviewVisual");
        resizeHandles = Enumerable.Range(0, 8).Select(index => GeometryResource<HelixToolkit.Wpf.SphereVisual3D>("ResizeHandle" + index)).ToArray();
        ChildMoveHandle = GeometryResource<HelixToolkit.Wpf.SphereVisual3D>("ChildMoveHandle");
        ChildRotationArc = GeometryResource<HelixToolkit.Wpf.TubeVisual3D>("ChildRotationArc");
        ChildRotationArrow = GeometryResource<HelixToolkit.Wpf.ArrowVisual3D>("ChildRotationArrow");
        ChildSelectionBounds = GeometryResource<HelixToolkit.Wpf.BoundingBoxVisual3D>("ChildSelectionBounds");
        ImportedEnvironment = GeometryResource<ModelVisual3D>("ImportedEnvironment");
        SampleEnvironment = GeometryResource<ModelVisual3D>("SampleEnvironment");
        SampleFurniture = GeometryResource<ModelVisual3D>("SampleFurniture");
        SampleDemonstration = GeometryResource<ModelVisual3D>("SampleDemonstration");
        CharacterPosition = GeometryResource<TranslateTransform3D>("CharacterPosition");
        SceneChildrenVisual.Content = Editor.Root;
        SceneDrawingPreviewVisual.Content = Editor.Preview;
        Interaction = new SharpDXRoomInteraction(RoomViewport, Editor, hit => bridge?.ResolveHit(hit));
        Navigation = new SharpDXRoomNavigation(RoomViewport.Viewport);
        InitializeInspection();
        InitializeActionZones();
        RoomNativeEditor.AttachDesigner(Designer, ActionZones);
        RoomNativeEditor.IsEditing = IsEditing;
        NativeWorldEditor = RoomNativeEditor;
        SceneWorldPathBinding.Configure(RoomNativeEditor);
        UsesWorldEditing = true;
        RoomNativeEditor.Models.Changed += () => Changed?.Invoke();
        RoomNativeEditor.Models.SelectionChanged += () =>
        {
            if (RoomNativeEditor.Models.Selected is not null)
            {
                Editor.Select(null);
                Models.Select(null);
                Components.Select(null);
            }
        };
        RoomNativeEditor.Paths.Changed += () => Changed?.Invoke();
        RoomNativeEditor.PartsChanged += () => Changed?.Invoke();
        IsEditing = false;
        Unloaded += (_, _) => ExitRoom();
        Interaction.Status += message => ModelStatusText.Text = message;
        Interaction.Changed += () => Changed?.Invoke();
        Editor.SceneRequested += id => SceneTransitionRequested?.Invoke(id);
        Editor.Models.CollectionChanged += (_, _) => UpdateDemonstration();
        Editor.Lines.CollectionChanged += (_, _) => UpdateDemonstration();
        Editor.Hotspots.CollectionChanged += (_, _) => UpdateDemonstration();
        Interaction.IsMoveHandle = model => ReferenceEquals(ChildMoveHandle.Content, model);
        Interaction.IsRotationHandle = model => ReferenceEquals(ChildRotationArc.Content, model) || ReferenceEquals(ChildRotationArrow.Content, model);
        Interaction.IsResizeHandle = model => Handles.Any(handle => ReferenceEquals(handle.Content, model));
        Editor.SelectionChanged += EditorInspectionSelectionChanged;
        Editor.Root.Changed += (_, _) => UpdateSelection();
        Editor.Preview.Changed += (_, _) => bridge?.Synchronize();
        bridge = new ModelDesignerSharpDX.Services.WpfGeometryBridge(GeometrySource);
        RoomViewport.AddObject(bridge.Root);
        Loaded += (_, _) =>
        {
            ReloadModel();
            ReloadDefinition(preserveRuntimeWorld: !IsEditing && string.IsNullOrWhiteSpace(SceneDefinitionJson) && WorldEditor.Models.Items.Count > 0);
            bridge?.Synchronize();
            RestoreDesignCamera();
        };
        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible)
            {
                ComponentInteraction.Cancel();
                ExitRoom();
                Interaction.Cancel();
                Editor.Stop();
            }
        };
    }

    private HelixToolkit.Wpf.SphereVisual3D[] Handles => resizeHandles;

    private void UpdateSelection()
    {
        var bounds = IsEditing && !Navigation.IsInside ? Editor.SelectedBounds : Rect3D.Empty;
        ChildSelectionBounds.BoundingBox = bounds;
        UpdateRotationHandle(bounds);
        double size = bounds.IsEmpty ? 0 : Math.Max(bounds.SizeX, Math.Max(bounds.SizeY, bounds.SizeZ));
        ChildMoveHandle.Radius = bounds.IsEmpty ? 0 : Math.Max(.09, size * .035);
        if (!bounds.IsEmpty)
        {
            ChildMoveHandle.Center = new Point3D(bounds.X + bounds.SizeX / 2, bounds.Y + bounds.SizeY / 2, bounds.Z + bounds.SizeZ + Math.Max(.2, size * .14));
        }
        for (int i = 0; i < Handles.Length; i++)
        {
            Handles[i].Radius = bounds.IsEmpty ? 0 : Math.Max(0.06, Math.Max(bounds.SizeX, Math.Max(bounds.SizeY, bounds.SizeZ)) * 0.045);
            if (!bounds.IsEmpty)
            {
                Handles[i].Center = new Point3D(bounds.X + ((i & 1) == 0 ? 0 : bounds.SizeX), bounds.Y + ((i & 2) == 0 ? 0 : bounds.SizeY), bounds.Z + ((i & 4) == 0 ? 0 : bounds.SizeZ));
            }
        }
        RefreshInspection();
        bridge?.Synchronize();
    }

    private void UpdateRotationHandle(Rect3D bounds)
    {
        var path = new System.Windows.Media.Media3D.Point3DCollection();
        if (bounds.IsEmpty)
        {
            ChildRotationArc.Path = path;
            ChildRotationArrow.Visible = false;
            return;
        }
        double size = Math.Max(bounds.SizeX, Math.Max(bounds.SizeY, bounds.SizeZ));
        double radius = Math.Max(0.25, size * 0.18);
        double z = bounds.Z + bounds.SizeZ + Math.Max(0.2, size * 0.14);
        double x = bounds.X + bounds.SizeX / 2;
        double y = bounds.Y + bounds.SizeY / 2;
        for (int index = 0; index <= 32; index++)
        {
            double angle = (-50 + index * 260.0 / 32) * Math.PI / 180;
            path.Add(new Point3D(x + radius * Math.Cos(angle), y + radius * Math.Sin(angle), z));
        }
        ChildRotationArc.Diameter = Math.Max(0.045, radius * 0.16);
        ChildRotationArc.Path = path;
        ChildRotationArrow.Diameter = Math.Max(0.065, radius * 0.22);
        ChildRotationArrow.Point1 = path[path.Count - 4];
        ChildRotationArrow.Point2 = path[path.Count - 1];
        ChildRotationArrow.Visible = true;
    }

    private void Room_DragLeave(object sender, DragEventArgs e)
    {
        ChildDragIndicator.Visibility = Visibility.Collapsed;
    }

    private static void DefinitionChanged(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        var scene = (StudioRoomSharpDXUC)target;
        if (scene.IsLoaded)
        {
            scene.ReloadDefinition();
        }
    }

    public void ReloadDefinition()
    {
        ReloadDefinition(false);
    }

    private void ReloadDefinition(bool preserveRuntimeWorld)
    {
        ExitRoom();
        Interaction.Cancel();
        Editor.Load(SceneDefinitionJson);
        if (IsEditing)
        {
            ComponentInteraction.Cancel();
            Models.Load(ModelDesignerSharpDX.Services.ModelSceneDocument.ReadModels(SceneDefinitionJson));
            Components.Load(ModelDesignerSharpDX.Services.SceneComponentDocument.Read(SceneDefinitionJson));
        }
        ActionZones.Load(ModelDesignerSharpDX.Services.ActionZoneDocument.Read(SceneDefinitionJson));
        if (!preserveRuntimeWorld)
        {
            WorldEditor.Models.Load(ModelDesignerSharpDX.Services.SceneWorldDocument.ReadModels(SceneDefinitionJson));
            WorldEditor.LoadPaths(ModelDesignerSharpDX.Parts.Part3DSceneDocument.Write(ModelDesignerSharpDX.Services.SceneWorldDocument.ReadPaths(SceneDefinitionJson), ModelDesignerSharpDX.Parts.Part3DSceneDocument.Read(SceneDefinitionJson)));
        }
        if (Editor.LoadWarnings.Length > 0)
        {
            ModelStatusText.Text = Editor.LoadWarnings;
        }
    }

    private void UpdateDemonstration()
    {
        SetSampleVisible(ImportedEnvironment.Content is null);
        double scale = ShowSampleContent && Editor.Models.Count + Editor.Lines.Count + Editor.Hotspots.Count == 0 ? 1 : 0;
        SampleDemonstration.Transform = new ScaleTransform3D(scale, scale, scale);
        bridge?.Synchronize();
    }

    private void Room_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (ActionZones.Click(e.GetPosition(RoomViewport.Viewport)))
        {
            e.Handled = true;
            return;
        }
        if (UsesWorldEditing && !Interaction.IsDrawing && !Navigation.IsInside && NativeWorldEditor is { } native)
        {
            if (native.TryHandleScenePathInput(e))
            {
                return;
            }
            var nearest = RoomViewport.Viewport.FindHits(e.GetPosition(RoomViewport.Viewport)).OrderBy(hit => hit.Distance).FirstOrDefault();
            if (native.Models.FindHit(nearest?.ModelHit) is not null)
            {
                return;
            }
        }
        if (UsesWorldEditing && NativeWorldEditor is { } nativeSelection)
        {
            nativeSelection.Models.Select(null);
        }
        if (UsesWorldEditing && ComponentInteraction.Begin(e.GetPosition(RoomViewport.Viewport), IsEditing))
        {
            Interaction.Cancel();
            if (ComponentInteraction.IsDragging)
            {
                RoomViewport.CaptureMouse();
            }
            e.Handled = true;
            return;
        }
        if (UsesWorldEditing && !Navigation.IsInside)
        {
            legacyWorldDrag = Interaction.MouseDown(e.GetPosition(RoomViewport.Viewport), IsEditing, e.ClickCount);
            if (legacyWorldDrag)
            {
                RoomViewport.CaptureMouse();
                e.Handled = true;
            }
            return;
        }
        try
        {
            var pointer = e.GetPosition(RoomViewport.Viewport);
            if (InspectionDown(e))
            {
                return;
            }
            if (!Navigation.IsInside && !Interaction.IsDrawing && ComponentInteraction.Begin(pointer, IsEditing))
            {
                Interaction.Cancel();
                Editor.Select(null);
                if (ComponentInteraction.IsDragging)
                {
                    RoomViewport.CaptureMouse();
                }
                e.Handled = true;
                return;
            }
            Components.Select(null);
            Models.Select(null);
            e.Handled = Interaction.MouseDown(pointer, IsEditing, e.ClickCount);
            if (e.Handled && IsEditing)
            {
                RoomViewport.CaptureMouse();
            }
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ModelStatusText.Text = exception.Message;
            e.Handled = true;
        }
    }

    public bool CanDropChild(IDataObject data, Point point, DragDropEffects allowed = DragDropEffects.Move)
    {
        return IsEditing && !Navigation.IsInside && SharpDXRoomDropPlacement.CanDrop(Editor, RoomViewport.Viewport, data, point, allowed);
    }

    public bool DropChild(IDataObject data, Point point, DragDropEffects allowed = DragDropEffects.Move)
    {
        if (!CanDropChild(data, point, allowed))
        {
            return false;
        }
        Interaction.Cancel();
        bool placed = SharpDXRoomDropPlacement.Drop(Editor, RoomViewport.Viewport, data, point, allowed);
        if (placed)
        {
            ModelStatusText.Text = "Placed " + Editor.SelectedModel?.Name + ". Left-drag the model to move it; Save retains its position.";
        }
        return placed;
    }

    private void Room_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = CanDropChild(e.Data, e.GetPosition(RoomViewport.Viewport), e.AllowedEffects) ? (e.Data.GetDataPresent("Catori.RoomVisualType") ? DragDropEffects.Copy : DragDropEffects.Move) : DragDropEffects.None;
        var pointer = e.GetPosition(this);
        ChildDragIndicator.Margin = new Thickness(Math.Max(0, Math.Min(ActualWidth - 350, pointer.X + 20)), Math.Max(0, Math.Min(ActualHeight - 65, pointer.Y + 20)), 0, 0);
        string name = e.Data.GetData("Catori.RoomVisualType") is string visualType ? visualType.Split('.').Last() : Editor.SelectedModel?.Name ?? "object";
        ChildDragLabel.Text = e.Effects == DragDropEffects.None ? "Move onto the room floor to place" : "Release to place " + name;
        ChildDragIndicator.Visibility = Visibility.Visible;
        e.Handled = true;
    }

    private void Room_Drop(object sender, DragEventArgs e)
    {
        ChildDragIndicator.Visibility = Visibility.Collapsed;
        e.Effects = DropChild(e.Data, e.GetPosition(RoomViewport.Viewport), e.AllowedEffects) ? (e.Data.GetDataPresent("Catori.RoomVisualType") ? DragDropEffects.Copy : DragDropEffects.Move) : DragDropEffects.None;
        e.Handled = true;
    }

    private void Room_MouseMove(object sender, MouseEventArgs e)
    {
        if (ActionZones.IsDrawing)
        {
            ActionZones.Move(e.GetPosition(RoomViewport.Viewport));
            e.Handled = true;
            return;
        }
        if (UsesWorldEditing && e.LeftButton == MouseButtonState.Pressed && ComponentInteraction.IsDragging)
        {
            ComponentInteraction.Move(e.GetPosition(RoomViewport.Viewport));
            e.Handled = true;
            return;
        }
        if (UsesWorldEditing && !Navigation.IsInside)
        {
            if (legacyWorldDrag || Interaction.IsDrawing)
            {
                Interaction.MouseMove(e.GetPosition(RoomViewport.Viewport), IsEditing && e.LeftButton == MouseButtonState.Pressed);
                e.Handled = true;
            }
            return;
        }
        if (InspectionMove(e))
        {
            return;
        }
        if (Navigation.IsInside)
        {
            Navigation.Look(e.GetPosition(RoomViewport));
            e.Handled = true;
            return;
        }
        if (e.LeftButton == MouseButtonState.Pressed && ComponentInteraction.Move(e.GetPosition(RoomViewport.Viewport)))
        {
            e.Handled = true;
            return;
        }
        Interaction.MouseMove(e.GetPosition(RoomViewport.Viewport), IsEditing && e.LeftButton == MouseButtonState.Pressed);
    }

    private void Room_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (UsesWorldEditing && ComponentInteraction.IsDragging)
        {
            ComponentInteraction.End(e.GetPosition(RoomViewport.Viewport));
            RoomViewport.ReleaseMouseCapture();
            e.Handled = true;
            return;
        }
        if (UsesWorldEditing)
        {
            if (legacyWorldDrag)
            {
                legacyWorldDrag = false;
                Interaction.EndDrag();
                RoomViewport.ReleaseMouseCapture();
                e.Handled = true;
            }
            return;
        }
        inspection.EndPan();
        ComponentInteraction.End(e.GetPosition(RoomViewport.Viewport));
        Interaction.EndDrag();
        RoomViewport.ReleaseMouseCapture();
    }

    private void Room_LostCapture(object sender, MouseEventArgs e)
    {
        legacyWorldDrag = false;
        inspection.EndPan();
        ComponentInteraction.Cancel();
        Interaction.EndDrag();
        Navigation.EndLook();
    }

    private void Room_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (NativeWorldEditor?.HandleObjectClipboardKey(e) == true)
        {
            return;
        }

        if (!e.Handled && IsEditing && e.Key == Key.Delete && !ModelDesignerSharpDX.Services.SceneDeleteInput.IsEditingText()
            && (Components.Selected is not null || Models.Selected is not null || Editor.SelectedModel is not null))
        {
            RoomDelete_Click(this, e);
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Escape && ActionZones.IsDrawing)
        {
            ActionZones.CancelDrawing();
            e.Handled = true;
            return;
        }
        if (Navigation.IsInside)
        {
            if (e.Key == Key.Escape)
            {
                ExitRoom();
            }
            else
            {
                Navigation.SetKey(e.Key, true);
            }
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Escape && Interaction.IsDrawing)
        {
            Interaction.Cancel();
            RoomViewport.ReleaseMouseCapture();
            e.Handled = true;
        }
    }

    public void EnterRoom()
    {
        if (!IsEditing || Navigation.IsInside)
        {
            return;
        }
        var room = Editor.SelectedModel ?? throw new InvalidOperationException("Select a Room3D object first.");
        Interaction.Cancel();
        Editor.Stop();
        RoomViewport.ReleaseMouseCapture();
        Navigation.Enter(room);
        UpdateSelection();
        ModelStatusText.Text = "Inside room: WASD to move, right-drag to look. Exit Room or Escape returns to Design Mode.";
    }

    public void ExitRoom()
    {
        if (!Navigation.IsInside)
        {
            return;
        }
        Navigation.Exit();
        UpdateSelection();
        ModelStatusText.Text = "Design Mode: left-drag objects, blue handles resize, orange handle rotates. Right-drag orbits.";
    }

    private void Room_PreviewKeyUp(object sender, KeyEventArgs e)
    {
        if (Navigation.IsInside)
        {
            Navigation.SetKey(e.Key, false);
            e.Handled = true;
        }
    }

    private void Room_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (Navigation.IsInside)
        {
            Navigation.ClearInput();
        }
    }

    private void Interior_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!Navigation.IsInside)
        {
            return;
        }
        RoomViewport.Focus();
        if (e.ChangedButton == MouseButton.Right)
        {
            Navigation.BeginLook(e.GetPosition(RoomViewport));
            RoomViewport.CaptureMouse();
        }
        e.Handled = true;
    }

    private void Interior_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (Navigation.IsInside)
        {
            Navigation.EndLook();
            RoomViewport.ReleaseMouseCapture();
            e.Handled = true;
        }
    }

    private void Interior_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Navigation.IsInside)
        {
            e.Handled = true;
        }
    }

    public void ConfigureModel(string path, bool sourceYUp)
    {
        configuring = true;
        try
        {
            SetCurrentValue(ModelPathProperty, path);
            SetCurrentValue(SourceYUpProperty, sourceYUp);
        }
        finally
        {
            configuring = false;
        }
        if (IsLoaded)
        {
            ReloadModel();
        }
    }

    private static void ModelConfigurationChanged(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        var scene = (StudioRoomSharpDXUC)target;
        if (scene.IsLoaded && !scene.configuring)
        {
            scene.ReloadModel();
        }
    }

    private void ReloadModel()
    {
        ImportedEnvironment.Content = null;
        SetSampleVisible(true);
        ModelStatusText.Text = "Sample room (no OBJ selected)";
        if (string.IsNullOrWhiteSpace(ModelPath))
        {
            return;
        }
        try
        {
            var loader = new Room3DModelLoader();
            ImportedEnvironment.Content = loader.Load(ModelPath, SourceYUp, 8);
            SetSampleVisible(false);
            ModelStatusText.Text = System.IO.Path.GetFileName(ModelPath) + (loader.MaterialWarning is null ? "" : " Â· " + loader.MaterialWarning);
        }
        catch (Exception exception) when (exception is System.IO.IOException or ArgumentException or InvalidOperationException or FormatException or NotSupportedException)
        {
            ModelStatusText.Text = "Unable to load OBJ; showing sample room. " + exception.Message;
        }
    }

    private void SetSampleVisible(bool visible)
    {
        double scale = ShowSampleContent && visible && !Editor.Models.Any(model => model.VisualType == RoomVisualCatalog.RoomType) ? 1 : 0;
        SampleEnvironment.Transform = new ScaleTransform3D(scale, scale, scale);
        SampleFurniture.Transform = new ScaleTransform3D(scale, scale, scale);
        bridge?.Synchronize();
    }

    public Point3D ActorPosition => new(CharacterPosition.OffsetX, CharacterPosition.OffsetY, CharacterPosition.OffsetZ);

    public void SetActorPosition(Point3D position)
    {
        if (!double.IsFinite(position.X) || !double.IsFinite(position.Y) || !double.IsFinite(position.Z))
        {
            throw new ArgumentOutOfRangeException(nameof(position), "Position must contain finite coordinates.");
        }
        CharacterPosition.OffsetX = position.X;
        CharacterPosition.OffsetY = position.Y;
        CharacterPosition.OffsetZ = position.Z;
    }

    public string SaveDefinition()
    {
        return ModelDesignerSharpDX.Parts.Part3DSceneDocument.Write(ModelDesignerSharpDX.Services.SceneWorldDocument.Write(ModelDesignerSharpDX.Services.SceneDesignCameraDocument.Write(ModelDesignerSharpDX.Services.ActionZoneDocument.Write(ModelDesignerSharpDX.Services.SceneComponentDocument.Write(ModelDesignerSharpDX.Services.ModelSceneDocument.WriteModels(Editor.Save(), Models.Items), Components.Items), ActionZones.Items), ActionZones.Camera.Capture()), WorldEditor.Models.Items, WorldEditor.Paths.Items), WorldEditor.Parts.Capture(), WorldEditor.Models.Items);
    }

    public void ResetScene()
    {
        SetActorPosition(new Point3D(-2.5, 0, 0));
    }
}




