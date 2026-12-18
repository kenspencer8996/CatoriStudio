using System.Windows;
using System.Windows.Controls;
using ModelDesignerSharpDX.Services;

namespace ModelDesignerSharpDX.Views;

public partial class ModelWorldSharpDXUC
{
    private ModelDesignerSharpDXUC EditorViewer = null!;
    private bool worldDisposed;
    private bool showToolButtons = true;
    public bool ShowToolButtons
    {
        get => showToolButtons;
        set
        {
            showToolButtons = value;
            WorldToolsButton.Visibility = value && IsEditing ? Visibility.Visible : Visibility.Collapsed;
            WorldPathsButton.Visibility = value && (IsEditing || Paths.Items.Count > 0) ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    public void CloseToolPanels()
    {
        WorldToolsPopup.IsOpen = false;
        WorldPathsPanel.Visibility = Visibility.Collapsed;
        drawingPath = false;
        EditorViewer.Viewport.Cursor = null;
        keyframeEditing.End();
        wholePathDrag.End();
        EndPathPointDrag();
        Interaction.End();
        if (EditorViewer.IsMouseCaptured)
        {
            EditorViewer.ReleaseMouseCapture();
        }
    }

    public void TogglePathsPanel()
    {
        WorldToolsPopup.IsOpen = false;
        WorldPathsPanel.Visibility = WorldPathsPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        drawingPath = false;
        EditorViewer.Viewport.Cursor = null;
        UpdateAutoPathMode();
    }

    public void OpenPathsPanel()
    {
        WorldToolsPopup.IsOpen = false;
        WorldPathsPanel.Visibility = Visibility.Visible;
        drawingPath = false;
        EditorViewer.Viewport.Cursor = null;
        UpdateAutoPathMode();
    }

    public void OpenWidgetsPanel(UIElement? placementTarget = null)
    {
        if (IsEditing)
        {
            WorldToolsPopup.PlacementTarget = placementTarget ?? this;
            WorldToolsPopup.IsOpen = true;
        }
    }

    /// <summary>Use the same world tools on an existing scene viewport.</summary>
    public void AttachDesigner(ModelDesignerSharpDXUC designer)
    {
        AttachDesigner(designer, null);
    }

    public void AttachDesigner(ModelDesignerSharpDXUC designer, ActionZoneEditor? zones)
    {
        if (ReferenceEquals(EditorViewer, designer))
        {
            return;
        }
        if (Models.Items.Count > 0 || Paths.Items.Count > 0)
        {
            throw new InvalidOperationException("Attach the scene viewport before loading world content.");
        }
        bool editing = IsEditing;
        DetachEditorContext();
        EditorViewer = designer;
        hasFramedWorld = true;
        WorldViewer.Visibility = Visibility.Collapsed;
        Models = new ModelWorld(EditorViewer);
        Streets.Bind();
        OwnedPaths.Bind();
        PathInteractions.Bind();
        Interaction = new ModelWorldInteraction(EditorViewer.Viewport, Models);
        EditorViewer.AddObject(handles);
        selectionHighlights.Attach(EditorViewer);
        Interaction.Handles = handles;
        WorldModelsGrid.ItemsSource = Models.Items;
        InitializePaths();
        InitializeInspection();
        InitializeActionZones(zones);
        EditorViewer.ToolTip = FindResource("WorldPathJointToolTipResource");
        EditorViewer.PreviewMouseLeftButtonDown += World_MouseDown;
        EditorViewer.PreviewMouseMove += World_MouseMove;
        EditorViewer.PreviewMouseLeftButtonUp += World_MouseUp;
        EditorViewer.LostMouseCapture += World_LostCapture;
        EditorViewer.PreviewMouseRightButtonDown += World_RightMouseDown;
        EditorViewer.PreviewMouseRightButtonUp += World_RightMouseUp;
        EditorViewer.MouseLeave += World_MouseLeave;
        EditorViewer.Viewport.CameraChanged += PathCamera_Changed;
        EditorViewer.Viewport.CameraChanged += HandlesCamera_Changed;
        EditorViewer.Viewport.SizeChanged += HandlesViewport_SizeChanged;
        Models.SelectionChanged += SelectionChanged;
        Models.TransformChanged += UpdateHandles;
        IsEditing = editing;
    }

    private void DetachEditorContext()
    {
        DetachActionZones();
        EditorViewer.Viewport.CameraChanged -= PathCamera_Changed;
        EditorViewer.Viewport.CameraChanged -= HandlesCamera_Changed;
        EditorViewer.Viewport.SizeChanged -= HandlesViewport_SizeChanged;
        EditorViewer.Viewport.PreviewMouseDown -= Viewport_PreviewMouseDown;
        if (!ReferenceEquals(EditorViewer, WorldViewer))
        {
            EditorViewer.PreviewMouseLeftButtonDown -= World_MouseDown;
            EditorViewer.PreviewMouseMove -= World_MouseMove;
            EditorViewer.PreviewMouseLeftButtonUp -= World_MouseUp;
            EditorViewer.LostMouseCapture -= World_LostCapture;
            EditorViewer.PreviewMouseRightButtonDown -= World_RightMouseDown;
            EditorViewer.PreviewMouseRightButtonUp -= World_RightMouseUp;
            EditorViewer.MouseLeave -= World_MouseLeave;
        }
        Paths.Changed -= PathsChanged;
        Models.SelectionChanged -= SelectionChanged;
        Models.TransformChanged -= UpdateHandles;
        Models.Changed -= StopForModelEdit;
        Parts.Dispose();
        Playback.Changed -= RefreshSelectionHighlights;
        Playback.Dispose();
        InternalPaths.Dispose();
        Interaction.End();
        Models.Dispose();
        selectionHighlights.Detach(EditorViewer);
        EditorViewer.RemoveObject(handles);
        EditorViewer.RemoveObject((HelixToolkit.Wpf.SharpDX.GroupModel3D)FindResource("WorldPathVisuals"));
        EditorViewer.RemoveObject((HelixToolkit.Wpf.SharpDX.TopMostGroup3D)FindResource("WorldPathSelectionVisuals"));
        EditorViewer.RemoveObject((HelixToolkit.Wpf.SharpDX.GroupModel3D)FindResource("WorldInspectionVisuals"));
    }
}
