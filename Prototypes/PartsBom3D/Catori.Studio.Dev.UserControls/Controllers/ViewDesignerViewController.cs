using CatoriUCLibrary.Views;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.Data.Objects;
using Catori.Studio.Dev.UserControls.Controllers.Helpers;
using Catori.Studio.Dev.UserControls.Objects;
using Catori.Studio.Dev.UserControls.Objects.Args;
using Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
using Catori.Studio.Dev.UserControls.ViewModels;
using Catori.Studio.Dev.UserControls.Views;
using CatoriApp.Core.Objects.Production;
using CatoriApp.Game.Objects.AnimationOnPath;
using CatoriShared.AnimationHelpers;
using CatoriUCLibrary;
using CatoriUCLibrary.Views.FactoryControls;
using CatoriUCLibrary.Views.Person;
using CatoriUCLibrary.Views.RobotArm;
using CatoriUCLibrary.Views.Tickets;
using CatoriUCLibrary.Views.VisualParts;
using CommunityToolkit.Mvvm.Messaging;
using ViewDesignerData.Data;
using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.Models;
using ViewDesignerUserControls.Objects.Enums;
using ViewDesignerUserControls.Objects.GeometryTools;
using ViewDesignerUserControls.Services;
using ViewDesignerUserControls.Views;
using ViewDesignerUserControls.Views.GenericLabels;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Brushes = System.Windows.Media.Brushes;
using Point = System.Windows.Point;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    internal const string AvatarDragFormat = "CatoriStudio.Avatar";
    private readonly ViewDesignerView _view;
    private readonly Cursor _mainCursor;
    private readonly Dictionary<UIZoneTypes, int> _zoneNameCounters = new();
    private UIObjectSizingToolbarUC? _sizePanel;
    private GeoetryTypeEnum _currentGeometryType = GeoetryTypeEnum.NotSet;
    //private UIZoneTypes _currentZoneType = UIZoneTypes.None;
    private readonly AirplaneUCHelper _airplaneHelper;

    private System.Windows.Point _startPoint;
    private RectangleHelper _rectangleHelper;
    private Polyline? _currentPolyline;
    private List<Ellipse> _markers = new List<Ellipse>();
    PolygonHelper _polygonHelper;
    PathHelperwithCurves _pathHelper;
    SceneGeometryRepository viewDesignerRepository;
    ViewService locationService;
    public ObservableCollection<SceneGeometryViewModel> sceneGeometrys = new();
    long _locationId;
    TextBlock pointblock = new TextBlock();
    private System.Windows.Shapes.Path? _previewPath;
    private SceneGeometryViewModel? _activeDrawingItem;
    private SceneGeometryViewModel? _drawingLayoutItem;
    private bool _isDrawingSegment;
    private bool _isLoading;
    private bool _isDirty;
    private bool _isDrawingEnabled;
    private readonly Dictionary<long, List<UIElement>> _renderedShapeVisuals = [];
    private readonly Dictionary<RoboticArmUC, bool> _robotDragStates = [];
    private readonly Dictionary<AirplaneUC, bool> _airplaneDragStates = [];
    public RobotResizeAdorner? _robotResizeAdorner;
    public RoboticArmUC? _selectedRobot;
    private RobotResizeAdorner? _panelResizeAdorner;
    private FactoryControlPanelUC? _selectedFactoryPanel;
    private RobotResizeAdorner? _personResizeAdorner;
    private PersonUC? _selectedPerson;
    private RobotResizeAdorner? _airplaneResizeAdorner;
    private AirplaneUC? _selectedAirplane;
    public bool _showLayoutLabels = true;
    public readonly Dictionary<long, System.Windows.Shapes.Path> _renderedPathVisuals = [];
    public readonly Dictionary<long, List<Ellipse>> _renderedPathHandles = [];
    public readonly Dictionary<long, GenericLabelUC> _renderedPathLabels = [];
    private readonly List<Shape> _renderedPathConnections = [];
    internal PathNodeDragInfo? _draggedPathNode;
    private PathConnectionDragInfo? _draggedPathConnection;
    private Line? _connectionPreviewLine;
    private Window? _hostWindow;
    private string? _cleanWindowTitle;
    private PlayerHelper player;
    internal PlayerHelper Playback => player;
    public string PolygonPointsLabel = "";
    private System.Windows.Point _lastPathPoint;
    public SceneGeometryViewModel? _selectedGeometry;
    private SceneGeometryViewModel? _lastDrawableLayoutItem;
    private ViewModel _location;
    private List<string> ColorsList = new List<string>();
    DragManager _dragManager;
    List<GenericTestUC> _testUCs = new List<GenericTestUC>();
    private readonly StudioDesignerSettings _designerSettings = StudioDesignerSettingsStore.Load();
    private ScenePartAssignmentService _assignments = new ScenePartAssignmentService();   
    GenericTestUC testuc;
    RobotHelper robotHelper;
    private long _layoutsceneid = 0;
    /// <summary>
    /// Initializes the designer controller, repositories, drawing helpers, drag manager, path-change handling, test controls, and robot-added messaging.
    /// </summary>
    public ViewDesignerViewController(ViewDesignerView view, ViewModel location)
    {
        _view = view;
        _view.Scene3DPreview.Changed += MarkDirty;
        _view.Scene3DPreview.PlaybackChanged += _view.RefreshPlaybackDiagnostics;
        _view.Scene3DPreview.SceneTransitionRequested += id => TransitionToSceneForPlayback(id);
        robotHelper = new RobotHelper(view, this);
        _airplaneHelper = new AirplaneUCHelper(view);
        player = new PlayerHelper(view, this);
        _dragManager = GloalDesigner.GetDragmanager(_view.DesignCanvas);
        _location = location;
        ColorsList = ColorsHelper.GetColorsList(); // Remove or comment out until implemented
        viewDesignerRepository = new SceneGeometryRepository();
        locationService = new ViewService();
        _view.LayoutItemsComboBox.DisplayMemberPath = "ItemName";
        _view.LayoutItemsComboBox.SelectedValuePath = "ViewId";
        _polygonHelper = new PolygonHelper(view);
        _rectangleHelper = new RectangleHelper(view);
        _mainCursor = view.Cursor;
        _view.StartDrawingMenuItem.IsEnabled = false;
        _view.CompleteDrawingMenuItem.IsEnabled = false;
        pointblock.MouseLeftButtonUp += (s, e) =>
        {
            Clipboard.SetText(pointblock.Text);
        };
        _pathHelper = new PathHelperwithCurves(_view);
        _pathHelper.ConstrainDrawingPoint = ClampToContainer;
        _pathHelper.PathChanged += item =>
        {
            if (IsPathLayoutItem(item) && !LayoutItemPathSetSerializer.IsPathSet(item.ItemDataJson))
                UpdateActivePathData(item, item.ItemDataJson ?? string.Empty);
            EnsureDeferredPathStart(item);
            player.RenderPathVisual(item);
            MarkDirty();
        };
        testuc = new GenericTestUC();
        SetupTestUCs();
        //_view.DesignCanvas.Children.Add(testuc);
        WeakReferenceMessenger.Default.Register<RobotAddedMessage>(this, (r, m) =>
        {
            try
            {
                RobotAddedMessage receiverobotmessage = m;
                robotHelper.AddRobot(receiverobotmessage);
            }
            catch (Exception ex)
            {

                throw;
            }
        });
    }
    //public void AddLayoutItemMaintenanceMenuItems(ContextMenu menu, SceneGeometryViewModel item, bool allowReplace)
    //{
    //    var replaceItem = new MenuItem { Header = "Replace / Redraw Visual...", IsEnabled = allowReplace };
    //    var deleteItem = new MenuItem { Header = string.Equals(item.ItemType, "Path", StringComparison.OrdinalIgnoreCase) ? "Delete Path..." : "Delete Layout Item...", Foreground = Brushes.DarkRed };
    //    replaceItem.Click += (_, _) => ReplaceLayoutItemVisual(item);
    //    deleteItem.Click += (_, _) => DeleteLayoutItem(item);
    //    menu.ScreenGeometrys.Add(replaceItem);
    //    menu.ScreenGeometrys.Add(deleteItem);
    //}
    /// <summary>
    /// Sets p test ucs.
    /// </summary>
    private void SetupTestUCs()
    {
        _testUCs = new List<GenericTestUC>();
        for (int i = 0; i < 15; i++)
        {
            GenericTestUC testuc = new GenericTestUC();
            _testUCs.Add(testuc);
        }
    }
   
       




    /// <summary>
    /// Loads layout items settings.
    /// </summary>
    public void LoadGeometrySettings(long locationid)
    {
        LoadSceneGeometry(locationid);
        _view.LayoutItemsComboBox.DisplayMemberPath = "ItemName";
        _view.LayoutItemsComboBox.SelectedValuePath = "SceneGeometryId";
        _view.LayoutItemsComboBox.ItemsSource = sceneGeometrys;
        _view.LayoutItemsComboBox.ItemsSource = sceneGeometrys;
        robotHelper.sceneGeometrys = sceneGeometrys;
        RestoreLastSelection();
    }

    private StudioViewDesignerSettings CurrentDesignerSettings
    {
        get
        {
            if (!_designerSettings.Views.TryGetValue(_locationId, out var settings))
                _designerSettings.Views[_locationId] = settings = new StudioViewDesignerSettings();
            return settings;
        }
    }

    /// <summary>
    /// Performs the controller operation 'Restore Last Selection'.
    /// </summary>
    private void RestoreLastSelection()
    {
        var settings = CurrentDesignerSettings;
        var item = sceneGeometrys.FirstOrDefault(candidate => candidate.SceneGeometryId == settings.LastLayoutItemId)
            ?? sceneGeometrys.FirstOrDefault(candidate => string.Equals(candidate.ItemName, settings.LastLayoutItemName, StringComparison.OrdinalIgnoreCase))
            ?? sceneGeometrys.FirstOrDefault();
        if (item != null) _view.LayoutItemsComboBox.SelectedItem = item;
    }

    /// <summary>
    /// Saves designer settings.
    /// </summary>
    private void SaveDesignerSettings()
    {
        try { StudioDesignerSettingsStore.Save(_designerSettings); }
        catch (Exception ex) { Debug.WriteLine($"Unable to save Studio designer settings: {ex}"); }
    }
    /// <summary>
    /// Reloads layout items for the current location/scene, clears rendered state, reattaches change tracking, restores robots and their connections, plays layouts, and marks the designer clean.
    /// </summary>
    private void LoadSceneGeometry(long locationid)
    {
        _isLoading = true;
        long? selectedId = _selectedGeometry?.SceneGeometryId;
        _view.ProductionEnumPopup.IsOpen = false;
        CancelDrawingSession();
        ClearAllRenderedVisuals(includeRobots: true);
        if (sceneGeometrys != null)
        {
            sceneGeometrys.CollectionChanged -= OnLayoutItemsCollectionChanged;
            foreach (var oldItem in sceneGeometrys)
                oldItem.PropertyChanged -= OnLayoutItemPropertyChanged;
        }
        sceneGeometrys = new ObservableCollection<SceneGeometryViewModel>(
            viewDesignerRepository.GetSceneGeometrys(locationid, _activeScene?.LayoutSceneId)
                .Select(SceneGeometryViewModel.FromEntity));
        _view.LayoutItemsComboBox.ItemsSource = sceneGeometrys;
        _view.LayoutItemsComboBox.SelectedItem = sceneGeometrys.FirstOrDefault(item => item.SceneGeometryId == selectedId)
            ?? sceneGeometrys.FirstOrDefault();
        robotHelper.sceneGeometrys = sceneGeometrys;
        sceneGeometrys.CollectionChanged += OnLayoutItemsCollectionChanged;
        foreach (var layoutItem in sceneGeometrys)
            layoutItem.PropertyChanged += OnLayoutItemPropertyChanged;
        _view.TotalLayoutItemsLabel.Content = sceneGeometrys.Count;
        foreach (var layoutItem in sceneGeometrys)
        {
            if (layoutItem.MajorItemType == "Robot")
            {
                robotHelper.LoadRobotConnections(layoutItem);
            }
        }
        PlayAllLayouts();
        RefreshSceneContainers();
        _isLoading = false;
        MarkClean();
    }
    /// <summary>
    /// Performs one-time controller initialization after the view loads, attaches the host window, creates designer state, and loads either the supplied location or the last background image.
    /// </summary>
    public void Loaded()
    {
        AttachHostWindow();
        if (_scenesLoaded)
        {
            return;
        }
        _sizePanel = new UIObjectSizingToolbarUC
        {
            Visibility = Visibility.Collapsed
        };
        _view.DesignCanvas.Children.Add(_sizePanel);

        _view.model.Elements = new ObservableCollection<DesignerLayoutElement>();
        _view.DataContext = _view.model;
        if (_view.View != null)
        {
            LoadView(_view.View);
        }
        else if (ViewDesignerUserControls.Objects.GlobalUsercontrolItems.AppSettings != null &&
                 System.IO.File.Exists(ViewDesignerUserControls.Objects.GlobalUsercontrolItems.AppSettings.LastFileName))
        {
            //LoadImage(ViewDesignerUserControls.Objects.GlobalUsercontrolItems.AppSettings.LastFileName);
        }
    }
    /// <summary>
    /// Loads location.
    /// </summary>
    public void LoadView(ViewModel location)
    {
        _location = location;
        _locationId = location.ViewId;
        LoadWorldForView();
        LoadViewScenes(location);
    }

 
    /// <summary>
    /// Performs the controller operation 'Canvas Mouse Left Button Down'.
    /// </summary>
    public void CanvasMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (IsKeyframeMarkerSource(e.OriginalSource as DependencyObject))
        {
            TrySelectAirlinerBehindKeyframe(e);
            return;
        }
        if (!_isDrawingEnabled && IsPathPointHandleSource(e.OriginalSource as DependencyObject))
        {
            return;
        }
        if (ContainerMouseDown(e)) return;
        var clickedItem = FindLayoutItemFromSource(e.OriginalSource as DependencyObject);
        if (!_isDrawingEnabled && clickedItem != null
            && _renderedPathLabels.TryGetValue(clickedItem.SceneGeometryId, out var pathLabel)
            && e.OriginalSource is DependencyObject source
            && (ReferenceEquals(source, pathLabel) || pathLabel.IsAncestorOf(source)))
        {
            _view.LayoutItemsComboBox.SelectedItem = clickedItem;
            SetSceneGeometry(clickedItem);
            e.Handled = true;
            return;
        }
        if (!_isDrawingEnabled)
        {
            var marker = clickedItem?.MajorItemType is "Hotspot" or "ArrivalPoint" ? clickedItem
                : clickedItem == null ? SceneMarkerHitTest.FindAt(sceneGeometrys.Where(item => item.SceneId == _activeScene?.LayoutSceneId), e.GetPosition(_view.DesignCanvas)) : null;
            if (marker != null)
            {
                _view.LayoutItemsComboBox.SelectedItem = marker;
                SetSceneGeometry(marker);
                e.Handled = true;
                return;
            }
        }
        if (!_isDrawingEnabled && (clickedItem == null || clickedItem.MajorItemType is "Shelf" or "Table" or "Rack") && SelectStoreDestinationAt(e.GetPosition(_view.DesignCanvas)))
        {
            e.Handled = true;
            return;
        }
        if (!_isDrawingEnabled && clickedItem != null && string.Equals(LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(clickedItem)?.DefinitionPath,
            "builtin://SimpleCar", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        GlobalAllApps.WriteDebugInfo($"CanvasMouseLeftButtonDown: {_currentGeometryType}, ClickCount={e.ClickCount}");
        System.Windows.Point point = e.GetPosition(_view.DesignCanvas);
        if (!_isDrawingEnabled || _currentGeometryType == GeoetryTypeEnum.NotSet)
        {
            return;
        }
        // Drawing owns the preview input, including when the pointer is over a
        // draggable component. Its child handlers must not select or drag it.
        e.Handled = true;

        if (_currentGeometryType == GeoetryTypeEnum.Path)
        {
            _pathHelper.HandleMouseLeftButtonDown(e);
            return;
        }
        else
        {
            MouseDown(ClampToContainer(point), e.ClickCount);
            if (drawingChildContainer != null && _currentGeometryType == GeoetryTypeEnum.Rectangle)
            {
                _view.DesignCanvas.CaptureMouse();
            }
        }
    }

    /// <summary>
    /// Performs the controller operation 'Canvas Mouse Move'.
    /// </summary>
    public void CanvasMouseMove(MouseEventArgs e)
    {
        if (_draggedPathNode is not null || _draggedPathConnection is not null || e.MiddleButton == MouseButtonState.Pressed)
        {
            return;
        }
        if (ContainerMouseMove(e)) return;
        if (!_isDrawingEnabled)
            return;
        e.Handled = true;
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            System.Windows.Point pressedPoint = e.GetPosition(_view.DesignCanvas);
            //Debug.WriteLine($"MouseMove Canvas: X={pressedPoint.X}, Y={pressedPoint.Y}");
            //_view.DesignCanvas.CaptureMouse();
        }
        if (_currentGeometryType == GeoetryTypeEnum.Path)
        {
            _pathHelper.HandleMouseMove(e);
            return;
        }
        else
            MouseMove(ClampToContainer(e.GetPosition(_view.DesignCanvas)));
    }

    /// <summary>
    /// Performs the controller operation 'Canvas Mouse Left Button Up'.
    /// </summary>
    public void CanvasMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (ContainerMouseUp(e)) return;
        GlobalAllApps.WriteDebugInfo($"CanvasMouseLeftButtonUp: {_currentGeometryType}");
        if (!_isDrawingEnabled)
            return;
        e.Handled = true;
        if (_currentGeometryType == GeoetryTypeEnum.Path)
        {
            _pathHelper.HandleMouseLeftButtonUp(e);
            return;
        }
        MouseUp(ClampToContainer(e.GetPosition(_view.DesignCanvas)));
        //_view.DesignCanvas.ReleaseMouseCapture();
    }

    /// <summary>
    /// Performs the controller operation 'Zone Type Changed'.
    /// </summary>
    public void ZoneTypeChanged()
    {

        //if (selectedZoneType == UIZoneTypes.None)
        //{
        //     _view.Cursor = _mainCursor;
        //    return;
        //}

        //_view.model.ZoneType = selectedZoneType.ToString();

    }

    /// <summary>
    /// Loads background.
    /// </summary>
    public void LoadBackground()
    {
        ChangeSceneImage();
    }

    /// <summary>
    /// Clears zone draft.
    /// </summary>
    public void ClearZoneDraft()
    {
        RemoveObjectsFromCanvas();
        //_view.DesignCanvas.ReleaseMouseCapture();
        _view.model.StatusMessage = "Zone draft cleared.";
    }

    /// <summary>
    /// Shows sizing panel.
    /// </summary>
    public void ShowSizingPanel()
    {
        if (_sizePanel != null)
            _sizePanel.Visibility = Visibility.Visible;
    }

    /// <summary>
    /// Shows toolbar.
    /// </summary>
    public void ShowToolbar()
    {
        _view.ToolbarBorder.Visibility = Visibility.Visible;
    }

    /// <summary>
    /// Performs the controller operation 'Close Toolbar'.
    /// </summary>
    public void CloseToolbar()
    {
        _view.ToolbarBorder.Visibility = Visibility.Hidden;
    }

    /// <summary>
    /// Performs the controller operation 'Cancel Current Segment'.
    /// </summary>
    private void CancelCurrentSegment()
    {
        ResetDrawingSegmentState(removePreview: true);
    }

    /// <summary>
    /// Performs the controller operation 'Reset Drawing Segment State'.
    /// </summary>
    private void ResetDrawingSegmentState(bool removePreview)
    {
        if (removePreview && _previewPath != null)
        {
            _view.DesignCanvas.Children.Remove(_previewPath);
        }

        //_view.DesignCanvas.ReleaseMouseCapture();

        _previewPath = null;
        _activeDrawingItem = null;
        _isDrawingSegment = false;
    }
    /// <summary>
    /// Performs the controller operation 'Mouse Down'.
    /// </summary>
    public void MouseDown(System.Windows.Point canvasPoint, int clickCount)
    {
        if (!_isDrawingEnabled || _selectedGeometry == null || _selectedGeometry.MajorItemType == "")
            return;
        Debug.WriteLine($"MouseDown: majoritemtype={_selectedGeometry.MajorItemType}, LayoutType={_currentGeometryType}");

        switch (_currentGeometryType)
        {
            case GeoetryTypeEnum.Rectangle:
                _rectangleHelper.StartRectangle(canvasPoint);
                break;

            case GeoetryTypeEnum.Polygon:

                _polygonHelper.AddPolygonPoint(canvasPoint);
                break;
            case GeoetryTypeEnum.Path:
                //_pathHelper.AddPathPoint(canvasPoint);
                break;
        }
    }

    /// <summary>
    /// Completes the active rectangle, polygon, or path drawing session; clears temporary drawing state; restores dragging; redraws the selected item; and marks the layout dirty.
    /// </summary>
    public void StopDrawing()
    {
        if (!_isDrawingEnabled || _selectedGeometry == null || _selectedGeometry.MajorItemType == "")
            return;

        if (drawingChildContainer != null && _currentGeometryType == GeoetryTypeEnum.Polygon
            && (_polygonHelper._currentPolyline?.Points.Count ?? 0) < 4)
        {
            containerDrawingManager?.SetDrawingInstruction("Polygon not saved. Place at least three points, then right-click and choose Complete Drawing.");
            return;
        }

        if (_currentGeometryType == GeoetryTypeEnum.Path)
        {
            _pathHelper.EndEditMode();
        }

        // Complete should not create another point.
        // Remove any unfinished preview segment.
        if (_isDrawingSegment)
        {
            CancelCurrentSegment();
        }
        else
        {
            //_view.DesignCanvas.ReleaseMouseCapture();
        }
        //_view.DesignCanvas.ReleaseMouseCapture();

        _drawingLayoutItem = null;
        _activeDrawingItem = null;
        _lastPathPoint = new System.Windows.Point();
        switch (_currentGeometryType)
        {
            case GeoetryTypeEnum.Rectangle:
                _selectedGeometry.CurrentPoints = _rectangleHelper.CompleteRectangle(
                    _locationId, _selectedGeometry.SceneGeometryId);
                break;
            case GeoetryTypeEnum.Path:
                if (_isDrawingSegment)
                {
                    CancelCurrentSegment();
                }
                break;

            case GeoetryTypeEnum.Polygon:
                _selectedGeometry.CurrentPoints = _polygonHelper.FinishPolygon(_locationId, _selectedGeometry.SceneGeometryId);
                System.Diagnostics.Debug.WriteLine($"FinishPolygon called with {_selectedGeometry.CurrentPoints.Count} points.");
                int forindex = 0;
                List<TempLocEntity> xsort = new List<TempLocEntity>();

                //        foreach (var point in _polygonHelper._currentPolygon.Points)
                //        {

                //            ViewPointEntity newPoint = new ViewPointEntity
                //            {
                //                X = point.X,
                //                Y = point.Y
                //            }; 
                //            TempLocEntity tempLoc = new TempLocEntity
                //            {
                //                X = point.X,
                //                Y = point.Y,
                //                Index = forindex
                //            };
                //            TempLocEntity tempLocX = new TempLocEntity
                //            {
                //                X = point.X,
                //                Y = point.Y,
                //                Index = forindex,
                //                HorizontalPosition = point.X < 0 ? "Left" : "Right"
                //            };
                //            newPoint.SceneGeometryId = _selectedGeometry.SceneGeometryId;
                //            newPoint.ViewId = _locationId;
                //            newPoint.PointIndex = forindex;
                //            forindex++;
                //        }
                break;
        }
        _isDrawingEnabled = false;
        _view.SelectedSceneContainerHighlight.IsHitTestVisible = true;
        RestoreRobotDragging();
        if (_currentGeometryType == GeoetryTypeEnum.Rectangle)
            _rectangleHelper.RemoveObjectsFromCanvas();
        else if (_currentGeometryType == GeoetryTypeEnum.Polygon)
            _polygonHelper.RemoveObjectsFromCanvas();

        PlayALayout(_selectedGeometry);
        MarkDirty();
        if (drawingChildContainer is { } parent)
        {
            drawingChildContainer = null;
            bool saved = SaveChanges();
            ReturnContainerManager(parent, saved ? $"Saved {_selectedGeometry.ItemName} in {parent.Name}." : "Child drawing completed, but saving failed. Save the scene before closing.");
        }
    }

    /// <summary>
    /// Renders point labels and a shared point-summary block for a polygon. NOTE: This creates WPF visual elements directly in C#.
    /// </summary>
    private void ShowPolygonPoints(SceneGeometryViewModel locationLayout)
    {
        int labelxadd = 5;
        int labelyadd = 5;
        int thislabelxadd = 0;
        int thislabelyadd = 0;
        for (int i = 0; i < locationLayout.CurrentPoints.Count; i++)
        {
            SceneLayoutPointEntity point = locationLayout.CurrentPoints[i];
            thislabelxadd += labelxadd;
            thislabelyadd += labelyadd;
            Border pmarker = GetPMarker(i);
            pmarker.Visibility = _showLayoutLabels ? Visibility.Visible : Visibility.Collapsed;
            Canvas.SetZIndex(pmarker, 1000);
            PolygonPointsLabel += $"L{locationLayout.SceneGeometryId} P{i + 1} ({point.X:0.000000},{point.Y:0.000000})" + Environment.NewLine;
            var label = new TextBlock
            {

                Text = $"L{locationLayout.SceneGeometryId}P{i + 1}",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Colors.Yellow),
                Background = new SolidColorBrush(Colors.Black),
                Padding = new Thickness(3),
                Visibility = _showLayoutLabels ? Visibility.Visible : Visibility.Collapsed
            };

            Canvas.SetLeft(label, point.X + thislabelxadd);
            Canvas.SetTop(label, point.Y - thislabelyadd);

            _view.DesignCanvas.Children.Add(label);
            _view.DesignCanvas.Children.Add(pmarker);
            TrackShapeVisual(locationLayout.SceneGeometryId, label);
            TrackShapeVisual(locationLayout.SceneGeometryId, pmarker);


        }
        pointblock.TextWrapping = TextWrapping.Wrap;

        pointblock.Text = PolygonPointsLabel;
        pointblock.Foreground = new SolidColorBrush(Colors.Red);
        pointblock.Background = new SolidColorBrush(Colors.LightCyan);
        pointblock.Width = 300;
        pointblock.Height = 300;
        pointblock.Visibility = _showLayoutLabels ? Visibility.Visible : Visibility.Collapsed;
        // This is one shared summary block for all polygon points. It may already
        // be attached when another layout item or location is rendered.
        if (pointblock.Parent == null)
            _view.DesignCanvas.Children.Add(pointblock);

        Canvas.SetLeft(pointblock, 50);
        Canvas.SetTop(pointblock, 150);

    }

    /// <summary>
    /// Returns pmarker.
    /// </summary>
    private Border GetPMarker(int i)
    {
        Border pmarker = new Border
        {
            Width = 10,
            Height = 10,
            BorderBrush = new SolidColorBrush(Colors.Black),
            BorderThickness = new Thickness(1),

            Background = new SolidColorBrush(Colors.Red),
            CornerRadius = new CornerRadius(30)
        };
        TextBlock label = new TextBlock
        {
            Text = $"P{i}",
            FontSize = 12,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Colors.White),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        pmarker.Child = label;
        return pmarker;
    }

    /// <summary>
    /// Performs the controller operation 'Mouse Up'.
    /// </summary>
    public void MouseUp(System.Windows.Point canvasPoint)
    {
        if (_selectedGeometry == null || _selectedGeometry.MajorItemType == "")
            return;

        if (_currentGeometryType == GeoetryTypeEnum.Rectangle)
        {
            bool wasDrawing = _rectangleHelper._isDrawingRectangle;
            _rectangleHelper.UpdateRectangle(canvasPoint);
            _rectangleHelper._isDrawingRectangle = false;
            if (drawingChildContainer != null && wasDrawing)
            {
                _view.DesignCanvas.ReleaseMouseCapture();
                if (_rectangleHelper._currentRectangle is { Width: > 0, Height: > 0 })
                {
                    StopDrawing();
                }
            }
            else
            {
                CompleteStoreDestinationRectangle();
            }
        }
    }

    /// <summary>
    /// Performs the controller operation 'Mouse Move'.
    /// </summary>
    public void MouseMove(System.Windows.Point canvasPoint)
    {
        if (_selectedGeometry == null || _selectedGeometry.MajorItemType == "")
            return;
        switch (_currentGeometryType)
        {
            case GeoetryTypeEnum.Rectangle:
                _rectangleHelper.UpdateRectangle(canvasPoint);
                break;
            case GeoetryTypeEnum.Polygon:
                _polygonHelper.UpdatePolygonPreview(canvasPoint);
                break;
            case GeoetryTypeEnum.Path:
                //_pathHelper.UpdatePathPreview(canvasPoint);
                break;
            default:
                break;
        }

    }


    /// <summary>
    /// Removes objects from canvas.
    /// </summary>
    internal void RemoveObjectsFromCanvas()
    {
        _rectangleHelper.RemoveObjectsFromCanvas();
        _polygonHelper.RemoveObjectsFromCanvas();
        _pathHelper.RemoveObjectsFromCanvas();
        player.ClearRenderedPathVisuals();
    }

   

    /// <summary>
    /// Validates that a location is loaded and persists pending designer changes.
    /// </summary>
    internal void SaveLayout()
    {
        if (_locationId <= 0)
        {
            StudioMessageBox.Show("Select or load a location before saving layout data.", "Save Layout", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        SaveChanges();
    }

    /// <summary>
    /// Validates scene generation and invokes the code generator for the current location without interactive generation UI.
    /// </summary>
   

    /// <summary>
    /// Shows layout item list view.
    /// </summary>
    internal void ShowLayoutItemListView(bool showScenes = false)
    {
        if (!SaveBeforeSceneChange())
        {
            return;
        }
        DesignerOptionsListView optionsListView = new DesignerOptionsListView(
            _locationId, sceneGeometrys, _activeScene?.LayoutSceneId)
        {
            Owner = _hostWindow ?? Window.GetWindow(_view)
        };
        if (showScenes)
        {
            optionsListView.ShowScenesTab();
        }
        optionsListView.ShowDialog();
        foreach (long deletedId in optionsListView.DeletedLayoutItemIds)
            RemoveRenderedItem(deletedId);
        if (_selectedGeometry != null
            && optionsListView.DeletedLayoutItemIds.Contains(_selectedGeometry.SceneGeometryId))
            SetSceneGeometry(null);
        _view.TotalLayoutItemsLabel.Content = sceneGeometrys.Count;
        _view.RefreshPathRail();
        _view.RefreshPartAssignmentIndicators();
        RefreshRouteChoices();
        ApplyRouteScenes(GetRouteScenes(_selectedRoute), _activeScene?.LayoutSceneId);
    }

    /// <summary>
    /// Removes the previous rendering of one layout item and dispatches playback/rendering according to its item type.
    /// </summary>
    internal void PlayALayout(SceneGeometryViewModel? thisItem)
    {
        if (IsKeyframePanelOpen)
        {
            return;
        }
        if (thisItem == null)
            return;

        RemoveRenderedItem(thisItem.SceneGeometryId);
        if (string.Equals(thisItem.MajorItemType, "Robot", StringComparison.OrdinalIgnoreCase))
        {
            robotHelper.SetupConfigurerobot("StudioRobot_" + thisItem.SceneGeometryId, thisItem);
            return;
        }

        // Path layout items can exist before any geometry has been drawn. Skip
        // those at the playback boundary so Play Current and Play All behave alike.
        if (string.Equals(thisItem.ItemType, "Path", StringComparison.OrdinalIgnoreCase)
            && UIHelper.IsEmptyPathData(thisItem.ItemDataJson))
            return;

        //var items =viewDesignerRepository.GetSceneGeometry(_);
        switch (thisItem.ItemType)
        {
            case "Poly":
            case "Polygon":
                PlayPolygon(thisItem);
                break;
            case "Rectangle":
                PlayRectangle(thisItem);
                break;
            case "Path":
                player.PlayPath(thisItem);
                break;
            case "Image":
                PlayLayoutComponentImage(thisItem);
                break;
            default:
                break;
        }

    }
    /// <summary>
    /// Recreates a persisted layout component on the design canvas, dispatching special component kinds such as factory panels, people, airplanes, and ticket kiosks before falling back to a normal image.
    /// </summary>
    private void PlayLayoutComponentImage(SceneGeometryViewModel item)
    {
        LayoutComponentMetadata? metadata;
        try { metadata = JsonSerializer.Deserialize<LayoutComponentMetadata>(item.MetadataJson ?? string.Empty); }
        catch (JsonException) { return; }
        if (metadata is { StudioLayoutComponentId: > 0 }
            && (string.IsNullOrWhiteSpace(metadata.ComponentKind) || string.IsNullOrWhiteSpace(metadata.DefinitionPath)))
        {
            var published = new StudioViewComponentService().GetAll()
                .FirstOrDefault(value => value.StudioLayoutComponentId == metadata.StudioLayoutComponentId);
            if (published != null)
            {
                metadata = metadata with { ComponentKind = published.ComponentKind, DefinitionPath = published.DefinitionPath };
                item.MetadataJson = JsonSerializer.Serialize(metadata);
            }
        }
        if (string.Equals(metadata?.ComponentKind, FactoryControlPanelKind, StringComparison.OrdinalIgnoreCase))
        {
            PlayFactoryControlPanel(item, metadata);
            return;
        }
        if (string.Equals(metadata?.ComponentKind, PersonControlKind, StringComparison.OrdinalIgnoreCase))
        {
            PlayPersonControl(item, metadata);
            return;
        }
        if (string.Equals(metadata?.ComponentKind, "Airplane", StringComparison.OrdinalIgnoreCase)
            && VisualObjectControlFactory.Create(metadata.ComponentKind, metadata.DefinitionPath) is AirplaneUC airplane)
        {
            airplane.IsFacingRight = metadata?.IsFacingRight ?? false;
            PlayAirplaneControl(item, airplane);
            return;
        }
        if (string.Equals(metadata?.ComponentKind, "TicketKiosk", StringComparison.OrdinalIgnoreCase)
            && VisualObjectControlFactory.Create(metadata.ComponentKind, metadata.DefinitionPath) is TicketKioskUC kiosk)
        {
            kiosk.ControlProperties = TicketKioskMetadata.Read(metadata);
            kiosk.ControlPropertiesChanged += (_, _) =>
            {
                var currentMetadata = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)
                    ?? throw new InvalidOperationException("Ticket kiosk metadata could not be read.");
                item.MetadataJson = JsonSerializer.Serialize(TicketKioskMetadata.Write(currentMetadata, kiosk.ControlProperties));
                MarkDirty();
            };
            kiosk.Width = item.Width > 0 ? item.Width : 220;
            kiosk.Height = item.Height > 0 ? item.Height : 280;
            kiosk.Tag = item;
            kiosk.ToolTip = item.ItemName;
            Canvas.SetLeft(kiosk, item.X);
            Canvas.SetTop(kiosk, item.Y);
            Panel.SetZIndex(kiosk, CanvasHelper.ToCanvasZ(item.ZIndex));
            _view.DesignCanvas.Children.Add(kiosk);
            TrackShapeVisual(item.SceneGeometryId, kiosk);
            kiosk.Selected += (_, _) =>
            {
                _view.LayoutItemsComboBox.SelectedItem = item;
                SetSceneGeometry(item);
            };
            kiosk.DragCompleted += (_, _) => UpdateTicketKioskBounds(kiosk, item);
            kiosk.PropertiesRequested += (_, _) => ShowTicketKioskSettings(kiosk, item);
            return;
        }
        if (metadata?.ComponentKind is "PersonItemUC" or "ItemUC")
        {
            PlayStorePersonItem(item, metadata);
            return;
        }
        if (metadata?.ComponentKind == "GarmentDisplayUC")
        {
            PlayStorePlacementImage(item, metadata);
            return;
        }
        if (metadata?.DefinitionPath == "builtin://ClothesTreeUC")
        {
            return;
        }
        if (metadata?.DefinitionPath == "builtin://Airplane3DUC")
        {
            PlayAirliner3D(item);
            return;
        }
        if (metadata?.DefinitionPath == "builtin://PilotAirplaneUC")
        {
            PlayPilotAirplane(item);
            return;
        }
        if (string.Equals(metadata?.DefinitionPath, "builtin://SimpleCar", StringComparison.OrdinalIgnoreCase))
        {
            PlaySimpleCar(item, metadata.ImagePath);
            return;
        }
        if (string.IsNullOrWhiteSpace(metadata?.ImagePath)) return;
        var image = new System.Windows.Controls.Image
        {
            Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(metadata.ImagePath, UriKind.RelativeOrAbsolute)),
            Width = item.Width > 0 ? item.Width : 100,
            Height = item.Height > 0 ? item.Height : 100,
            Stretch = Stretch.Uniform,
            Tag = item,
            ToolTip = item.ItemName,
            RenderTransformOrigin = new Point(.5, .5),
            RenderTransform = new RotateTransform(item.RotationDegrees)
        };
        image.ContextMenu = (ContextMenu)_view.FindResource("ComponentImageContextMenu");
        image.PreviewMouseLeftButtonDown += (_, _) =>
        {
            _view.LayoutItemsComboBox.SelectedItem = item;
            SetSceneGeometry(item);
        };
        image.PreviewMouseRightButtonDown += (_, e) =>
        {
            _view.LayoutItemsComboBox.SelectedItem = item;
            image.ContextMenu.PlacementTarget = image;
            image.ContextMenu.IsOpen = true;
            e.Handled = true;
        };
        Canvas.SetLeft(image, item.X); Canvas.SetTop(image, item.Y); Panel.SetZIndex(image, CanvasHelper.ToCanvasZ(item.ZIndex));
        image.ToolTip = GetComponentMovementDescription(item);
        _view.DesignCanvas.Children.Add(image); TrackShapeVisual(item.SceneGeometryId, image);
    }

    private const string FactoryControlPanelKind = "FactoryControlPanel";
    private const string PersonControlKind = "PersonUC";


    /// <summary>
    /// Updates ticket kiosk bounds.
    /// </summary>
    private void UpdateTicketKioskBounds(TicketKioskUC kiosk, SceneGeometryViewModel item)
    {
        item.X = Math.Max(0, Canvas.GetLeft(kiosk));
        item.Y = Math.Max(0, Canvas.GetTop(kiosk));
        item.Width = kiosk.ActualWidth > 0 ? kiosk.ActualWidth : kiosk.Width;
        item.Height = kiosk.ActualHeight > 0 ? kiosk.ActualHeight : kiosk.Height;
        viewDesignerRepository.UpdateSceneGeometry(item.ToEntity());
        MarkDirty();
    }

    /// <summary>
    /// Shows ticket kiosk settings.
    /// </summary>
    private void ShowTicketKioskSettings(TicketKioskUC kiosk, SceneGeometryViewModel item)
    {
        LayoutComponentMetadata? metadata = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item);
        if (metadata == null)
        {
            return;
        }
        var dialog = new TicketKioskSettingsWindow(
            kiosk.Destination,
            kiosk.Cost,
            item.Width > 0 ? item.Width : 220,
            item.Height > 0 ? item.Height : 280)
        {
            Owner = _hostWindow ?? Window.GetWindow(_view)
        };
        if (dialog.ShowDialog() != true)
        {
            return;
        }
        var properties = kiosk.ControlProperties;
        properties.AddProperty("Destination", dialog.Destination);
        properties.AddProperty("Cost", dialog.Cost.ToString(System.Globalization.CultureInfo.InvariantCulture));
        kiosk.ControlProperties = properties;
        kiosk.Width = item.Width = dialog.KioskWidth;
        kiosk.Height = item.Height = dialog.KioskHeight;
        kiosk.UpdateLayout();
        viewDesignerRepository.UpdateSceneGeometry(item.ToEntity());
        MarkDirty();
        if (!SaveChanges())
        {
            return;
        }
        StudioStatusService.Report(
            $"Ticket kiosk set to {dialog.Destination} at {dialog.Cost:C}.",
            "Ticket Kiosk");
    }

    /// <summary>
    /// Places an AirplaneUC on the canvas and wires selection, resizing, runway transition, taxi-path, Z-order, and maintenance behavior.
    /// </summary>
    private void PlayAirplaneControl(SceneGeometryViewModel item, AirplaneUC airplane)
    {
        airplane.Tag = item; airplane.ToolTip = item.ItemName;
        airplane.Width = item.Width > 0 ? item.Width : 320; airplane.Height = item.Height > 0 ? item.Height : 180;
        airplane.RenderTransformOrigin = new Point(.5, .5); airplane.RenderTransform = new RotateTransform(item.RotationDegrees);
        Canvas.SetLeft(airplane, item.X); Canvas.SetTop(airplane, item.Y); Panel.SetZIndex(airplane, CanvasHelper.ToCanvasZ(item.ZIndex));
        airplane.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent,
            new MouseButtonEventHandler((_, _) =>
            {
                if (_isDrawingEnabled) return;
                if (!ReferenceEquals(_view.LayoutItemsComboBox.SelectedItem, item))
                    _view.LayoutItemsComboBox.SelectedItem = item;
                else
                    SelectAirplaneForResize(item);
            }),
            handledEventsToo: true);
        airplane.DragCompleted += (_, _) => UpdateAirplaneBounds(airplane);
        airplane.LeftTarmac += (_, _) => _view.RequestRunwayView();
        airplane.ContextMenu = (ContextMenu)_view.FindResource("ComponentImageContextMenu");
        airplane.ToolTip = GetComponentMovementDescription(item);
        _view.DesignCanvas.Children.Add(airplane); TrackShapeVisual(item.SceneGeometryId, airplane);
    }

    /// <summary>
    /// Performs the controller operation 'Populate Airplane Taxi Path Menu'.
    /// </summary>
    private void PopulateAirplaneTaxiPathMenu(MenuItem menu, SceneGeometryViewModel airplaneItem)
    {
        long? assigned = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(airplaneItem)?.TaxiPathLayoutItemId;
        var paths = sceneGeometrys.Where(UIHelper.IsPlayablePath).ToList();
        if (paths.Count == 0)
        {
            menu.Items.Add(new MenuItem { Header = "No drawn paths", IsEnabled = false });
            return;
        }
        foreach (var path in paths)
        {
            var option = new MenuItem { Header = path.ItemName, IsCheckable = true, IsChecked = assigned == path.SceneGeometryId };
            option.Click += (_, _) => AssignAirplaneTaxiPath(airplaneItem, path);
            menu.Items.Add(option);
        }
        if (assigned.HasValue)
        {
            menu.Items.Add(new Separator());
            var clear = new MenuItem { Header = "Clear assignment" };
            clear.Click += (_, _) => AssignAirplaneTaxiPath(airplaneItem, null);
            menu.Items.Add(clear);
        }
    }

    /// <summary>
    /// Performs the controller operation 'Assign Airplane Taxi Path'.
    /// </summary>
    private void AssignAirplaneTaxiPath(SceneGeometryViewModel airplaneItem, SceneGeometryViewModel? path)
    {
        var metadata = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(airplaneItem);
        if (metadata == null) return;
        airplaneItem.MetadataJson = JsonSerializer.Serialize(metadata with
        { TaxiPathLayoutItemId = path?.SceneGeometryId });
        if (airplaneItem.SceneGeometryId > 0)
            viewDesignerRepository.UpdateSceneGeometry(airplaneItem.ToEntity());
        MarkDirty();
    }

    /// <summary>
    /// Runs an airplane through its assigned path chain, applying path delays, landing-gear actions, scene/view transitions, and chained StartPath actions.
    /// </summary>
    private async Task StartAirplaneTaxiAsync(SceneGeometryViewModel airplaneItem, AirplaneUC airplane)
    {
        long? pathId = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(airplaneItem)?.TaxiPathLayoutItemId;
        var pathItem = pathId.HasValue
            ? sceneGeometrys.FirstOrDefault(candidate => candidate.SceneGeometryId == pathId.Value && UIHelper.IsPlayablePath(candidate))
            : null;
        if (pathItem == null)
        {
            StudioMessageBox.Show("Assign a drawn path from Taxi Path first.", "Start Taxi",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        await airplane.StartEnginesAsync();
        player.RunSelectedProductLine(pathItem, sceneGeometrys);
    }

    /// <summary>
    /// Adds published avatar.
    /// </summary>
    internal void AddPublishedAvatar(StudioViewComponentModel component, Point position)
    {
        if (VisualObjectControlFactory.Create(component.ComponentKind, component.DefinitionPath) is not PersonUC person)
            throw new InvalidOperationException($"'{component.Name}' could not be loaded as an avatar.");
        AddPersonControl(new AvatarModel
        {
            Name = component.Name,
            Description = component.Description,
            SettingsJson = person.AvatarSettings.ToJson()
        }, position);
    }

    /// <summary>
    /// Plays factory control panel.
    /// </summary>
    private void PlayFactoryControlPanel(SceneGeometryViewModel item, LayoutComponentMetadata metadata)
    {
        var panel = new FactoryControlPanelUC
        {
            Name = "StudioItem_" + item.SceneGeometryId,
            Tag = item,
            ToolTip = item.ItemName,
            Width = item.Width > 0 ? item.Width : 150,
            Height = item.Height > 0 ? item.Height : 180,
            Mode = metadata.PanelMode,
            AnimationTargetName = metadata.AnimationTargetName,
            ActivationRadius = metadata.ActivationRadius,
            IsDragEnabled = true
        };
        Canvas.SetLeft(panel, item.X); Canvas.SetTop(panel, item.Y); Panel.SetZIndex(panel, CanvasHelper.ToCanvasZ(item.ZIndex));
        panel.DragCompleted += (_, _) => UpdateFactoryPanelBounds(panel);
        panel.PreviewMouseLeftButtonDown += (_, _) => _view.LayoutItemsComboBox.SelectedItem = item;
        ConfigureFactoryPanelMenu(panel, item);
        _view.DesignCanvas.Children.Add(panel); TrackShapeVisual(item.SceneGeometryId, panel);
    }

    /// <summary>
    /// Plays person control.
    /// </summary>
    private bool TryActivateSceneDropHotspot(PersonUC person)
    {
        Rect personBounds = person.TransformToAncestor(_view.DesignCanvas)
            .TransformBounds(new Rect(0, 0, person.ActualWidth, person.ActualHeight));
        foreach (System.Windows.Shapes.Shape shape in _view.DesignCanvas.Children.OfType<System.Windows.Shapes.Shape>())
        {
            if (shape.Tag is not SceneGeometryViewModel item)
            {
                continue;
            }
            var properties = Catori.Studio.Dev.Data.SceneControlPropertiesSerializer.Deserialize(item.MetadataJson);
            string? action = properties.GetProperty("ActionType");
            if (action != "6" && !string.Equals(action, "ChangeScene", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            Rect hotspotBounds = shape.TransformToAncestor(_view.DesignCanvas).TransformBounds(shape.RenderedGeometry.Bounds);
            if (!personBounds.IntersectsWith(hotspotBounds)
                || !long.TryParse(properties.GetProperty("Target"), out long targetSceneId))
            {
                continue;
            }
            var targetScene = _view.SceneTabs.Items.OfType<ViewSceneViewModel>()
                .FirstOrDefault(scene => scene.LayoutSceneId == targetSceneId);
            if (targetScene != null)
            {
                _dragManager?.ConsumeCurrentDrop();
                var arrivalPosition = new Point(Canvas.GetLeft(person), Canvas.GetTop(person));
                _view.Dispatcher.BeginInvoke(new Action(() =>
                {
                    _view.SceneTabs.SelectedItem = targetScene;
                    if (_activeScene?.LayoutSceneId == targetSceneId)
                    {
                        StudioSceneTravelerTransfer.Place(person, _view.DesignCanvas, arrivalPosition);
                    }
                }));
                return true;
            }
        }
        return false;
    }

    private void PlayPersonControl(SceneGeometryViewModel item, LayoutComponentMetadata metadata)
    {
        if (StudioSceneTravelerTransfer.TryRestore(_view.DesignCanvas, item, out var traveler))
        {
            ConfigurePersonMenu(traveler!, item);
            TrackShapeVisual(item.SceneGeometryId, traveler!);
            return;
        }
        var person = new PersonUC
        {
            Name = "StudioItem_" + item.SceneGeometryId,
            Tag = item,
            ToolTip = item.ItemName,
            Width = item.Width > 0 ? item.Width : 300,
            Height = item.Height > 0 ? item.Height : 400,
            CurrentActivity = metadata.StartActivity,
            IsDragEnabled = true,
            IsArmEditingEnabled = metadata.PersonArmEditingEnabled,
            Role = metadata.Role
        };
        if (!string.IsNullOrWhiteSpace(metadata.AvatarSettingsJson))
        {
            person.AvatarSettingsJson = metadata.AvatarSettingsJson;
        }
        StudioPersonRole.Apply(person, item.ControlProperties);
        Canvas.SetLeft(person, item.X); Canvas.SetTop(person, item.Y); Panel.SetZIndex(person, CanvasHelper.ToCanvasZ(item.ZIndex));
        person.DragCompleted += async (_, _) =>
        {
            UpdatePersonBounds(person);
            if (!TryActivateSceneDropHotspot(person))
            {
                await _airplaneHelper.TryBoardAirplaneAsync(person);
            }
        };
        person.PreviewMouseLeftButtonDown += (_, _) =>
        {
            if (person.Tag is SceneGeometryViewModel current && sceneGeometrys.Contains(current))
            {
                _view.LayoutItemsComboBox.SelectedItem = current;
            }
        };
        ConfigurePersonMenu(person, item);
        _view.DesignCanvas.Children.Add(person); TrackShapeVisual(item.SceneGeometryId, person);
    }
    /// <summary>
    /// Plays polygon.
    /// </summary>
    private void PlayPolygon(SceneGeometryViewModel? thisItem)
    {
        if (thisItem.CurrentPoints.Count < 2)
            return;
        System.Windows.Media.Brush fillBrush;
        fillBrush = MediaCommon.GetBrushForMajorItemType(thisItem.MajorItemType);

        Polygon polygon = new Polygon
        {
            Stroke = System.Windows.Media.Brushes.Red,
            StrokeThickness = 2,
            Fill = fillBrush,
            Tag = thisItem
        };
        foreach (var point in thisItem.CurrentPoints
                                        .OrderBy(p => p.PointIndex))
        {
            System.Windows.Point thisPoint = new System.Windows.Point(point.X, point.Y);
            polygon.Points.Add(thisPoint);
        }
        //for (int i = 0; i < thisItem.CurrentPoints.Count - 1; i++)
        //{
        //    polygon.Points.Add(new Point(thisItem.CurrentPoints[i].X, thisItem.CurrentPoints[i].Y));
        //}
        _view.DesignCanvas.Children.Add(polygon);
        TrackShapeVisual(thisItem.SceneGeometryId, polygon);
        ShowPolygonPoints(thisItem);
    }
    /// <summary>
    /// Plays rectangle.
    /// </summary>
    private void PlayRectangle(SceneGeometryViewModel? thisItem)
    {
        if (thisItem.CurrentPoints.Count < 2)
            return;
        for (int i = 0; i < thisItem.CurrentPoints.Count - 1; i++)
        {
            var startPoint = new System.Windows.Point(thisItem.CurrentPoints[i].X, thisItem.CurrentPoints[i].Y);
            var endPoint = new System.Windows.Point(thisItem.CurrentPoints[i + 1].X, thisItem.CurrentPoints[i + 1].Y);
            // Draw a line between startPoint and endPoint
            Line line = new Line
            {
                X1 = startPoint.X,
                Y1 = startPoint.Y,
                X2 = endPoint.X,
                Y2 = endPoint.Y,
                Stroke = System.Windows.Media.Brushes.Red,
                StrokeThickness = 2,
                Tag = thisItem
            };
            _view.DesignCanvas.Children.Add(line);
            TrackShapeVisual(thisItem.SceneGeometryId, line);
        }
    }
   
    /// <summary>
    /// Performs the controller operation 'Track Shape Visual'.
    /// </summary>
    private void TrackShapeVisual(long itemId, UIElement visual)
    {
        if (!_renderedShapeVisuals.TryGetValue(itemId, out var visuals))
            _renderedShapeVisuals[itemId] = visuals = [];
        visuals.Add(visual);
    }

    /// <summary>
    /// Removes rendered item.
    /// </summary>
    private void RemoveRenderedItem(long itemId)
    {
        player.RemovePathVisual(itemId);
        if (_renderedShapeVisuals.Remove(itemId, out var visuals))
            foreach (var visual in visuals)
                _view.DesignCanvas.Children.Remove(visual);
        foreach (var robot in _view.DesignCanvas.Children.OfType<RoboticArmUC>()
                    .Where(candidate => robotHelper.FindRobotLayoutItem(candidate)?.SceneGeometryId == itemId).ToList())
            _view.DesignCanvas.Children.Remove(robot);
    }

    /// <summary>
    /// Clears all rendered visuals.
    /// </summary>
    private void ClearAllRenderedVisuals(bool includeRobots = false)
    {
        _dragManager?.ClearDropTargets();
        foreach (var airplane in _view.DesignCanvas.Children.OfType<CatoriUCLibrary.Views.Airliner3D.Airplane3DUC>().ToList())
        {
            airplane.CancelTrip();
        }
        player.ClearRenderedPathVisuals();
        ClearKeyframeMarkers();
        _view.PathCurveTimingsOverlay.ItemsSource = null;
        foreach (var visual in _renderedShapeVisuals.Values.SelectMany(items => items).ToList())
            _view.DesignCanvas.Children.Remove(visual);
        _renderedShapeVisuals.Clear();
        StudioSceneTravelerTransfer.RemovePreviewTravelers(_view.DesignCanvas);
        if (includeRobots)
            foreach (var robot in _view.DesignCanvas.Children.OfType<RoboticArmUC>()
                         .Where(robot => robot.Tag is SceneGeometryViewModel).ToList())
                _view.DesignCanvas.Children.Remove(robot);
        if (pointblock.Parent is Panel parent)
            parent.Children.Remove(pointblock);
        PolygonPointsLabel = string.Empty;
    }

    /// <summary>
    /// Performs the controller operation 'Apply Path Handle Style'.
    /// </summary>
    public static void ApplyPathHandleStyle(Ellipse handle, bool selected, int index, int count)
    {
        double size = selected ? 18 : 10;
        bool isEndPoint = index == count - 1 && count > 1;
        handle.Width = size; handle.Height = size;
        handle.Fill = index == 0 ? Brushes.DeepSkyBlue : index == count - 1 ? Brushes.OrangeRed : selected ? Brushes.Gold : Brushes.White;
        handle.Stroke = selected ? Brushes.Black : Brushes.DimGray;
        handle.StrokeThickness = selected ? 3 : 1;
        handle.Opacity = selected ? 1 : .65;
        handle.Cursor = selected ? Cursors.SizeAll : Cursors.Hand;
        handle.IsHitTestVisible = true;
        handle.ToolTip = isEndPoint
            ? "Drag to move this path endpoint. Shift+drag to connect it to another path."
            : selected ? "Drag to move this path point" : "Drag to select and move this path point";
    }

    /// <summary>
    /// Performs the controller operation 'Position Path Handle'.
    /// </summary>
    public static void PositionPathHandle(Ellipse handle, double x, double y)
    {
        Canvas.SetLeft(handle, x - handle.Width / 2);
        Canvas.SetTop(handle, y - handle.Height / 2);
    }

    /// <summary>
    /// Performs the controller operation 'Refresh Path Selection Styles'.
    /// </summary>
    private void RefreshPathSelectionStyles()
    {
        foreach (var entry in _renderedPathVisuals)
        {
            bool selected = _selectedGeometry?.SceneGeometryId == entry.Key;
            entry.Value.Stroke = selected ? Brushes.Gold : Brushes.LimeGreen;
            entry.Value.StrokeThickness = selected ? 8 : 4;
            if (!_renderedPathHandles.TryGetValue(entry.Key, out var handles)) continue;
            for (int i = 0; i < handles.Count; i++)
            {
                ApplyPathHandleStyle(handles[i], selected, i, handles.Count);
                if (handles[i].Tag is PathNodeDragInfo info && info.Index < info.Item.CurrentPoints.Count)
                {
                    Panel.SetZIndex(handles[i], PathHandleLayer(info.Item, selected));
                    var point = info.Item.CurrentPoints.OrderBy(point => point.PointIndex).ElementAt(info.Index);
                    PositionPathHandle(handles[i], point.X, point.Y);
                }
            }
        }
    }

    /// <summary>
    /// Performs the controller operation 'Path Handle Mouse Left Button Down'.
    /// </summary>
    public void PathHandle_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Ellipse handle || handle.Tag is not PathNodeDragInfo info) return;
        if (_selectedGeometry?.SceneGeometryId != info.Item.SceneGeometryId)
            _view.LayoutItemsComboBox.SelectedItem = info.Item;
        if (info.Index == info.Item.CurrentPoints.Count - 1 &&
           info.Item.CurrentPoints.Count > 1 &&
           Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            StartPathConnectionDrag(handle, info, e.GetPosition(_view.DesignCanvas));
            e.Handled = true;
            return;
        }
        _draggedPathNode = info;
        var point = info.Item.CurrentPoints.OrderBy(point => point.PointIndex).ElementAt(info.Index);
        var mouse = e.GetPosition(_view.DesignCanvas);
        _pathNodeDragOffset = mouse - new Point(point.X, point.Y);
        Mouse.Capture(handle, CaptureMode.Element);
        handle.Cursor = Cursors.Hand;
        e.Handled = true;
    }

    /// <summary>
    /// Performs the controller operation 'Path Handle Mouse Move'.
    /// </summary>
    public void PathHandle_MouseMove(object sender, MouseEventArgs e)
    {
        if (_draggedPathConnection != null)
        {
            UpdatePathConnectionDrag(e.GetPosition(_view.DesignCanvas));
            e.Handled = true;
            return;
        }
        if (_draggedPathNode == null || sender is not Ellipse handle) return;
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            FinishPathNodeDrag(handle);
            return;
        }
        MovePathNodeTo(e.GetPosition(_view.DesignCanvas), handle);
        e.Handled = true;
    }

    /// <summary>
    /// Performs the controller operation 'Path Handle Mouse Left Button Up'.
    /// </summary>
    internal void MovePathNodeTo(Point mouse, Ellipse handle)
    {
        if (_draggedPathNode is null)
        {
            return;
        }
        Point position = mouse - _pathNodeDragOffset;
        var item = _draggedPathNode.Item;
        if (_draggedPathNode.Index >= item.CurrentPoints.Count) return;
        var point = item.CurrentPoints.OrderBy(point => point.PointIndex).ElementAt(_draggedPathNode.Index);
        point.X = position.X; point.Y = position.Y;
        string pathData = PathGeometryBuilder.Build(item.CurrentPoints.OrderBy(p => p.PointIndex).Select(p => new Point(p.X, p.Y)).ToList());
        UpdateActivePathData(item, pathData);
        if (_renderedPathVisuals.TryGetValue(item.SceneGeometryId, out var path))
        {
            path.Data = Catori.Studio.Dev.UserControls.Objects.PathTickGeometry.Create(Geometry.Parse(pathData));
            PositionPathLabel(item.SceneGeometryId, path.Data.Bounds);
        }
        PositionPathHandle(handle, position.X, position.Y);
    }

    public void PathHandle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_draggedPathConnection != null && sender is Ellipse connectionHandle)
        {
            FinishPathConnectionDrag(connectionHandle, e.GetPosition(_view.DesignCanvas));
            e.Handled = true;
            return;
        }
        if (_draggedPathNode == null || sender is not Ellipse handle) return;
        FinishPathNodeDrag(handle);
        e.Handled = true;
    }

    /// <summary>
    /// Performs the controller operation 'Finish Path Node Drag'.
    /// </summary>
    private void FinishPathNodeDrag(Ellipse handle)
    {
        if (_draggedPathNode == null) return;
        var item = _draggedPathNode.Item;
        _draggedPathNode = null;
        if (ReferenceEquals(Mouse.Captured, handle)) Mouse.Capture(null);
        player.RenderPathVisual(item);
        MarkDirty();
    }

    /// <summary>
    /// Performs the controller operation 'Path Node Drag Info'.
    /// </summary>
    private Vector _pathNodeDragOffset;
    public void PathHandle_LostMouseCapture(object sender, MouseEventArgs e)
    {
        if (_draggedPathConnection is not null)
        {
            CancelPathConnectionDrag();
        }
        if (sender is Ellipse handle && _draggedPathNode is not null)
        {
            FinishPathNodeDrag(handle);
        }
    }
    public sealed record PathNodeDragInfo(SceneGeometryViewModel Item, int Index);

    /// <summary>
    /// Performs the controller operation 'Path Connection Drag Info'.
    /// </summary>
    private sealed record PathConnectionDragInfo(SceneGeometryViewModel Source, Ellipse Handle);

    /// <summary>
    /// Performs the controller operation 'Start Path Connection Drag'.
    /// </summary>
    private void StartPathConnectionDrag(Ellipse handle, PathNodeDragInfo info, Point point)
    {
        _draggedPathConnection = new PathConnectionDragInfo(info.Item, handle);
        _connectionPreviewLine = new Line
        {
            X1 = point.X,
            Y1 = point.Y,
            X2 = point.X,
            Y2 = point.Y,
            Stroke = Brushes.DeepSkyBlue,
            StrokeThickness = 3,
            StrokeDashArray = new DoubleCollection { 3, 2 },
            IsHitTestVisible = false
        };
        Panel.SetZIndex(_connectionPreviewLine, int.MaxValue - 10);
        _view.DesignCanvas.Children.Add(_connectionPreviewLine);
        Mouse.Capture(handle, CaptureMode.Element);
        handle.Cursor = Cursors.Cross;
    }

    /// <summary>
    /// Updates path connection drag.
    /// </summary>
    private void UpdatePathConnectionDrag(Point point)
    {
        if (_draggedPathConnection == null || _connectionPreviewLine == null) return;
        var target = FindConnectionTarget(point, _draggedPathConnection.Source);
        Point end = target == null ? point : GetPathEndpoint(target, false);
        _connectionPreviewLine.X2 = end.X;
        _connectionPreviewLine.Y2 = end.Y;
    }

    /// <summary>
    /// Performs the controller operation 'Finish Path Connection Drag'.
    /// </summary>
    private void FinishPathConnectionDrag(Ellipse handle, Point point)
    {
        if (_draggedPathConnection == null) return;
        var source = _draggedPathConnection.Source;
        var target = FindConnectionTarget(point, source);
        CancelPathConnectionDrag();
        if (target == null)
        {
            _view.model.StatusMessage = "Connection cancelled. Drag the orange path end onto another path's blue start.";
            return;
        }
        var service = new PathProductionSettingsService();
        if (WouldCreatePathCycle(source.SceneGeometryId, target.SceneGeometryId, service))
        {
            StudioMessageBox.Show("That connection would create a path-start cycle.", "Path Connection");
            return;
        }
        var settings = service.Get(source.SceneGeometryId);
        settings.Action = nameof(ProductionAction.StartPath);
        settings.TargetLayoutItemId = target.SceneGeometryId;
        service.Save(settings);
        var targetSettings = service.Get(target.SceneGeometryId);
        if (!targetSettings.IsDeferred)
        {
            targetSettings.IsDeferred = true;
            service.Save(targetSettings);
        }
        _view.model.StatusMessage = $"Connected {source.ItemName} to {target.ItemName}.";
        RenderPathConnections();
        MarkDirty();
    }

    /// <summary>
    /// Performs the controller operation 'Cancel Path Connection Drag'.
    /// </summary>
    public void CancelPathConnectionDrag()
    {
        var captured = _draggedPathConnection?.Handle;
        _draggedPathConnection = null;
        if (_connectionPreviewLine != null)
        {
            _view.DesignCanvas.Children.Remove(_connectionPreviewLine);
        }
        _connectionPreviewLine = null;
        if (captured is not null)
        {
            captured.Cursor = Cursors.Hand;
            if (ReferenceEquals(Mouse.Captured, captured))
            {
                Mouse.Capture(null);
            }
        }
    }

    /// <summary>
    /// Finds connection target.
    /// </summary>
    private SceneGeometryViewModel? FindConnectionTarget(Point point, SceneGeometryViewModel source)
        => sceneGeometrys.Where(item => item.SceneGeometryId != source.SceneGeometryId && UIHelper.IsPlayablePath(item))
            .Select(item => (Item: item, Distance: (GetPathEndpoint(item, false) - point).Length))
            .Where(candidate => candidate.Distance <= 28)
            .OrderBy(candidate => candidate.Distance)
            .Select(candidate => candidate.Item).FirstOrDefault();

    /// <summary>
    /// Returns path endpoint.
    /// </summary>
    private static Point GetPathEndpoint(SceneGeometryViewModel item, bool end)
    {
        var points = item.CurrentPoints.OrderBy(point => point.PointIndex).ToList();
        if (points.Count == 0) return new Point();
        var point = end ? points[^1] : points[0];
        return new Point(point.X, point.Y);
    }

    /// <summary>
    /// Performs the controller operation 'Ensure Deferred Path Start'.
    /// </summary>
    private void EnsureDeferredPathStart(SceneGeometryViewModel item)
    {
        if (item.SceneGeometryId <= 0 || !UIHelper.IsPlayablePath(item)) return;
        var service = new PathProductionSettingsService();
        var settings = service.Get(item.SceneGeometryId);
        if (settings.IsDeferred) return;
        settings.IsDeferred = true;
        service.Save(settings);
    }

    /// <summary>
    /// Clears rendered path connections.
    /// </summary>
    public void ClearRenderedPathConnections()
    {
        foreach (var visual in _renderedPathConnections) _view.DesignCanvas.Children.Remove(visual);
        _renderedPathConnections.Clear();
    }

    /// <summary>
    /// Performs the controller operation 'Render Path Connections'.
    /// </summary>
    public void RenderPathConnections()
    {
        ClearRenderedPathConnections();
        var service = new PathProductionSettingsService();
        foreach (var source in sceneGeometrys.Where(UIHelper.IsPlayablePath))
        {
            var settings = service.Get(source.SceneGeometryId);
            if (!(string.Equals(settings.Action, nameof(ProductionAction.StartPath), StringComparison.OrdinalIgnoreCase)
            || string.Equals(settings.Action, nameof(ProductionAction.RevealAndStartPath), StringComparison.OrdinalIgnoreCase))
                || settings.TargetLayoutItemId is not long targetId) continue;
            var target = sceneGeometrys.FirstOrDefault(item => item.SceneGeometryId == targetId && UIHelper.IsPlayablePath(item));
            if (target == null) continue;
            Point start = GetPathEndpoint(source, true), end = GetPathEndpoint(target, false);
            var line = new Line
            {
                X1 = start.X,
                Y1 = start.Y,
                X2 = end.X,
                Y2 = end.Y,
                Stroke = Brushes.DeepSkyBlue,
                StrokeThickness = 3,
                StrokeDashArray = new DoubleCollection { 6, 3 },
                IsHitTestVisible = false
            };
            Vector direction = start - end;
            if (direction.Length > 0) direction.Normalize();
            Vector normal = new(-direction.Y, direction.X);
            var arrow = new Polygon
            {
                Points = new PointCollection { end, end + direction * 15 + normal * 7, end + direction * 15 - normal * 7 },
                Fill = Brushes.DeepSkyBlue,
                Stroke = Brushes.Navy,
                StrokeThickness = 1,
                IsHitTestVisible = false
            };
            Panel.SetZIndex(line, int.MaxValue - 30); Panel.SetZIndex(arrow, int.MaxValue - 29);
            _renderedPathConnections.Add(line); _renderedPathConnections.Add(arrow);
            _view.DesignCanvas.Children.Add(line); _view.DesignCanvas.Children.Add(arrow);
        }
    }

    /// <summary>
    /// Performs the controller operation 'Position Path Label'.
    /// </summary>
    private void PositionPathLabel(long itemId, Rect bounds)
    {
        if (!_renderedPathLabels.TryGetValue(itemId, out var label)) return;
        Canvas.SetLeft(label, bounds.Left);
        Canvas.SetTop(label, bounds.Top + bounds.Height / 2);
    }


    /// <summary>
    /// Sets selected layout item.
    /// </summary>
    internal void SetSceneGeometry(SceneGeometryViewModel? selectedGeometry)
    {
        if (IsKeyframePanelOpen)
        {
            return;
        }
        CancelDrawingSession();
        _selectedGeometry = selectedGeometry;
        _currentGeometryType = GeoetryTypeEnum.NotSet;
        if (_selectedGeometry == null)
        {
            robotHelper.SelectRobotForResize(null);
            SelectFactoryPanelForResize(null);
            SelectPersonForResize(null);
            SelectAirplaneForResize(null);
            SelectAirliner3DForResize(null);
            RefreshPathSelectionStyles();
            return;
        }

        CurrentDesignerSettings.LastLayoutItemId = _selectedGeometry.SceneGeometryId;
        CurrentDesignerSettings.LastLayoutItemName = _selectedGeometry.ItemName;
        SaveDesignerSettings();

        _currentGeometryType = ResolveLayoutType(_selectedGeometry.ItemType);
        if (_currentGeometryType != GeoetryTypeEnum.NotSet)
            _lastDrawableLayoutItem = _selectedGeometry;
        if (_currentGeometryType == GeoetryTypeEnum.Path)
        {
            LoadActivePathPoints(_selectedGeometry);
            _pathHelper.SetLayoutItem(selectedGeometry, GetActivePathData(_selectedGeometry));
        }
        robotHelper.SelectRobotForResize(selectedGeometry);
        SelectFactoryPanelForResize(selectedGeometry);
        SelectPersonForResize(selectedGeometry);
        SelectAirplaneForResize(selectedGeometry);
        SelectAirliner3DForResize(selectedGeometry);
        RefreshPathSelectionStyles();

    }

    /// <summary>
    /// Determines whether production part target.
    /// </summary>
    internal bool IsProductionPartTarget(SceneGeometryViewModel? item)
    {
        if (item == null) return false;
        if (UIHelper.IsPlayablePath(item)) return true;
        string identity = $"{item.MajorItemType} {item.ItemType} {item.ItemName}";
        return identity.Contains("conveyor", StringComparison.OrdinalIgnoreCase)
            || identity.Contains("workstation", StringComparison.OrdinalIgnoreCase)
            || identity.Contains("work station", StringComparison.OrdinalIgnoreCase)
            || identity.Contains("table", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Selects factory panel for resize.
    /// </summary>
    private void SelectFactoryPanelForResize(SceneGeometryViewModel? selectedItem)
    {
        if (_panelResizeAdorner != null && _selectedFactoryPanel != null)
            AdornerLayer.GetAdornerLayer(_selectedFactoryPanel)?.Remove(_panelResizeAdorner);
        _panelResizeAdorner = null; _selectedFactoryPanel = null;
        if (!(selectedItem != null && string.Equals(LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(selectedItem)?.ComponentKind, "FactoryControlPanel", StringComparison.OrdinalIgnoreCase))) return;
        var panel = _view.DesignCanvas.Children.OfType<FactoryControlPanelUC>()
            .FirstOrDefault(candidate => ReferenceEquals(candidate.Tag, selectedItem));
        if (panel == null) return;
        void Attach()
        {
            var layer = AdornerLayer.GetAdornerLayer(panel);
            if (layer == null || !ReferenceEquals(_selectedGeometry, selectedItem)) return;
            _selectedFactoryPanel = panel;
            _panelResizeAdorner = new RobotResizeAdorner(panel, () => UpdateFactoryPanelBounds(panel));
            layer.Add(_panelResizeAdorner);
        }
        if (panel.IsLoaded) Attach(); else panel.Loaded += Loaded;
        void Loaded(object sender, RoutedEventArgs e) { panel.Loaded -= Loaded; Attach(); }
    }

    /// <summary>
    /// Selects person for resize.
    /// </summary>
    private void SelectPersonForResize(SceneGeometryViewModel? selectedItem)
    {
        if (_personResizeAdorner != null && _selectedPerson != null)
            AdornerLayer.GetAdornerLayer(_selectedPerson)?.Remove(_personResizeAdorner);
        _personResizeAdorner = null; _selectedPerson = null;
        if (!(selectedItem != null && string.Equals(LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(selectedItem)?.ComponentKind, "PersonUC", StringComparison.OrdinalIgnoreCase))) return;
        var person = _view.DesignCanvas.Children.OfType<PersonUC>()
            .FirstOrDefault(candidate => ReferenceEquals(candidate.Tag, selectedItem));
        if (person == null) return;
        void Attach()
        {
            var layer = AdornerLayer.GetAdornerLayer(person);
            if (layer == null || !ReferenceEquals(_selectedGeometry, selectedItem)) return;
            _selectedPerson = person;
            _personResizeAdorner = new RobotResizeAdorner(person, () => UpdatePersonBounds(person), minimumWidth: 10);
            layer.Add(_personResizeAdorner);
        }
        if (person.IsLoaded) Attach(); else person.Loaded += Loaded;
        void Loaded(object sender, RoutedEventArgs e) { person.Loaded -= Loaded; Attach(); }
    }

    /// <summary>
    /// Selects airplane for resize.
    /// </summary>
    private void SelectAirplaneForResize(SceneGeometryViewModel? selectedItem)
    {
        if (_airplaneResizeAdorner != null && _selectedAirplane != null)
            AdornerLayer.GetAdornerLayer(_selectedAirplane)?.Remove(_airplaneResizeAdorner);
        _airplaneResizeAdorner = null; _selectedAirplane = null;
        if (selectedItem == null || !string.Equals(LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(selectedItem)?.ComponentKind, "Airplane", StringComparison.OrdinalIgnoreCase)) return;
        var airplane = _view.DesignCanvas.Children.OfType<AirplaneUC>().FirstOrDefault(candidate => ReferenceEquals(candidate.Tag, selectedItem));
        if (airplane == null) return;
        void Attach()
        {
            var layer = AdornerLayer.GetAdornerLayer(airplane); if (layer == null || !ReferenceEquals(_selectedGeometry, selectedItem)) return;
            _selectedAirplane = airplane; _airplaneResizeAdorner = new RobotResizeAdorner(airplane, () => UpdateAirplaneBounds(airplane)); layer.Add(_airplaneResizeAdorner);
        }
        if (airplane.IsLoaded) Attach(); else airplane.Loaded += Loaded;
        void Loaded(object sender, RoutedEventArgs e) { airplane.Loaded -= Loaded; Attach(); }
    }

    /// <summary>
    /// Updates airplane bounds.
    /// </summary>
    private void UpdateAirplaneBounds(AirplaneUC airplane)
    {
        if (airplane.Tag is not SceneGeometryViewModel item) return;
        item.X = VisualHelper.NormalizeCanvasCoordinate(Canvas.GetLeft(airplane)); 
        item.Y = VisualHelper.NormalizeCanvasCoordinate(Canvas.GetTop(airplane));
        item.Width = airplane.ActualWidth > 0 ? airplane.ActualWidth : airplane.Width; 
        item.Height = airplane.ActualHeight > 0 ? airplane.ActualHeight : airplane.Height; 
        MarkDirty();
    }

    /// <summary>
    /// Determines whether path layout item.
    /// </summary>
    internal bool IsPathLayoutItem(SceneGeometryViewModel item)
        => ResolveLayoutType(item.ItemType) == GeoetryTypeEnum.Path;

    /// <summary>
    /// Returns selected path set.
    /// </summary>
    internal LayoutItemPathSet GetSelectedPathSet()
        => _selectedGeometry == null ? new LayoutItemPathSet() : LayoutItemPathSetSerializer.Parse(_selectedGeometry.ItemDataJson);

    /// <summary>
    /// Returns selected path index.
    /// </summary>
    internal int GetSelectedPathIndex()
    {
        if (_selectedGeometry == null) return 0;
        return CurrentDesignerSettings.SelectedPathIndexes.TryGetValue(_selectedGeometry.SceneGeometryId, out int index) ? index : 0;
    }

    /// <summary>
    /// Returns active path data.
    /// </summary>
    public string GetActivePathData(SceneGeometryViewModel item)
    {
        var set = LayoutItemPathSetSerializer.Parse(item.ItemDataJson);
        int index = Math.Clamp(CurrentDesignerSettings.SelectedPathIndexes.GetValueOrDefault(item.SceneGeometryId), 0, set.Paths.Count - 1);
        return set.Paths[index].WpfPath;
    }

    /// <summary>
    /// Updates active path data.
    /// </summary>
    private void UpdateActivePathData(SceneGeometryViewModel item, string pathData)
    {
        var set = LayoutItemPathSetSerializer.Parse(item.ItemDataJson);
        int index = Math.Clamp(CurrentDesignerSettings.SelectedPathIndexes.GetValueOrDefault(item.SceneGeometryId), 0, set.Paths.Count - 1);
        set.Paths[index].WpfPath = pathData;
        item.ItemDataJson = LayoutItemPathSetSerializer.Serialize(set);
    }

    /// <summary>
    /// Loads active path points.
    /// </summary>
    private void LoadActivePathPoints(SceneGeometryViewModel item)
    {
        string pathData = GetActivePathData(item);
        try
        {
            var points = PathGeometryBuilder.RecoverDesignPoints(pathData);
            item.CurrentPoints = points.Select((point, index) => new SceneLayoutPointEntity
            {
                SceneGeometryId = item.SceneGeometryId,
                ViewId = item.ViewId,
                PointIndex = index,
                PointRole = index == 0 ? "PathStart" : index == points.Count - 1 ? "PathEnd" : "PathNode",
                X = point.X,
                Y = point.Y,
                IsVisible = true
            }).ToList();
        }
        catch (FormatException) { item.CurrentPoints = []; }
    }

    /// <summary>
    /// Selects path.
    /// </summary>
    internal void SelectPath(int index)
    {
        if (_selectedGeometry == null) return;
        var set = GetSelectedPathSet();
        index = Math.Clamp(index, 0, set.Paths.Count - 1);
        CurrentDesignerSettings.SelectedPathIndexes[_selectedGeometry.SceneGeometryId] = index;
        SaveDesignerSettings();
        LoadActivePathPoints(_selectedGeometry);
        _pathHelper.SetLayoutItem(_selectedGeometry, set.Paths[index].WpfPath);
        player.RenderPathVisual(_selectedGeometry);
    }

    /// <summary>
    /// Sets path selection mode.
    /// </summary>
    internal void SetPathSelectionMode(PathSelectionMode mode)
    {
        if (_selectedGeometry == null) return;
        var set = GetSelectedPathSet(); set.SelectionMode = mode;
        _selectedGeometry.ItemDataJson = LayoutItemPathSetSerializer.Serialize(set); MarkDirty();
    }

    /// <summary>
    /// Adds path.
    /// </summary>
    internal void AddPath()
    {
        if (_selectedGeometry == null) return;
        var set = GetSelectedPathSet();
        int number = 1; string name;
        do { name = $"Path {number++}"; } while (set.Paths.Any(path => string.Equals(path.Name, name, StringComparison.OrdinalIgnoreCase)));
        set.Paths.Add(new LayoutPath { Name = name, Order = set.Paths.Count });
        _selectedGeometry.ItemDataJson = LayoutItemPathSetSerializer.Serialize(set);
        SelectPath(set.Paths.Count - 1); MarkDirty();
    }

    /// <summary>
    /// Performs the controller operation 'Duplicate Path'.
    /// </summary>
    internal void DuplicatePath()
    {
        if (_selectedGeometry == null) return;
        var set = GetSelectedPathSet(); int index = Math.Clamp(GetSelectedPathIndex(), 0, set.Paths.Count - 1);
        var source = set.Paths[index]; string baseName = source.Name + " Copy", name = baseName; int suffix = 2;
        while (set.Paths.Any(path => string.Equals(path.Name, name, StringComparison.OrdinalIgnoreCase))) name = $"{baseName} {suffix++}";
        set.Paths.Add(new LayoutPath { Name = name, WpfPath = source.WpfPath, PartName = source.PartName, Order = set.Paths.Count });
        _selectedGeometry.ItemDataJson = LayoutItemPathSetSerializer.Serialize(set);
        SelectPath(set.Paths.Count - 1); MarkDirty();
    }

    /// <summary>
    /// Deletes path.
    /// </summary>
    internal void DeletePath()
    {
        if (_selectedGeometry == null) return;
        var set = GetSelectedPathSet(); int index = Math.Clamp(GetSelectedPathIndex(), 0, set.Paths.Count - 1);
        if (set.Paths.Count == 1) { set.Paths[0].WpfPath = string.Empty; set.Paths[0].PartName = null; }
        else set.Paths.RemoveAt(index);
        _selectedGeometry.ItemDataJson = LayoutItemPathSetSerializer.Serialize(set);
        SelectPath(Math.Min(index, set.Paths.Count - 1)); MarkDirty();
    }

    /// <summary>
    /// Deletes last path point.
    /// </summary>
    internal void DeleteLastPathPoint()
    {
        if (_selectedGeometry == null || !IsPathLayoutItem(_selectedGeometry)) return;
        if (_selectedGeometry.CurrentPoints.Count == 0) return;
        var ordered = _selectedGeometry.CurrentPoints.OrderBy(point => point.PointIndex).ToList();
        ordered.RemoveAt(ordered.Count - 1);
        for (int index = 0; index < ordered.Count; index++)
        {
            ordered[index].PointIndex = index;
            ordered[index].PointRole = index == 0 ? "PathStart" : index == ordered.Count - 1 ? "PathEnd" : "PathNode";
        }
        _selectedGeometry.CurrentPoints = ordered;
        string pathData = ordered.Count < 2 ? string.Empty : PathGeometryBuilder.Build(
            ordered.Select(point => new Point(point.X, point.Y)).ToList());
        UpdateActivePathData(_selectedGeometry, pathData);
        player.RenderPathVisual(_selectedGeometry);
        _pathHelper.SetLayoutItem(_selectedGeometry, pathData);
        _view.model.StatusMessage = ordered.Count == 0 ? "Path cleared." : "Removed the last path point.";
        MarkDirty();
    }

    /// <summary>
    /// Updates path metadata.
    /// </summary>
    internal void UpdatePathMetadata(LayoutPath edited)
    {
        if (_selectedGeometry == null) return;
        var set = GetSelectedPathSet();
        int index = Math.Clamp(edited.Order, 0, set.Paths.Count - 1);
        string requested = edited.Name;
        if (!EditorNameValidation.Validate(Window.GetWindow(_view), requested, "Path name"))
        {
            return;
        }
        if (set.Paths.Where((_, candidateIndex) => candidateIndex != index)
            .Any(path => string.Equals(path.Name, requested, StringComparison.OrdinalIgnoreCase)))
        {
            StudioMessageBox.Show("A path with that name already exists.", "Path Name", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        set.Paths[index].Name = requested;
        set.Paths[index].PartName = edited.PartName;
        _selectedGeometry.ItemDataJson = LayoutItemPathSetSerializer.Serialize(set);
        MarkDirty();
    }

    /// <summary>
    /// Sets layout labels visible.
    /// </summary>
    public bool PathLabelsVisible => _showLayoutLabels && _view.ShowPathLabelsCheckBox.IsChecked == true;

    public void RefreshPathLabelVisibility()
    {
        foreach (var label in _renderedPathLabels.Values)
        {
            label.Visibility = PathLabelsVisible ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    internal void SetLayoutLabelsVisible(bool visible)
    {
        _showLayoutLabels = visible;
        Visibility visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        RefreshPathLabelVisibility();
        pointblock.Visibility = visibility;
        foreach (var visual in _renderedShapeVisuals.Values.SelectMany(items => items))
        {
            if (visual is TextBlock || visual is Border border && ContainsText(border.Child))
                visual.Visibility = visibility;
        }
    }

    /// <summary>
    /// Performs the controller operation 'Contains Text'.
    /// </summary>
    private static bool ContainsText(DependencyObject? element)
    {
        if (element == null)
            return false;
        if (element is TextBlock || element is Label)
            return true;
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(element); index++)
            if (ContainsText(VisualTreeHelper.GetChild(element, index)))
                return true;
        return false;
    }

    /// <summary>
    /// Deletes points for selected layout.
    /// </summary>
    internal void DeletePointsForSelectedLayout()
    {
        if (_selectedGeometry == null)
            return;
        _selectedGeometry.CurrentPoints.Clear();
        _selectedGeometry.ItemDataJson = null;
        player.RemovePathVisual(_selectedGeometry.SceneGeometryId);
        MarkDirty();
    }

    /// <summary>
    /// Handles the layout items collection changed event or state change.
    /// </summary>
    private void OnLayoutItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null)
        {
            CancelPathConnectionDrag();
            foreach (SceneGeometryViewModel item in e.OldItems)
            {
                item.PropertyChanged -= OnLayoutItemPropertyChanged;
                RemoveRenderedItem(item.SceneGeometryId);
            }
        }
        if (e.NewItems != null)
            foreach (SceneGeometryViewModel item in e.NewItems)
            {
                item.SceneId = _activeScene?.LayoutSceneId;
                item.PropertyChanged += OnLayoutItemPropertyChanged;
            }
        if (e.OldItems != null)
        {
            RenderPathConnections();
            RefreshKeyframeMarkers();
        }
        MarkDirty();
    }

    /// <summary>
    /// Handles the layout item property changed event or state change.
    /// </summary>
    private void OnLayoutItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is SceneGeometryViewModel item
            && e.PropertyName == nameof(SceneGeometryViewModel.ItemDataJson)
            && string.Equals(item.MajorItemType, "Robot", StringComparison.OrdinalIgnoreCase))
        {
            SynchronizeRobotPosesFromJson(item);
        }
        MarkDirty();
    }

    /// <summary>
    /// Performs the controller operation 'Synchronize Robot Poses From Json'.
    /// </summary>
    private static void SynchronizeRobotPosesFromJson(SceneGeometryViewModel item)
    {
        if (string.IsNullOrWhiteSpace(item.ItemDataJson))
        {
            item.RobotPoses = [];
            return;
        }

        try
        {
            var storedPoses = JsonSerializer.Deserialize<List<RobotPoseJson>>(item.ItemDataJson) ?? [];
            item.RobotPoses = storedPoses.Select((pose, index) => new RobotPoseEntity
            {
                RobotPoseId = index + 1,
                SceneGeometryId = item.SceneGeometryId,
                PoseName = pose.PoseName,
                Pose = pose.Angles.ValueKind == JsonValueKind.Array ? pose.Angles.GetRawText() : "[]"
            }).ToList();
        }
        catch (JsonException)
        {
            // Preserve invalid/in-progress JSON instead of replacing it with an empty pose array.
        }
    }

    private sealed class RobotPoseJson
    {
        public string PoseName { get; set; } = string.Empty;
        public JsonElement Angles { get; set; }
    }

    /// <summary>
    /// Performs the controller operation 'Attach Host Window'.
    /// </summary>
    private void AttachHostWindow()
    {
        var window = Window.GetWindow(_view);
        if (window == null || ReferenceEquals(window, _hostWindow))
            return;
        _hostWindow = window;
        _cleanWindowTitle = window.Title.TrimEnd(' ', '*');
        window.Closing += HostWindow_Closing;
    }

    /// <summary>
    /// Performs the controller operation 'Host Window Closing'.
    /// </summary>
    private void HostWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (e.Cancel)
        {
            return;
        }
        e.Cancel = !SaveBeforeLeavingScene("closing");
    }
    /// <summary>
    /// Saves and generate.
    /// </summary>
    private bool SaveView()
    {
        if (!SaveChanges())
        {
            return false;
        }
        GenerationRunLog.Current?.View(_locationId, $"View {_locationId}");
      
        try
        {
            return true;
        }
        catch (Exception exception)
        {
            CodeGenCommon.LogFailure($"View {_locationId}", exception);
            StudioMessageBox.Show(exception.Message, "Generate Code", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    /// <summary>
    /// Marks the current designer state as containing unsaved changes and updates dirty-state UI.
    /// </summary>
    public void MarkDirty()
    {
        if (_isLoading)
            return;
        _isDirty = true;
        if (_hostWindow != null && _cleanWindowTitle != null)
            _hostWindow.Title = _cleanWindowTitle + " *";
    }

    /// <summary>
    /// Marks the current designer state as saved/clean and updates dirty-state UI.
    /// </summary>
    public void MarkClean()
    {
        _isDirty = false;
        if (_hostWindow != null && _cleanWindowTitle != null)
            _hostWindow.Title = _cleanWindowTitle;
    }

    /// <summary>
    /// Persists dirty scene/layout state and related designer data to the Studio database.
    /// </summary>
    private bool SaveChanges()
    {
        if (_isLoading)
        {
            return false;
        }
        try
        {
            if (IsWorldView && _view.Scene3DPreview.Visibility != Visibility.Visible)
            {
                SaveWorldForView();
                MarkClean();
                return true;
            }
            if (_locationId <= 0 || _activeScene is not { LayoutSceneId: > 0 })
            {
                throw new InvalidOperationException("Select a location and scene before saving layout data.");
            }
            _isLoading = true;
            if (_view.Scene3DPreview.Visibility == Visibility.Visible)
            {
                string json = _view.Scene3DPreview.SaveDefinition(_activeScene.Scene3DJson);
                _activeScene.Scene3DJson = json;
                (_sceneRepository ??= new ViewSceneRepository()).Update(_activeScene.ToEntity());
            }
            var items = sceneGeometrys.ToList();
            var snapshots = items.Select(item => item.ToEntity()).ToList();
            // Preserve authored path data; saving must not reinterpret or normalize it.
            var saver = new SceneGeometrySaveService();
            saver.SaveScene(_locationId, _activeScene.LayoutSceneId, snapshots);
            for (int index = 0; index < items.Count; index++)
            {
                items[index].SceneGeometryId = snapshots[index].SceneGeometryId;
                items[index].CurrentPoints = snapshots[index].CurrentPoints;
            }
            MarkClean();
            return true;
        }
        catch (Exception ex)
        {
            // A failed explicit save must remain pending even when no property event fired.
            _isLoading = false;
            MarkDirty();
            StudioMessageBox.Show($"The layout could not be saved. Your pending edits remain open.\n\n{ex.Message}", "Save Layout",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
        finally
        {
            _isLoading = false;
        }
    }
    /// <summary>
    /// Plays all layouts.
    /// </summary>
    internal void PlayAllLayouts()
    {
        player.StopProductLines();
        Int32 i = 0;
        ClearAllRenderedVisuals();
        var failedItems = new List<string>();

        foreach (var layoutItem in sceneGeometrys)
        {
            layoutItem.GenericLabel = new GenericLabelUC();
            var colorName = ColorsList[i % ColorsList.Count];
            var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(colorName);
            layoutItem.GenericLabel.Color = new SolidColorBrush(color);
            layoutItem.GenericLabel.LabelName = layoutItem.ItemName;
            layoutItem.GenericLabel.Indicator = "P" + i;
            try
            {
                PlayALayout(layoutItem);
            }
            catch (Exception ex)
            {
                failedItems.Add($"{layoutItem.ItemName}: {ex.Message}");
                Debug.WriteLine($"Unable to render layout item {layoutItem.SceneGeometryId} ({layoutItem.ItemName}): {ex}");
            }
            i++;
        }

        if (failedItems.Count > 0)
        {
            StudioMessageBox.Show(
                "The designer opened, but these layout items could not be rendered:\n\n" +
                string.Join("\n", failedItems),
                "View Designer",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    /// <summary>
    /// Performs the controller operation 'Start Drawing'.
    /// </summary>
    internal void StartDrawing(SceneGeometryViewModel? drawingTarget = null)
    {
        // Context menus can open after the layout selector has changed but before
        // the controller's cached selection has caught up. Always draw the item
        // that is currently selected in the designer UI.
        if (drawingTarget != null)
        {
            SetSceneGeometry(drawingTarget);
        }
        else if (_view.LayoutItemsComboBox.SelectedItem is SceneGeometryViewModel selectedInView
            && !ReferenceEquals(_selectedGeometry, selectedInView))
        {
            SetSceneGeometry(selectedInView);
        }

        // Selecting or right-clicking an image on the canvas must not discard the
        // path/shape the user just chose as the drawing target.
        if (drawingTarget == null && ResolveLayoutType(_selectedGeometry?.ItemType) == GeoetryTypeEnum.NotSet
            && _lastDrawableLayoutItem is { } drawable
            && sceneGeometrys.Contains(drawable))
        {
            _view.LayoutItemsComboBox.SelectedItem = drawable;
            SetSceneGeometry(drawable);
        }

        if (_selectedGeometry != null)
            _currentGeometryType = ResolveLayoutType(_selectedGeometry.ItemType);

        if (_selectedGeometry == null || _currentGeometryType == GeoetryTypeEnum.NotSet)
        {
            string selected = _selectedGeometry == null
                ? "No layout item is selected."
                : $"'{_selectedGeometry.ItemName}' has unsupported drawing type '{_selectedGeometry.ItemType}'.";
            StudioMessageBox.Show(selected, "Start Drawing", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        _isDrawingEnabled = true;
        _view.SelectedSceneContainerHighlight.IsHitTestVisible = false;
        SuspendRobotDragging();
        if (_currentGeometryType == GeoetryTypeEnum.Path)
        {
            _pathHelper.SetLayoutItem(_selectedGeometry, GetActivePathData(_selectedGeometry));
            _pathHelper.BeginEditMode();
        }
        CancelCurrentSegment();
        //_isDrawingEnabled = true;
        _view.SelectedSceneContainerHighlight.IsHitTestVisible = false;

    }

    /// <summary>
    /// Performs the controller operation 'Resolve Layout Type'.
    /// </summary>
    private static GeoetryTypeEnum ResolveLayoutType(string? itemType)
    {
        string normalized = new((itemType ?? string.Empty)
            .Where(char.IsLetterOrDigit)
            .Select(char.ToUpperInvariant)
            .ToArray());
        return normalized switch
        {
            "POLY" or "POLYGON" => GeoetryTypeEnum.Polygon,
            "RECTANGLE" => GeoetryTypeEnum.Rectangle,
            "PATH" or "PLINE" or "POLYLINE" or "LINE" => GeoetryTypeEnum.Path,
            _ => GeoetryTypeEnum.NotSet
        };
    }

    /// <summary>
    /// Performs the controller operation 'Cancel Drawing Session'.
    /// </summary>
    private void CancelDrawingSession()
    {
        CancelContainerDrawing();
        _isDrawingEnabled = false;
        _view.SelectedSceneContainerHighlight.IsHitTestVisible = true;
        RestoreRobotDragging();
        _pathHelper.EndEditMode();
        _rectangleHelper.RemoveObjectsFromCanvas();
        _polygonHelper.RemoveObjectsFromCanvas();
        CancelCurrentSegment();
    }

    /// <summary>
    /// Performs the controller operation 'Suspend Robot Dragging'.
    /// </summary>
    private void SuspendRobotDragging()
    {
        _robotDragStates.Clear();
        foreach (var robot in _view.DesignCanvas.Children.OfType<RoboticArmUC>())
        {
            _robotDragStates[robot] = robot.IsDragEnabled;
            robot.IsDragEnabled = false;
        }
        _airplaneDragStates.Clear();
        foreach (var airplane in _view.DesignCanvas.Children.OfType<AirplaneUC>())
        {
            _airplaneDragStates[airplane] = airplane.IsDragEnabled;
            airplane.IsDragEnabled = false;
        }
    }

    /// <summary>
    /// Performs the controller operation 'Restore Robot Dragging'.
    /// </summary>
    private void RestoreRobotDragging()
    {
        foreach (var state in _robotDragStates)
            state.Key.IsDragEnabled = state.Value;
        _robotDragStates.Clear();
        foreach (var state in _airplaneDragStates)
            state.Key.IsDragEnabled = state.Value;
        _airplaneDragStates.Clear();
    }

    /// <summary>
    /// Handles mouse right button down.
    /// </summary>
    internal void HandleMouseRightButtonDown(MouseButtonEventArgs e)
    {
        if (IsKeyframePanelOpen)
        {
            e.Handled = true;
            return;
        }
        if (IsKeyframeMarkerSource(e.OriginalSource as DependencyObject))
        {
            TrySelectAirlinerBehindKeyframe(e);
            return;
        }
        if (drawingContainer != null)
        {
            var cancelledContainer = drawingContainer;
            CancelContainerDrawing();
            ReturnContainerManager(cancelledContainer, "Drawing cancelled. No bounds were saved.");
            _view.Cursor = Cursors.Arrow;
            e.Handled = true;
            return;
        }
        if (TryOpenStoreDestinationDrawingMenu(e))
        {
            return;
        }
        if (!_isDrawingEnabled)
        {
            Point pathPoint = e.GetPosition(_view.DesignCanvas);
            var pathAtPoint = sceneGeometrys.Where(item => item.SceneId == _activeScene?.LayoutSceneId && UIHelper.IsPlayablePath(item))
                .OrderByDescending(item => item.ZIndex).FirstOrDefault(item => IsPointOnPath(item, pathPoint));
            if (pathAtPoint is not null)
            {
                _keyframeContextPoint = pathPoint;
                _view.LayoutItemsComboBox.SelectedItem = pathAtPoint;
                ShowLayoutItemContextMenu(pathAtPoint);
                e.Handled = true;
                return;
            }
        }
        var clickedItem = FindLayoutItemFromSource(e.OriginalSource as DependencyObject);
        if (clickedItem != null && _view.DesignCanvas.Children.OfType<FrameworkElement>()
            .Any(image => ReferenceEquals(image.Tag, clickedItem) && image.ContextMenu != null))
        {
            return;
        }
        if (string.Equals(clickedItem?.MajorItemType, "Robot", StringComparison.OrdinalIgnoreCase))
        {
            // Let the robot's own handler open its arm and pose menu.
            return;
        }
        // While drawing, the retained/preview path can be under the pointer. It
        // must not replace the drawing menu with the saved-path context menu.
        if (_isDrawingEnabled)
        {
            var drawingMenu = _view.DesignCanvas.ContextMenu;
            if (drawingMenu != null)
            {
                drawingMenu.PlacementTarget = _view.DesignCanvas;
                drawingMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
                drawingMenu.IsOpen = true;
            }
            e.Handled = true;
            return;
        }
        Point point = e.GetPosition(_view.DesignCanvas);
        _keyframeContextPoint = point;
        clickedItem ??= SceneMarkerHitTest.FindAt(sceneGeometrys.Where(item => item.SceneId == _activeScene?.LayoutSceneId), point);
        if (TryOpenHotspotMenu(point))
        {
            e.Handled = true;
            return;
        }
        if (clickedItem != null)
        {
            _view.LayoutItemsComboBox.SelectedItem = clickedItem;
            ShowLayoutItemContextMenu(clickedItem);
            e.Handled = true;
            return;
        }
        var clickedPath = sceneGeometrys.Where(UIHelper.IsPlayablePath).Reverse()
            .FirstOrDefault(item => IsPointOnPath(item, point));
        if (clickedPath != null)
        {
            _view.LayoutItemsComboBox.SelectedItem = clickedPath;
            ShowLayoutItemContextMenu(clickedPath);
            e.Handled = true;
            return;
        }
        if (_pathHelper != null)
            _pathHelper.HandleMouseRightButtonDown(e);
    }

    /// <summary>
    /// Configures location specific tools.
    /// </summary>
    internal void ConfigureViewSpecificTools()
    {
        string? locationName = locationService.Get(_locationId)?.ViewName;
        _view.DrawStartImageViewAreaButton.Visibility = string.Equals(
            locationName,
            UIHelper.StartImageViewName,
            StringComparison.OrdinalIgnoreCase)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    /// <summary>
    /// Performs the controller operation 'Begin Start Image View Button Area'.
    /// </summary>
    internal void BeginStartImageViewButtonArea()
    {
        string? locationName = locationService.Get(_locationId)?.ViewName;
        if (!string.Equals(locationName, UIHelper.StartImageViewName, StringComparison.OrdinalIgnoreCase))
        {
            StudioMessageBox.Show(
                "The location-button placement area can only be edited on StartImage.",
                "Start Image Placement Area",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        SceneGeometryViewModel? item = sceneGeometrys.FirstOrDefault(candidate =>
            string.Equals(candidate.ItemName, UIHelper.StartImageButtonAreaItemName, StringComparison.OrdinalIgnoreCase));
        if (item == null)
        {
            item = new SceneGeometryViewModel
            {
                ViewId = _locationId,
                ItemName = UIHelper.StartImageButtonAreaItemName,
                MajorItemType = MajorGeometryEnum.Decoration.ToString(),
                ItemType = GeoetryTypeEnum.Polygon.ToString(),
                IsVisible = true,
                ZIndex = sceneGeometrys.Select(value => value.ZIndex).DefaultIfEmpty(0).Max() + 1
            };
            item.SceneId = _activeScene?.LayoutSceneId;
            item.SceneGeometryId = viewDesignerRepository.InsertSceneGeometry(item.ToEntity());
            sceneGeometrys.Add(item);
            _view.LayoutItemsComboBox.ItemsSource = sceneGeometrys;
        robotHelper.sceneGeometrys = sceneGeometrys;
            _view.TotalLayoutItemsLabel.Content = sceneGeometrys.Count;
        }
        else
        {
            RemoveRenderedItem(item.SceneGeometryId);
            item.CurrentPoints.Clear();
        }

        _view.LayoutItemsComboBox.SelectedItem = item;
        SetSceneGeometry(item);
        StartDrawing();
        MarkDirty();
    }

    /// <summary>
    /// Finds layout item from source.
    /// </summary>
    private bool TrySelectAirlinerBehindKeyframe(MouseButtonEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0)
        {
            return false;
        }
        var airplane = StudioAirlinerHitTest.FindAt(_view.DesignCanvas, e.GetPosition(_view.DesignCanvas));
        if (airplane?.Tag is not SceneGeometryViewModel item)
        {
            return false;
        }
        _view.LayoutItemsComboBox.SelectedItem = item;
        SetSceneGeometry(item);
        if (e.ChangedButton == MouseButton.Right && airplane.ContextMenu is not null)
        {
            airplane.ContextMenu.PlacementTarget = airplane;
            airplane.ContextMenu.IsOpen = true;
        }
        e.Handled = true;
        return true;
    }

    private SceneGeometryViewModel? FindLayoutItemFromSource(DependencyObject? source)
    {
        for (var current = source; current != null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is FrameworkElement { Tag: SceneGeometryViewModel item }) return item;
            if (current is FrameworkElement { Tag: PathNodeDragInfo node }) return node.Item;
        }
        return null;
    }

    /// <summary>
    /// Shows layout item context menu.
    /// </summary>
    private void ShowLayoutItemContextMenu(SceneGeometryViewModel item)
    {
        var selectedPerson = _view.DesignCanvas.Children.OfType<PersonUC>()
            .FirstOrDefault(candidate => ReferenceEquals(candidate.Tag, item));
        if (selectedPerson != null)
        {
            ConfigurePersonMenu(selectedPerson, item);
            selectedPerson.ContextMenu.PlacementTarget = selectedPerson;
            selectedPerson.ContextMenu.IsOpen = true;
            return;
        }
        var menu = new ContextMenu { PlacementTarget = _view.DesignCanvas, Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint };
        if (string.Equals(LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.ComponentKind, "Airplane", StringComparison.OrdinalIgnoreCase))
        {
            var airplane = _view.DesignCanvas.Children.OfType<AirplaneUC>()
                .FirstOrDefault(candidate => ReferenceEquals(candidate.Tag, item));
            var taxiPathMenu = new MenuItem { Header = "Path" };
            PopulateAirplaneTaxiPathMenu(taxiPathMenu, item);
            taxiPathMenu.SubmenuOpened += (_, _) =>
            {
                taxiPathMenu.Items.Clear();
                PopulateAirplaneTaxiPathMenu(taxiPathMenu, item);
            };
            var taxi = new MenuItem { Header = "Start", IsEnabled = airplane != null };
            taxi.Click += async (_, _) =>
            {
                if (airplane != null) await StartAirplaneTaxiAsync(item, airplane);
            };
            menu.Items.Add(taxiPathMenu);
            menu.Items.Add(taxi);
            var facingMenu = new MenuItem { Header = "Facing" };
            var faceLeft = new MenuItem { Header = "Left", IsCheckable = true, IsChecked = !(LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.IsFacingRight ?? false) };
            var faceRight = new MenuItem { Header = "Right", IsCheckable = true, IsChecked = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.IsFacingRight ?? false };
            faceLeft.Click += (_, _) => SetAirplaneFacing(item, airplane, false);
            faceRight.Click += (_, _) => SetAirplaneFacing(item, airplane, true);
            facingMenu.Items.Add(faceLeft); facingMenu.Items.Add(faceRight);
            menu.Items.Add(facingMenu);
            menu.Items.Add(new Separator());
        }
        if (UIHelper.IsPlayablePath(item))
        {
            var addKeyframe = (MenuItem)_view.FindResource("AddPathKeyframeMenuItemResource");
            addKeyframe.IsEnabled = KeyframeViewName is not null && KeyframeSceneName is not null;
            menu.Items.Add(addKeyframe);
            menu.Items.Add((MenuItem)_view.FindResource("ShowKeyframePanelMenuItemResource"));
            var assigned = new SceneLayoutComponentAssignmentService()
                .GetAssigned(item.SceneGeometryId);
            var settingsItem = new MenuItem
            {
                Header = assigned is null ? "Geometry Settings..." : $"{assigned.Name} Size / Path Settings..."
            };
            settingsItem.Click += (_, _) => ShowPathProductionSettings(item);
            menu.Items.Add(settingsItem);
            menu.Items.Add(new Separator());
        }
        if (string.Equals(
                LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.ComponentKind,
                "TicketKiosk",
                StringComparison.OrdinalIgnoreCase))
        {
            TicketKioskUC? kiosk = _view.DesignCanvas.Children
                .OfType<TicketKioskUC>()
                .FirstOrDefault(candidate => ReferenceEquals(candidate.Tag, item));
            var settingsItem = new MenuItem
            {
                Header = "Ticket Kiosk Properties...",
                IsEnabled = kiosk != null
            };
            settingsItem.Click += (_, _) =>
            {
                if (kiosk != null)
                {
                    ShowTicketKioskSettings(kiosk, item);
                }
            };
            menu.Items.Add(settingsItem);
            menu.Items.Add(new Separator());
        }
        AddZOrderMenuItems(menu, item);
        menu.Items.Add(new Separator());
        AddLayoutItemMaintenanceMenuItems(menu, item, allowReplace: ResolveLayoutType(item.ItemType) != GeoetryTypeEnum.NotSet);
        menu.IsOpen = true;
    }

    /// <summary>
    /// Sets airplane facing.
    /// </summary>
    internal void SetAirplaneFacing(SceneGeometryViewModel item, AirplaneUC? airplane, bool facingRight)
    {
        if (item.ControlProperties is not { } properties)
        {
            return;
        }
        properties.Properties["IsFacingRight"] = facingRight ? "true" : "false";
        if (airplane != null)
        {
            airplane.IsFacingRight = facingRight;
        }
        MarkDirty();
    }

    /// <summary>
    /// Adds layout item maintenance menu items.
    /// </summary>
    public void AddLayoutItemMaintenanceMenuItems(ContextMenu menu, SceneGeometryViewModel item, bool allowReplace)
    {
        var propertiesItem = (MenuItem)_view.FindResource("LayoutItemPropertiesMenuResource");
        propertiesItem.DataContext = item;
        menu.Items.Add(propertiesItem);
        var replaceItem = new MenuItem { Header = "Replace / Redraw Visual...", IsEnabled = allowReplace };
        var deleteItem = new MenuItem { Header = string.Equals(item.ItemType, "Path", StringComparison.OrdinalIgnoreCase) ? "Delete Path..." : "Delete Layout Item...", Foreground = Brushes.DarkRed };
        replaceItem.Click += (_, _) => ReplaceLayoutItemVisual(item);
        deleteItem.Click += (_, _) => DeleteLayoutItem(item);
        menu.Items.Add(replaceItem);
        menu.Items.Add(deleteItem);
    }

    /// <summary>
    /// Performs the controller operation 'Replace Layout Item Visual'.
    /// </summary>
    private void ReplaceLayoutItemVisual(SceneGeometryViewModel item)
    {
        var result = StudioMessageBox.Show(
            $"Replace the visual for '{item.ItemName}'?\n\nThe item name, assignments, production settings, and connections will be kept. Its current points will be cleared so you can draw it again.",
            "Replace Layout Item Visual", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;

        RemoveRenderedItem(item.SceneGeometryId);
        item.CurrentPoints.Clear();
        item.ItemDataJson = null;
        _view.LayoutItemsComboBox.SelectedItem = item;
        SetSceneGeometry(item);
        StartDrawing();
        MarkDirty();
    }

    /// <summary>
    /// Creates a new layout item from a published Studio component and places it at the requested canvas position.
    /// </summary>
    internal void AddLayoutComponent(StudioViewComponentModel component, Point position)
    {
        ArgumentNullException.ThrowIfNull(component);
        bool isRobot = string.Equals(component.ComponentKind, "Robot", StringComparison.OrdinalIgnoreCase);
        string baseName = string.IsNullOrWhiteSpace(component.Name) ? "Component" : component.Name.Trim();
        string name = baseName; int suffix = 2;
        while (sceneGeometrys.Any(item => string.Equals(item.ItemName, name, StringComparison.OrdinalIgnoreCase)))
            name = baseName + suffix++;
        var item = new SceneGeometryViewModel
        {
            ViewId = _locationId,
            ItemName = name,
            MajorItemType = isRobot ? "Robot" : MajorGeometryEnum.Decoration.ToString(),
            ItemType = isRobot ? "Robot" : GeometryTypeEnum.Image.ToString(),
            X = Math.Max(0, position.X - component.InitialWidth / 2),
            Y = Math.Max(0, position.Y - component.InitialHeight / 2),
            Width = component.InitialWidth,
            Height = component.InitialHeight,
            IsVisible = true,
            ZIndex = sceneGeometrys.Select(value => value.ZIndex).DefaultIfEmpty(0).Max() + 1,
            MetadataJson = JsonSerializer.Serialize(new LayoutComponentMetadata(component.StudioLayoutComponentId, component.ImagePath, component.ComponentKind,
                DefinitionPath: component.DefinitionPath))
        };
        item.SceneId = _activeScene?.LayoutSceneId;
        item.SceneGeometryId = viewDesignerRepository.InsertSceneGeometry(item.ToEntity());
        sceneGeometrys.Add(item);
        _view.LayoutItemsComboBox.SelectedItem = item;
        if (isRobot)
        {
            robotHelper.SetupConfigurerobot("StudioRobot_" + item.SceneGeometryId, item);
            robotHelper.SelectRobotForResize(item);
        }
        else
        {
            PlayALayout(item);
            SelectAirplaneForResize(item);
            SelectAirliner3DForResize(item);
        }
        _view.TotalLayoutItemsLabel.Content = sceneGeometrys.Count;
        MarkDirty();
    }

    /// <summary>
    /// Adds factory control panel.
    /// </summary>
    internal void AddFactoryControlPanel()
    {
        string baseName = "FactoryPanel"; string name = baseName; int suffix = 2;
        while (sceneGeometrys.Any(item => string.Equals(item.ItemName, name, StringComparison.OrdinalIgnoreCase)))
            name = baseName + suffix++;
        var metadata = new LayoutComponentMetadata(0, string.Empty, FactoryControlPanelKind,
            FactoryControlPanelMode.Lever, string.Empty, "PersonActive", 65);
        var item = new SceneGeometryViewModel
        {
            ViewId = _locationId,
            ItemName = name,
            MajorItemType = MajorGeometryEnum.Decoration.ToString(),
            ItemType = GeometryTypeEnum.Image.ToString(),
            X = 885,
            Y = 450,
            Width = 150,
            Height = 180,
            IsVisible = true,
            ZIndex = sceneGeometrys.Select(value => value.ZIndex).DefaultIfEmpty(0).Max() + 1,
            MetadataJson = JsonSerializer.Serialize(metadata)
        };
        item.SceneId = _activeScene?.LayoutSceneId;
        item.SceneGeometryId = viewDesignerRepository.InsertSceneGeometry(item.ToEntity());
        sceneGeometrys.Add(item); PlayALayout(item); _view.LayoutItemsComboBox.SelectedItem = item;
        SelectFactoryPanelForResize(item);
        _view.TotalLayoutItemsLabel.Content = sceneGeometrys.Count; MarkDirty();
    }

    /// <summary>
    /// Adds person control.
    /// </summary>
    internal void AddPersonControl()
    {
        ShowAvatarPicker();
    }

    /// <summary>
    /// Adds person control.
    /// </summary>
    internal void AddPersonControl(AvatarModel avatar, Point? position = null)
    {
        string baseName = string.IsNullOrWhiteSpace(avatar.Name) ? "PersonActive" : avatar.Name.Trim(); string name = baseName; int suffix = 2;
        while (sceneGeometrys.Any(item => string.Equals(item.ItemName, name, StringComparison.OrdinalIgnoreCase)))
            name = baseName + suffix++;
        var metadata = new LayoutComponentMetadata(0, string.Empty, PersonControlKind,
            StartActivity: PersonActivity.Idle, PersonIsDragEnabled: true, PersonArmEditingEnabled: true,
            AvatarSettingsJson: avatar.SettingsJson);
        var item = new SceneGeometryViewModel
        {
            ViewId = _locationId,
            ItemName = name,
            MajorItemType = MajorGeometryEnum.Decoration.ToString(),
            ItemType = GeometryTypeEnum.Image.ToString(),
            X = position?.X - 150 ?? 810,
            Y = position?.Y - 200 ?? 500,
            Width = 300,
            Height = 400,
            IsVisible = true,
            ZIndex = sceneGeometrys.Select(value => value.ZIndex).DefaultIfEmpty(0).Max() + 1,
            MetadataJson = JsonSerializer.Serialize(metadata)
        };
        item.SceneId = _activeScene?.LayoutSceneId;
        item.SceneGeometryId = viewDesignerRepository.InsertSceneGeometry(item.ToEntity());
        sceneGeometrys.Add(item); PlayALayout(item); _view.LayoutItemsComboBox.SelectedItem = item;
        SelectPersonForResize(item);
        _view.TotalLayoutItemsLabel.Content = sceneGeometrys.Count; MarkDirty();
    }

    /// <summary>
    /// Shows avatar picker.
    /// </summary>
    private void ShowAvatarPicker()
    {
        IReadOnlyList<AvatarModel> avatars = new AvatarService().GetAll();
        if (avatars.Count == 0)
        {
            StudioMessageBox.Show("No avatars have been saved yet. Create and save an avatar in Avatar Designer first.",
                "Select Avatar", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var list = new ListBox { ItemsSource = avatars, DisplayMemberPath = nameof(AvatarModel.Name), MinWidth = 240, Margin = new Thickness(0, 0, 12, 0) };
        var preview = new PersonUC { Width = 270, Height = 360, IsDragEnabled = false, IsArmEditingEnabled = false };
        var description = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0), MaxWidth = 240 };
        var right = new StackPanel(); right.Children.Add(preview); right.Children.Add(description);
        var content = new Grid { Margin = new Thickness(16) };
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(300) });
        Grid.SetColumn(right, 1); content.Children.Add(list); content.Children.Add(right);
        var select = new Button { Content = "Add selected avatar", Width = 145, Height = 30, IsDefault = true, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        right.Children.Add(select);
        var window = new Window
        {
            Title = "Drag an Avatar to the Canvas or Airplane",
            Owner = _hostWindow ?? Window.GetWindow(_view),
            Content = content,
            Width = 610,
            Height = 590,
            MinWidth = 560,
            MinHeight = 520,
            ResizeMode = ResizeMode.CanResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false
        };
        void Refresh()
        {
            if (list.SelectedItem is not AvatarModel value) return;
            description.Text = value.Description;
            try { preview.AvatarSettingsJson = value.SettingsJson; }
            catch (Exception) { description.Text = "This avatar could not be previewed."; }
        }
        Point dragStart = new();
        list.PreviewMouseLeftButtonDown += (_, e) => dragStart = e.GetPosition(list);
        list.PreviewMouseMove += (_, e) =>
        {
            if (e.LeftButton != MouseButtonState.Pressed || list.SelectedItem is not AvatarModel value) return;
            Point current = e.GetPosition(list);
            if (Math.Abs(current.X - dragStart.X) < SystemParameters.MinimumHorizontalDragDistance
                && Math.Abs(current.Y - dragStart.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            DragDrop.DoDragDrop(list, new DataObject(AvatarDragFormat, value), DragDropEffects.Copy);
        };
        list.SelectionChanged += (_, _) => Refresh();
        list.MouseDoubleClick += (_, _) => Accept(); select.Click += (_, _) => Accept();
        void Accept() { if (list.SelectedItem is not AvatarModel value) return; AddPersonControl(value); }
        list.SelectedIndex = 0;
        window.Show();
    }

  

    

   

    

   


   

    /// <summary>
    /// Builds and assigns the designer context menu for a person/avatar control. NOTE: Context-menu UI is constructed in C#.
    /// </summary>
    private void ConfigurePersonMenu(PersonUC person, SceneGeometryViewModel item)
    {
        var menu = new ContextMenu();
        var settings = new MenuItem { Header = "Person Settings..." };
        settings.Click += (_, _) => ShowPersonSettings(person, item);
        menu.Items.Add(settings); menu.Items.Add(new Separator());
        AddZOrderMenuItems(menu, item); menu.Items.Add(new Separator());
        AddLayoutItemMaintenanceMenuItems(menu, item, allowReplace: false);
        AddComponentMovementMenuItems(menu);
        person.ContextMenu = menu;
        person.PreviewMouseRightButtonDown -= PersonPreviewMouseRightButtonDown;
        person.PreviewMouseRightButtonDown += PersonPreviewMouseRightButtonDown;
    }

    /// <summary>
    /// Shows person settings.
    /// </summary>
    private void PersonPreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is PersonUC person && person.Tag is SceneGeometryViewModel item && person.ContextMenu is not null)
        {
            _view.LayoutItemsComboBox.SelectedItem = item;
            person.ContextMenu.PlacementTarget = person;
            person.ContextMenu.IsOpen = true;
            e.Handled = true;
        }
    }

    private void ShowPersonSettings(PersonUC person, SceneGeometryViewModel item)
    {
        LayoutComponentMetadata metadata = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)
            ?? new LayoutComponentMetadata(0, string.Empty, PersonControlKind);
        var activity = new ComboBox { ItemsSource = Enum.GetValues<PersonActivity>(), SelectedItem = metadata.StartActivity, Margin = new Thickness(0, 3, 0, 8) };
        var role = new ComboBox { ItemsSource = Enum.GetValues<PersonRole>(), SelectedItem = metadata.Role, Margin = new Thickness(0, 3, 0, 8) };
        var runtimeDrag = new CheckBox { Content = "Person can be dragged at runtime", IsChecked = metadata.PersonIsDragEnabled, Margin = new Thickness(0, 3, 0, 8) };
        var armEditing = new CheckBox { Content = "Arm can be moved with the mouse", IsChecked = metadata.PersonArmEditingEnabled, Margin = new Thickness(0, 3, 0, 8) };
        var savedAvatars = new AvatarService().GetAll();
        var avatarChoice = new ComboBox { ItemsSource = savedAvatars, DisplayMemberPath = nameof(AvatarModel.Name), Margin = new Thickness(0, 3, 0, 8) };
        var avatarJson = new TextBox
        {
            Text = metadata.AvatarSettingsJson,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Height = 120,
            Margin = new Thickness(0, 3, 0, 12),
            ToolTip = "Optional PersonAvatarSettings JSON. Leave empty to use the default avatar."
        };
        var form = new StackPanel { Margin = new Thickness(16) };
        form.Children.Add(new TextBlock { Text = "Role" }); form.Children.Add(role);
        form.Children.Add(new TextBlock { Text = "Starting activity" }); form.Children.Add(activity);
        form.Children.Add(runtimeDrag); form.Children.Add(armEditing);
        form.Children.Add(new TextBlock { Text = "Saved avatar" }); form.Children.Add(avatarChoice);
        form.Children.Add(new TextBlock { Text = "Avatar settings JSON (optional)" }); form.Children.Add(avatarJson);
        avatarChoice.SelectionChanged += (_, _) =>
        {
            if (avatarChoice.SelectedItem is AvatarModel selected) avatarJson.Text = selected.SettingsJson;
        };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Content = "Cancel", Width = 85, Margin = new Thickness(0, 0, 8, 0), IsCancel = true };
        var save = new Button { Content = "Save", Width = 85, IsDefault = true }; buttons.Children.Add(cancel); buttons.Children.Add(save); form.Children.Add(buttons);
        var window = new Window
        {
            Title = $"Person Settings - {item.ItemName}",
            Owner = _hostWindow ?? Window.GetWindow(_view),
            Width = 480,
            Height = 490,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = form
        };
        save.Click += (_, _) =>
        {
            if (activity.SelectedItem is not PersonActivity selectedActivity || role.SelectedItem is not PersonRole selectedRole) return;
            string json = avatarJson.Text.Trim();
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    PersonAvatarSettings.FromJson(json);
                    json = Catori.Studio.Dev.UserControls.Objects.CodeGenerators.PersonAvatarRoleNormalizer.Apply(json, selectedRole.ToString());
                }
                catch (Exception ex) { StudioMessageBox.Show($"Avatar settings JSON is invalid.\n\n{ex.Message}", "Person Settings"); return; }
            }
            var updated = metadata with
            {
                ComponentKind = PersonControlKind,
                StartActivity = selectedActivity,
                PersonIsDragEnabled = runtimeDrag.IsChecked == true,
                PersonArmEditingEnabled = armEditing.IsChecked == true,
                AvatarSettingsJson = json,
                Role = selectedRole
            };
            item.MetadataJson = JsonSerializer.Serialize(updated); person.CurrentActivity = selectedActivity;
            person.IsArmEditingEnabled = updated.PersonArmEditingEnabled;
            person.Role = updated.Role;
            if (!string.IsNullOrWhiteSpace(json)) person.AvatarSettingsJson = json;
            MarkDirty(); window.DialogResult = true;
        };
        window.ShowDialog();
    }


    /// <summary>
    /// Updates person bounds.
    /// </summary>
    private void UpdatePersonBounds(PersonUC person)
    {
        if (person.Tag is not SceneGeometryViewModel item) return;
        item.X = VisualHelper.NormalizeCanvasCoordinate(Canvas.GetLeft(person)); 
        item.Y = VisualHelper.NormalizeCanvasCoordinate(Canvas.GetTop(person));
        item.Width = person.ActualWidth > 0 ? person.ActualWidth : person.Width; 
        item.Height = person.ActualHeight > 0 ? person.ActualHeight : person.Height;
        MarkDirty();
    }

    /// <summary>
    /// Builds and assigns the designer context menu for a factory control panel. NOTE: Context-menu UI is constructed in C#.
    /// </summary>
    private void ConfigureFactoryPanelMenu(FactoryControlPanelUC panel, SceneGeometryViewModel item)
    {
        var menu = new ContextMenu();
        var settings = new MenuItem { Header = "Control Panel Settings..." };
        settings.Click += (_, _) => ShowFactoryPanelSettings(panel, item);
        menu.Items.Add(settings); menu.Items.Add(new Separator());
        AddZOrderMenuItems(menu, item); menu.Items.Add(new Separator());
        AddLayoutItemMaintenanceMenuItems(menu, item, allowReplace: false);
        AddComponentMovementMenuItems(menu);
        panel.ContextMenu = menu;
        panel.PreviewMouseRightButtonDown += (_, e) =>
        {
            e.Handled = true; _view.LayoutItemsComboBox.SelectedItem = item;
            menu.PlacementTarget = panel; menu.IsOpen = true;
        };
    }

    /// <summary>
    /// Shows factory panel settings.
    /// </summary>
    private void ShowFactoryPanelSettings(FactoryControlPanelUC panel, SceneGeometryViewModel item)
    {
        LayoutComponentMetadata metadata = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)
            ?? new LayoutComponentMetadata(0, string.Empty, FactoryControlPanelKind);
        var mode = new ComboBox { ItemsSource = Enum.GetValues<FactoryControlPanelMode>(), SelectedItem = metadata.PanelMode, Margin = new Thickness(0, 3, 0, 8) };
        var target = new ComboBox
        {
            ItemsSource = sceneGeometrys.Where(UIHelper.IsPlayablePath).Select(path => path.ItemName).OrderBy(name => name).ToList(),
            IsEditable = true,
            Text = metadata.AnimationTargetName,
            Margin = new Thickness(0, 3, 0, 8)
        };
        var person = new ComboBox
        {
            ItemsSource = sceneGeometrys.Where(value => string.Equals(LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(value)?.ComponentKind, "PersonUC", StringComparison.OrdinalIgnoreCase)).Select(value => value.ItemName).OrderBy(name => name).ToList(),
            IsEditable = true,
            Text = metadata.TargetPersonName,
            Margin = new Thickness(0, 3, 0, 8)
        };
        var radius = new TextBox { Text = metadata.ActivationRadius.ToString(System.Globalization.CultureInfo.InvariantCulture), Margin = new Thickness(0, 3, 0, 12) };
        var form = new StackPanel { Margin = new Thickness(16) };
        form.Children.Add(new TextBlock { Text = "Control type" }); form.Children.Add(mode);
        form.Children.Add(new TextBlock { Text = "Animation path to start" }); form.Children.Add(target);
        form.Children.Add(new TextBlock { Text = "Target person control name" }); form.Children.Add(person);
        form.Children.Add(new TextBlock { Text = "Activation radius" }); form.Children.Add(radius);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Content = "Cancel", Width = 85, Margin = new Thickness(0, 0, 8, 0), IsCancel = true };
        var save = new Button { Content = "Save", Width = 85, IsDefault = true }; buttons.Children.Add(cancel); buttons.Children.Add(save); form.Children.Add(buttons);
        var window = new Window
        {
            Title = $"Control Panel Settings - {item.ItemName}",
            Owner = _hostWindow ?? Window.GetWindow(_view),
            Width = 430,
            Height = 350,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = form
        };
        save.Click += (_, _) =>
        {
            if (mode.SelectedItem is not FactoryControlPanelMode selectedMode) return;
            if (!double.TryParse(radius.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double selectedRadius) || selectedRadius <= 0)
            { StudioMessageBox.Show("Activation radius must be greater than zero.", "Control Panel Settings"); return; }
            var updated = metadata with
            {
                ComponentKind = FactoryControlPanelKind,
                PanelMode = selectedMode,
                AnimationTargetName = target.Text.Trim(),
                TargetPersonName = person.Text.Trim(),
                ActivationRadius = selectedRadius
            };
            item.MetadataJson = JsonSerializer.Serialize(updated); panel.Mode = selectedMode;
            panel.AnimationTargetName = updated.AnimationTargetName; panel.ActivationRadius = selectedRadius;
            MarkDirty(); window.DialogResult = true;
        };
        window.ShowDialog();
    }




    /// <summary>
    /// Updates factory panel bounds.
    /// </summary>
    private void UpdateFactoryPanelBounds(FactoryControlPanelUC panel)
    {
        if (panel.Tag is not SceneGeometryViewModel item) return;
        item.X = VisualHelper.NormalizeCanvasCoordinate(Canvas.GetLeft(panel)); 
        item.Y = VisualHelper.NormalizeCanvasCoordinate(Canvas.GetTop(panel));
        item.Width = panel.ActualWidth > 0 ? panel.ActualWidth : panel.Width; 
        item.Height = panel.ActualHeight > 0 ? panel.ActualHeight : panel.Height;
        MarkDirty();
    }

    /// <summary>
    /// Associates a published Studio component with an existing eligible layout/path item.
    /// </summary>
    internal void AssignLayoutComponent(SceneGeometryViewModel path, StudioViewComponentModel component)
    {
        if (!UIHelper.IsPlayablePath(path)) throw new InvalidOperationException("Components can only be attached to a drawn path.");
        new SceneLayoutComponentAssignmentService()
            .Assign(path.SceneGeometryId, component.StudioLayoutComponentId);
        _view.LayoutItemsComboBox.SelectedItem = path;
        StudioMessageBox.Show($"'{component.Name}' is now the animated component for '{path.ItemName}'.",
            "Layout Component Assigned", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    /// <summary>
    /// Adds Z-order commands to a context menu for the supplied layout item. NOTE: Menu UI is constructed in C#.
    /// </summary>
    public void AddZOrderMenuItems(ContextMenu menu, SceneGeometryViewModel item)
    {
        var bringFront = new MenuItem { Header = "Bring to Front" };
        var sendBack = new MenuItem { Header = "Send to Back" };
        var setExplicit = new MenuItem { Header = $"Set Z-Index... ({item.ZIndex})" };
        bringFront.Click += (_, _) => ChangeLayoutLayer(item, true);
        sendBack.Click += (_, _) => ChangeLayoutLayer(item, false);
        setExplicit.Click += (_, _) => ShowExplicitZIndex(item);
        menu.Items.Add(bringFront); menu.Items.Add(sendBack); menu.Items.Add(setExplicit);
    }

    /// <summary>
    /// Shows explicit zindex.
    /// </summary>
    private void ShowExplicitZIndex(SceneGeometryViewModel item)
    {
        var input = new TextBox { Text = item.ZIndex.ToString(), MinWidth = 180, Margin = new Thickness(0, 8, 0, 12) };
        var ok = new Button { Content = "Apply", Width = 80, IsDefault = true, HorizontalAlignment = HorizontalAlignment.Right };
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = $"Z-index for {item.ItemName}" });
        panel.Children.Add(input); panel.Children.Add(ok);
        var dialog = new Window
        {
            Title = "Set Z-Index",
            Content = panel,
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = _hostWindow ?? Window.GetWindow(_view),
            ShowInTaskbar = false
        };
        ok.Click += (_, _) =>
        {
            if (!long.TryParse(input.Text, out long value))
            { StudioMessageBox.Show(dialog, "Enter a whole number.", "Z-Index"); return; }
            SetLayoutZIndex(item, value); dialog.DialogResult = true;
        };
        dialog.ShowDialog();
    }

    /// <summary>
    /// Sets layout zindex.
    /// </summary>
    private void SetLayoutZIndex(SceneGeometryViewModel item, long value)
    {
        item.ZIndex = value;
        foreach (var visual in _view.DesignCanvas.Children.OfType<FrameworkElement>().Where(visual => ReferenceEquals(FindLayoutItemFromSource(visual), item)))
        {
            Panel.SetZIndex(visual, CanvasHelper.ToCanvasZ(value));
        }
        if (item.SceneGeometryId > 0)
            viewDesignerRepository.UpdateSceneGeometry(item.ToEntity());
        if (UIHelper.IsPlayablePath(item)) player.RenderPathVisual(item);
        else
        {
            var robot = _view.DesignCanvas.Children.OfType<RoboticArmUC>()
                .FirstOrDefault(candidate => ReferenceEquals(robotHelper.FindRobotLayoutItem(candidate), item));
            if (robot != null) Panel.SetZIndex(robot, CanvasHelper.ToCanvasZ(value));
            if (_renderedShapeVisuals.TryGetValue(item.SceneGeometryId, out var visuals))
                foreach (var visual in visuals) Panel.SetZIndex(visual, CanvasHelper.ToCanvasZ(value));
        }
        MarkDirty();
    }

    internal void RemovePartAssignment()
    {
        if (_selectedGeometry == null) return;

        _assignments.RemovePart(_selectedGeometry.SceneGeometryId);
        _view.PartSelectorControl.SetTarget(_selectedGeometry);
        _view.RefreshPartAssignmentIndicators();
        MarkDirty();
    }
    /// <summary>
    /// Deletes a layout item after performing the controller-side cleanup needed to remove its rendered and persisted state.
    /// </summary>
    internal void DeleteSelectedPathItem()
    {
        if (_view.LayoutItemsComboBox.SelectedItem is SceneGeometryViewModel item
            && string.Equals(item.ItemType, "Path", StringComparison.OrdinalIgnoreCase))
        {
            _pathHelper.SetLayoutItem(item, GetActivePathData(item));
            DeleteLayoutItem(item);
        }
    }

    private void DeleteLayoutItem(SceneGeometryViewModel item)
    {
        var result = StudioMessageBox.Show(
            $"Delete layout item '{item.ItemName}'?\n\nIts points, part assignment, production settings, and connections will also be removed from Studio.",
            "Delete Layout Item", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) return;
        try
        {
            if (item.SceneGeometryId > 0 && !viewDesignerRepository.DeleteSceneGeometry(item.SceneGeometryId))
                throw new InvalidOperationException("The layout item was not found in the Studio database.");
            RemoveRenderedItem(item.SceneGeometryId);
            sceneGeometrys.Remove(item);
            if (ReferenceEquals(_selectedGeometry, item))
            {
                _view.LayoutItemsComboBox.SelectedItem = null;
                SetSceneGeometry(null);
            }
            _view.TotalLayoutItemsLabel.Content = sceneGeometrys.Count;
            _view.RefreshPartAssignmentIndicators();
            MarkDirty();
        }
        catch (Exception ex)
        {
            StudioMessageBox.Show($"The layout item could not be deleted.\n\n{ex.Message}", "Delete Layout Item",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Determines whether point on path.
    /// </summary>
    private bool IsPointOnPath(SceneGeometryViewModel item, Point point)
    {
        if (string.IsNullOrWhiteSpace(item.ItemDataJson)) return false;
        try { return Geometry.Parse(GetActivePathData(item)).StrokeContains(new System.Windows.Media.Pen(Brushes.Transparent, 30), point); }
        catch (FormatException) { return false; }
    }

    /// <summary>
    /// Opens and applies production settings for a path, including actions and target-path choices.
    /// </summary>
    private void ShowPathProductionSettings(SceneGeometryViewModel path)
    {
        var service = new PathProductionSettingsService();
        var settings = service.Get(path.SceneGeometryId);
        if (string.Equals(settings.Action, nameof(ProductionAction.TransitionToView), StringComparison.OrdinalIgnoreCase)
            && settings.TargetViewId == null && settings.TargetLayoutItemId is long legacyTargetId)
        {
            settings.TargetViewId = viewDesignerRepository.GetAllSceneGeometrys()
                .FirstOrDefault(item => item.SceneGeometryId == legacyTargetId)?.ViewId;
        }
        string identity = $"{path.MajorItemType} {path.ItemType} {path.ItemName}";
        if (identity.Contains("drone", StringComparison.OrdinalIgnoreCase)
            && settings.TargetLayoutItemId == null && settings.Action == nameof(ProductionAction.None))
        {
            settings.RotateWithPath = false; settings.ControlWidth = 100; settings.ControlHeight = 100;
            settings.IsDeferred = true;
        }
        var locations = new ViewRepository().GetAll()
            .Select(location => new ViewTargetChoice(location.ViewId, location.ViewName));
        var sceneChoices = new ViewSceneRepository()
            .GetForView(_locationId)
            .Select(scene => new SceneTargetChoice(scene.LayoutSceneId, scene.SceneName));
        var objectChoices = sceneGeometrys.Where(item => item.SceneId == path.SceneId
            && !string.IsNullOrWhiteSpace(LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.ComponentKind))
            .Select(item => new PathObjectChoice(item.SceneGeometryId, item.ItemName))
            .OrderBy(item => item.DisplayName).ToList();
        var dialog = new PathProductionSettingsWindow(path, GetProductionTargetChoices(path.SceneId), locations, settings, sceneChoices, objectChoices)
        { Owner = Window.GetWindow(_view) };
        if (dialog.ShowDialog() != true) return;
        if ((string.Equals(dialog.Settings.Action, nameof(ProductionAction.StartPath), StringComparison.OrdinalIgnoreCase)
            || string.Equals(dialog.Settings.Action, nameof(ProductionAction.RevealAndStartPath), StringComparison.OrdinalIgnoreCase)))
        {
            if (dialog.Settings.TargetLayoutItemId is not long targetId)
            { StudioMessageBox.Show("StartPath requires a target path.", "Geometry Settings"); return; }
            var target = sceneGeometrys.FirstOrDefault(item => item.SceneGeometryId == targetId);
            if (target == null || !UIHelper.IsPlayablePath(target))
            { StudioMessageBox.Show("StartPath can only target another drawn path.", "Geometry Settings"); return; }
            if (WouldCreatePathCycle(path.SceneGeometryId, targetId, service))
            { StudioMessageBox.Show("That connection would create a path-start cycle.", "Geometry Settings"); return; }
        }
        if (string.Equals(dialog.Settings.Action, nameof(ProductionAction.TransitionToView), StringComparison.OrdinalIgnoreCase)
            && dialog.Settings.TargetViewId is not long)
        { StudioMessageBox.Show("TransitionToView requires a target location.", "Geometry Settings"); return; }
        if (dialog.Settings.Action == nameof(ProductionAction.RevealAndStartPath))
        {
            var targetComponent = sceneGeometrys.Where(item =>
                LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.TaxiPathLayoutItemId == dialog.Settings.TargetLayoutItemId).ToList();
            var sourceComponent = sceneGeometrys.FirstOrDefault(item =>
                LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.TaxiPathLayoutItemId == path.SceneGeometryId);
            if (targetComponent.Count != 1 || targetComponent[0] == sourceComponent)
            {
                StudioMessageBox.Show("Assign a different scene object to the target path before using RevealAndStartPath.", "Geometry Settings");
                return;
            }
        }
        if (dialog.Settings.TargetControlId is long targetControlId
            && !objectChoices.Any(choice => choice.Id == targetControlId))
        {
            StudioMessageBox.Show("Choose an object in the same scene.", "Geometry Settings");
            return;
        }
        service.Save(dialog.Settings);
        if ((string.Equals(dialog.Settings.Action, nameof(ProductionAction.StartPath), StringComparison.OrdinalIgnoreCase)
            || string.Equals(dialog.Settings.Action, nameof(ProductionAction.RevealAndStartPath), StringComparison.OrdinalIgnoreCase))
            && dialog.Settings.TargetLayoutItemId is long deferredTargetId)
        {
            var targetSettings = service.Get(deferredTargetId);
            if (!targetSettings.IsDeferred)
            {
                targetSettings.IsDeferred = true;
                service.Save(targetSettings);
            }
        }
        foreach (var item in sceneGeometrys)
        {
            if (_renderedPathLabels.TryGetValue(item.SceneGeometryId, out var label))
            {
                label.LabelName = GetPathLinkLabel(item);
            }
        }
        RefreshCurveTimings(true);
        MarkDirty();
    }

    /// <summary>
    /// Returns production target choices.
    /// </summary>
    private IReadOnlyList<PathTargetChoice> GetProductionTargetChoices(long? sceneId)
    {
        return sceneGeometrys
            .Where(item => item.SceneId == sceneId
                && string.Equals(item.ItemType, "Path", StringComparison.OrdinalIgnoreCase))
            .Select(item => new PathTargetChoice(item.SceneGeometryId, item.ViewId,
                string.Empty, item.ItemName))
            .OrderBy(choice => choice.ItemName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
    /// <summary>
    /// Checks whether assigning one path to start another would introduce a cycle in the production-path graph.
    /// </summary>
    internal string GetPathLinkLabel(SceneGeometryViewModel path)
    {
        var service = new PathProductionSettingsService();
        var settings = service.Get(path.SceneGeometryId);
        var links = new List<string>();
        if ((string.Equals(settings.Action, nameof(ProductionAction.StartPath), StringComparison.OrdinalIgnoreCase)
            || string.Equals(settings.Action, nameof(ProductionAction.RevealAndStartPath), StringComparison.OrdinalIgnoreCase))
            && settings.TargetLayoutItemId is long targetId)
        {
            var target = sceneGeometrys.FirstOrDefault(item => item.SceneGeometryId == targetId);
            links.Add($"→ {target?.ItemName ?? "Path"} [{targetId}]");
        }
        foreach (var source in sceneGeometrys)
        {
            if (!SceneControlSchema.IsGeometry(source.ItemType))
            {
                continue;
            }
            var sourceSettings = service.Get(source.SceneGeometryId);
            if ((string.Equals(sourceSettings.Action, nameof(ProductionAction.StartPath), StringComparison.OrdinalIgnoreCase)
            || string.Equals(sourceSettings.Action, nameof(ProductionAction.RevealAndStartPath), StringComparison.OrdinalIgnoreCase))
                && sourceSettings.TargetLayoutItemId == path.SceneGeometryId)
            {
                links.Add($"← {source.ItemName} [{source.SceneGeometryId}]");
            }
        }
        string lengthText = $"Length: {CatoriShared.Keyframes.SceneKeyframeStore.PathLength(GetActivePathData(path)):0.##} units";
        if (links.Count == 0)
        {
            return path.ItemName + Environment.NewLine + lengthText;
        }
        return $"{path.ItemName} [{path.SceneGeometryId}] " + string.Join("; ", links) + Environment.NewLine + lengthText;
    }

    private bool WouldCreatePathCycle(long sourceId, long targetId, PathProductionSettingsService service)
    {
        var visited = new HashSet<long> { sourceId };
        long current = targetId;
        while (visited.Add(current))
        {
            var settings = service.Get(current);
            if (!(string.Equals(settings.Action, nameof(ProductionAction.StartPath), StringComparison.OrdinalIgnoreCase)
            || string.Equals(settings.Action, nameof(ProductionAction.RevealAndStartPath), StringComparison.OrdinalIgnoreCase))
                || settings.TargetLayoutItemId is not long next) return false;
            current = next;
        }
        return true;
    }

    internal void ShowGeometryScenesList()
    {
        if (_activeScene == null || !SaveBeforeSceneChange())
        {
            return;
        }
        var geometries = new ObservableCollection<SceneGeometryViewModel>();
        foreach (var item in sceneGeometrys)
        {
            if (item.SceneId == _activeScene.LayoutSceneId && SceneControlSchema.IsGeometry(item.ItemType))
            {
                geometries.Add(SceneGeometryViewModel.FromEntity(item.ToEntity()));
            }
        }
        _view.ProductionEnumPopup.IsOpen = false;
        var dialog = new SceneGeometryListView(geometries, _locationId, _activeScene.LayoutSceneId)
        {
            Owner = _hostWindow ?? Window.GetWindow(_view),
            Title = "Scene Geometry",
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        dialog.ShowDialog();
        LoadSceneGeometry(_locationId);
        if (dialog.OpenContainersRequested)
        {
            OpenSceneContainers();
        }
        _view.RefreshPathRail();
        _view.RefreshPartAssignmentIndicators();
    }
}













