using CatoriUCLibrary.Views;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.UserControls.Controllers.Helpers;
using CatoriApp.Game.Objects.AnimationOnPath;
using ViewDesignerUserControls.Controllers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CatoriInterfaces.AvatarOutfits;
using CatoriUCLibrary.Objects.Outfits;

namespace ViewDesignerUserControls.Views;

public partial class ViewDesignerView : UserControl
{
    private readonly ViewDesignerViewController _controller;
    private readonly List<FrameworkElement> _partAssignmentMarkers = [];
    private bool _showPartAssignmentLabels = true;
    private bool _refreshingPathRail;

    public ViewDesignerViewModel model;
    public event EventHandler? RunwayViewRequested;
    public event EventHandler<ViewTransitionRequestedEventArgs>? ViewTransitionRequested;
    public ViewModel? View { get; }
    public string CatoriDatabasePath { get; }

    private readonly AirplaneUCHelper _airplaneHelper;
    private PlayerHelper player;


    /// <summary>
    /// Creates the view designer. The parameterless overload delegates to the
    /// location-aware constructor; the main constructor initializes WPF, the view model,
    /// controller, selector close handlers, and path-selection options.
    /// </summary>
    public ViewDesignerView()
        : this(null)
    {
    }

    /// <summary>
    /// Creates the view designer. The parameterless overload delegates to the
    /// location-aware constructor; the main constructor initializes WPF, the view model,
    /// controller, selector close handlers, and path-selection options.
    /// </summary>
    public ViewDesignerView(ViewModel? location, string catoriDatabasePath = "")
    {
        View = location;
        _airplaneHelper = new AirplaneUCHelper(this);
        CatoriDatabasePath = catoriDatabasePath;
        InitializeComponent();
        model = new ViewDesignerViewModel();
        _controller = new ViewDesignerViewController(this, location);
        player = _controller.Playback;
        InitializeRouteFlyout();
        InitializeDesignerZoom();
        PartSelectorControl.CloseRequested += (_, _) => PartSelectorControl.Visibility = Visibility.Collapsed;
        LayoutComponentSelectorControl.CloseRequested += (_, _) => LayoutComponentSelectorControl.Visibility = Visibility.Collapsed;
        PathSelectionModeComboBox.ItemsSource = Enum.GetValues<PathSelectionMode>();

        //ZoneTypesComboBox.ItemsSource = Enum.GetValues<UIZoneTypes>();
    }

    /// <summary>
    /// Completes designer initialization after the WPF control is loaded, configures
    /// location-specific tools, displays the toolbar, and renders part-assignment indicators.
    /// Displays an error dialog if initialization fails.
    /// </summary>
    private void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        AttachPauseShortcut();
        try
        {
            _controller.Loaded();
            _controller.ConfigureViewSpecificTools();
            _controller.ShowToolbar();
            RenderPartAssignmentIndicators();
        }
        catch (Exception ex)
        {
            StudioMessageBox.Show(
                $"The view designer could not finish loading.\n\n{ex.Message}",
                "View Designer",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Notifies the controller when the user changes the selected scene tab.
    /// Ignores bubbled SelectionChanged events originating from child controls.
    /// </summary>
    private void SceneTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, SceneTabs))
        {
            _controller.SelectScene();
        }
    }

    /// <summary>
    /// Enables or disables code generation for the currently selected scene.
    /// </summary>
    private void ShowKeyframeMarkersCheckBox_Click(object sender, RoutedEventArgs e)
    {
        _controller.RefreshKeyframeMarkers();
    }

    private void ShowPathLabelsCheckBox_Click(object sender, RoutedEventArgs e)
    {
        _controller.RefreshPathLabelVisibility();
    }

    private void IncludeSceneInGenerationCheckBox_Click(object sender, RoutedEventArgs e)
    {
        _controller.SetSceneGenerationEnabled(IncludeSceneInGenerationCheckBox.IsChecked == true);
    }

  

    /// <summary>
    /// Requests a change to the image associated with the current scene.
    /// </summary>
    private void ChangeSceneImageButton_Click(object sender, RoutedEventArgs e)
    {
        _controller.ChangeSceneImage();
    }

    /// <summary>
    /// Forwards a left-button press on the design canvas to the controller.
    /// </summary>
    private void OnDesignCanvasMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (canvasPanMode && IsNativeViewportInput(e.OriginalSource))
        {
            return;
        }
        if (IsKeyframePanelOpen)
        {
            e.Handled = !IsRotationAxisSource(e.OriginalSource as DependencyObject);
            return;
        }
        if (e.OriginalSource is DependencyObject source)
        {
            while (source != null && source is not System.Windows.Controls.Primitives.Thumb)
            {
                source = System.Windows.Media.VisualTreeHelper.GetParent(source);
            }
            if (source is System.Windows.Controls.Primitives.Thumb)
            {
                return;
            }
        }
        if (IsNativeViewportInput(e.OriginalSource) && !_controller.IsDrawingForNavigation)
        {
            return;
        }
        _controller.CanvasMouseLeftButtonDown(e);
    }

    /// <summary>
    /// Forwards design-canvas mouse movement to the controller for drawing or editing.
    /// </summary>
    private void OnDesignCanvasMouseMove(object sender, MouseEventArgs e)
    {
        if (IsNativeViewportInput(e.OriginalSource) && !DesignCanvas.IsMouseCaptured)
        {
            return;
        }
        if (IsKeyframePanelOpen)
        {
            return;
        }
        _controller.CanvasMouseMove(e);
    }

    /// <summary>
    /// Forwards a left-button release on the design canvas to the controller.
    /// </summary>
    private void OnDesignCanvasMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (IsNativeViewportInput(e.OriginalSource) && !DesignCanvas.IsMouseCaptured)
        {
            return;
        }
        if (IsKeyframePanelOpen)
        {
            return;
        }
        _controller.CanvasMouseLeftButtonUp(e);
    }


    /// <summary>
    /// Requests loading or changing the designer background image.
    /// </summary>
    private void LoadBackgroundButton_Click(object sender, RoutedEventArgs e)
    {
        _controller.LoadBackground();
    }

    /// <summary>
    /// Clears the zone currently being drafted.
    /// </summary>
    private void ClearZoneDraftButton_Click(object sender, RoutedEventArgs e)
    {
        _controller.ClearZoneDraft();
    }

    /// <summary>
    /// Shows the sizing panel when the associated label is hovered.
    /// </summary>
    private void Label_MouseEnter(object sender, MouseEventArgs e)
    {
        _controller.ShowSizingPanel();
    }

    /// <summary>
    /// Requests that the designer toolbar be shown.
    /// </summary>
    private void ShowToolbarButton_Click(object sender, RoutedEventArgs e)
    {
        _controller.ShowToolbar();
    }

    /// <summary>
    /// Requests that the designer toolbar be closed.
    /// </summary>
    private void CloseToolBarButton_Click(object sender, RoutedEventArgs e)
    {
        _controller.CloseToolbar();
    }


    /// <summary>
    /// Saves the current layout through the controller.
    /// </summary>
    private void SaveLayoutButton_Click(object sender, RoutedEventArgs e)
    {
        _controller.SaveLayout();
    }

    /// <summary>
    /// Makes the selected layout item current, refreshes its path controls, updates
    /// production-part UI, and enables commands that require a selected item.
    /// </summary>
    private void LayoutItemsComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SceneGeometryViewModel? selectedItem = (SceneGeometryViewModel?)LayoutItemsComboBox.SelectedItem;
        _controller.SetSceneGeometry(selectedItem);
        RefreshPathRail();
        CurrentProductionEnumText.Text = selectedItem?.ItemName ?? "No geometry selected";
        PartSelectorControl.SetTarget(_controller.IsProductionPartTarget(selectedItem) ? selectedItem : null);
        StartDrawingMenuItem.IsEnabled = true;
        CompleteDrawingMenuItem.IsEnabled = true;
        PlayCurrentButton.IsEnabled = selectedItem != null;
    }


    /// <summary>
    /// Opens layout-item maintenance.
    /// </summary>
    private void DesignerOptionsButton_Click(object sender, RoutedEventArgs e)
    {
        _controller.ShowLayoutItemListView();

    }

    /// <summary>
    /// Clears the point-status label, plays the selected layout animation, and starts
    /// the selected product line.
    /// </summary>
    private void PlayCurrentButton_Click(object sender, RoutedEventArgs e)
    {
        if (IsKeyframePanelOpen)
        {
            return;
        }
        if (_controller.TryPlayWorldPaths(false))
        {
            RefreshPlaybackDiagnostics();
            return;
        }
        player.StopProductLines();
        ShowPathLabelsCheckBox.IsChecked = false;
        _controller.RefreshPathLabelVisibility();
        _controller.PolygonPointsLabel = "";
        _controller.PlayALayout(_controller._selectedGeometry);
        player.RunSelectedProductLine(_controller._selectedGeometry, _controller.sceneGeometrys);
    }

    /// <summary>
    /// Opens the dialog used to maintain major layout-item types.
    /// </summary>
    private void EditMajorTypeButton_Click(object sender, RoutedEventArgs e)
    {
        MajorItemTypeListView view = new MajorItemTypeListView(model.MajorItemTypes);
        view.ShowDialog();
    }

    /// <summary>
    /// Opens the dialog used to maintain layout-item types.
    /// </summary>
    private void EditTypeButton_Click(object sender, RoutedEventArgs e)
    {
        ItemTypeListView view = new ItemTypeListView();
        view.ShowDialog();
    }

    /// <summary>
    /// Enters path-drawing mode and changes the cursor to a crosshair.
    /// </summary>
    private void MenuItem_Start_Click(object sender, RoutedEventArgs e)
    {
        Cursor = Cursors.Cross;
        _controller.StartDrawing();
    }

    /// <summary>
    /// Completes path drawing and restores the normal arrow cursor.
    /// </summary>
    private void MenuItem_Complete_Click(object sender, RoutedEventArgs e)
    {
        Cursor = Cursors.Arrow;
        _controller.StopDrawing();
    }

    /// <summary>
    /// Begins drawing the clickable area associated with a start-image location button.
    /// </summary>
    private void DrawStartImageViewAreaButton_Click(object sender, RoutedEventArgs e)
    {
        Cursor = Cursors.Cross;
        _controller.BeginStartImageViewButtonArea();
    }

    /// <summary>
    /// Refreshes the path editor for the selected layout item. Hides the editor when
    /// the selection is not path-based and uses _refreshingPathRail to suppress
    /// selection-change callbacks while controls are being repopulated.
    /// </summary>
    private void AddPathKeyframe_Click(object sender, RoutedEventArgs e)
    {
        _controller.AddKeyframeAtContextPoint();
    }

    internal void RefreshPathRail()
    {
        _controller.RefreshKeyframeMarkers();
        _controller.RefreshCurveTimings();
        _refreshingPathRail = true;
        var item = _controller._selectedGeometry;
        if (item == null || !_controller.IsPathLayoutItem(item))
        {
            PathRail.Visibility = Visibility.Collapsed;
            _refreshingPathRail = false;
            return;
        }
        PathRail.Visibility = ShowPathPanelCheckBox.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        LayoutItemPathSet set = _controller.GetSelectedPathSet();
        LayoutPathsList.ItemsSource = null;
        LayoutPathsList.ItemsSource = set.Paths.OrderBy(path => path.Order).ToList();
        PathSelectionModeComboBox.SelectedItem = set.SelectionMode;
        LayoutPathsList.SelectedIndex = Math.Clamp(_controller.GetSelectedPathIndex(), 0, set.Paths.Count - 1);
        _refreshingPathRail = false;
    }

    /// <summary>
    /// Selects a path in the controller when the user changes the path-list selection.
    /// Suppressed while RefreshPathRail is rebuilding the UI.
    /// </summary>
    private void LayoutPathsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_refreshingPathRail && LayoutPathsList.SelectedIndex >= 0) _controller.SelectPath(LayoutPathsList.SelectedIndex);
    }

    /// <summary>
    /// Updates the path-selection strategy for the selected layout item.
    /// </summary>
    private void PathSelectionModeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_refreshingPathRail && PathSelectionModeComboBox.SelectedItem is PathSelectionMode mode) _controller.SetPathSelectionMode(mode);
    }

    /// <summary>
    /// Adds a path to the selected layout item and refreshes the path editor.
    /// </summary>
    private void AddPath_Click(object sender, RoutedEventArgs e) { _controller.AddPath(); RefreshPathRail(); }
    /// <summary>
    /// Duplicates the selected path and refreshes the path editor.
    /// </summary>
    private void DuplicatePath_Click(object sender, RoutedEventArgs e) { _controller.DuplicatePath(); RefreshPathRail(); }
    /// <summary>
    /// Deletes the selected path and refreshes the path editor.
    /// </summary>
    private void DeleteEntirePath_Click(object sender, RoutedEventArgs e)
    {
        _controller.DeleteSelectedPathItem();
        RefreshPathRail();
    }

    private void DeletePath_Click(object sender, RoutedEventArgs e) { _controller.DeletePath(); RefreshPathRail(); }
    /// <summary>
    /// Removes the last point from the selected path and refreshes the path editor.
    /// </summary>
    private void DeleteLastPathPoint_Click(object sender, RoutedEventArgs e) { _controller.DeleteLastPathPoint(); RefreshPathRail(); }
    /// <summary>
    /// Persists edited metadata for the LayoutPath stored in the sender's Tag and then
    /// refreshes the path editor.
    /// </summary>
    private void PathMetadata_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: LayoutPath path }) _controller.UpdatePathMetadata(path);
        RefreshPathRail();
    }

    /// <summary>
    /// Builds and opens a popup containing the available layout items so the current
    /// production item can be changed.
    /// NOTE: This method constructs WPF controls in C# and therefore violates the
    /// project's rule that visual UI belongs in XAML. Candidate for later cleanup.
    /// </summary>
    private void ProductionEnumIndicator_MouseEnter(object sender, MouseEventArgs e)
    {
        ProductionEnumOptionsPanel.Children.Clear();
        var selected = LayoutItemsComboBox.SelectedItem as SceneGeometryViewModel;
        foreach (var item in LayoutItemsComboBox.Items.OfType<SceneGeometryViewModel>())
        {
            var option = new RadioButton
            {
                Content = item.ItemName,
                Tag = item,
                Foreground = Brushes.White,
                GroupName = "LayoutItem",
                Margin = new Thickness(4),
                FontSize = 14,
                IsChecked = ReferenceEquals(item, selected)
            };
            option.Click += ProductionEnumOption_Click;
            ProductionEnumOptionsPanel.Children.Add(option);
        }
        if (ProductionEnumOptionsPanel.Children.Count == 0)
            ProductionEnumOptionsPanel.Children.Add(new TextBlock
            { Text = "No geometry items", Foreground = Brushes.LightGray, Margin = new Thickness(4) });
        ProductionEnumPopup.IsOpen = true;
    }

    /// <summary>
    /// Closes the production-item popup when the pointer leaves its panel.
    /// </summary>
    private void ProductionEnumPanel_MouseLeave(object sender, MouseEventArgs e)
        => ProductionEnumPopup.IsOpen = false;

    /// <summary>
    /// Selects the layout item represented by the clicked production popup option,
    /// updates its display text, and closes the popup.
    /// </summary>
    private void ProductionEnumOption_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton { Tag: SceneGeometryViewModel item }) return;
        LayoutItemsComboBox.SelectedItem = item;
        CurrentProductionEnumText.Text = item.ItemName;
        ProductionEnumPopup.IsOpen = false;
    }

    /// <summary>
    /// Toggles visibility of production-part assignment labels in both the controller
    /// layout rendering and this view's assignment indicators.
    /// </summary>
    private void ShowPartLabelsMenuItem_Click(object sender, RoutedEventArgs e)
    {
        _showPartAssignmentLabels = ShowPartLabelsMenuItem.IsChecked;
        _controller.SetLayoutLabelsVisible(_showPartAssignmentLabels);
        RenderPartAssignmentIndicators();
    }

    /// <summary>
    /// Deletes the stored points for the currently selected layout item.
    /// </summary>
    private void DeletePointsForLayoutButton_Click(object sender, RoutedEventArgs e)
    {
        _controller.DeletePointsForSelectedLayout();
    }

    /// <summary>
    /// Clears the point-status label, plays all layout animations, and starts all
    /// configured product lines.
    /// </summary>
    private void PlayCurrentAllButton_Click(object sender, RoutedEventArgs e)
    {
        if (_controller.TryPlayWorldPaths(true))
        {
            RefreshPlaybackDiagnostics();
            return;
        }
        if (IsKeyframePanelOpen)
        {
            return;
        }
        ShowPathLabelsCheckBox.IsChecked = false;
        _controller.RefreshPathLabelVisibility();
        _controller.PolygonPointsLabel = "";

        _controller.PlayAllLayouts();
        player.RunPathAnimations(_controller.sceneGeometrys);
    }

    /// <summary>
    /// Forwards a design-canvas right-click to the controller, typically for contextual
    /// design operations.
    /// </summary>
    private void DesignCanvas_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (IsNativeViewportInput(e.OriginalSource) && !_controller.IsDrawingForNavigation)
        {
            return;
        }
        _controller.HandleMouseRightButtonDown(e);
    }

    /// <summary>
    /// Starts the configured production lines.
    /// </summary>
    private void RunProductionButton_Click(object sender, RoutedEventArgs e)
    {
        player.RunPathAnimations(_controller.sceneGeometrys);
    }

    /// <summary>
    /// Placeholder handler for synchronizing the designer to the game.
    /// NOTE: The method is currently empty; verify whether the button is obsolete or
    /// whether its implementation was never completed.
    /// </summary>
    private void SyncToGameButton_Click(object sender, RoutedEventArgs e)
    {

    }

    /// <summary>
    /// Toggles the production-part selector. If the current layout item can accept a
    /// production part, that item becomes the selector target.
    /// </summary>
    private void ShowPartSelector_Click(object sender, RoutedEventArgs e)
    {
        PartSelectorControl.SetTarget(_controller.IsProductionPartTarget(_controller._selectedGeometry) ? _controller._selectedGeometry : null);
        PartSelectorControl.Visibility = PartSelectorControl.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>
    /// Toggles the general layout-component selector and resets its kind filter when
    /// opening it normally.
    /// </summary>
    private void ShowLayoutComponentSelector_Click(object sender, RoutedEventArgs e)
    {
        if (LayoutComponentSelectorControl.Visibility != Visibility.Visible) LayoutComponentSelectorControl.ShowKind(null);
        LayoutComponentSelectorControl.Visibility = LayoutComponentSelectorControl.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>
    /// Adds a factory control panel through the controller.
    /// </summary>
    private void AddFactoryControlPanel_Click(object sender, RoutedEventArgs e)
        => _controller.AddFactoryControlPanel();

    /// <summary>
    /// Opens the layout-component selector filtered to Avatar components.
    /// </summary>
    private void OpenSceneContainers_Click(object sender, RoutedEventArgs e)
    {
        _controller.OpenSceneContainers();
    }

    private void OpenMasterItemPlacement_Click(object sender, RoutedEventArgs e)
    {
        _controller.OpenItemPlacement();
    }

    private void ConfigureStoreContents_Click(object sender, RoutedEventArgs e)
    {
        _controller.OpenStoreContents();
    }

    private void OpenPersonItemCreator_Click(object sender, RoutedEventArgs e)
    {
        var creator = new Catori.Studio.Dev.UserControls.Views.PersonItemBuilderWindow
        {
            Owner = Window.GetWindow(this),
            SaveItem = item => _controller.AddStorePersonItem(item, new Point(DesignCanvas.Width / 2, DesignCanvas.Height / 2)),
        };
        creator.Show();
    }
    private void OpenClothesSelector_Click(object sender, RoutedEventArgs e)
    {
        var selector = new Catori.Studio.Dev.UserControls.Views.ClothesTreeWindow
        {
            Owner = Window.GetWindow(this),
        };
        selector.Show();
    }
    private void AddPersonControl_Click(object sender, RoutedEventArgs e)
    {
        LayoutComponentSelectorControl.ShowKind("Avatar");
        LayoutComponentSelectorControl.Visibility = Visibility.Visible;
    }

    /// <summary>
    /// Determines the permitted drag/drop operation over the design canvas. Gives
    /// airplane boarding first chance to handle avatars/components, then supports
    /// component placement and production-part assignment to eligible path targets.
    /// NOTE: Generic designer drag/drop and airplane-specific behavior are mixed here.
    /// </summary>
    private async void DesignCanvas_DragOver(object sender, DragEventArgs e)
    {
        if (CatoriUCLibrary.Objects.PersonItems.PersonItemDrag.Read(e.Data) != null)
        {
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
            return;
        }
        if (e.Data.GetDataPresent(AvatarOutfitDragFormats.Outfit) || e.Data.GetDataPresent(AvatarOutfitDragFormats.Garment))
        {
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
            return;
        }
        object? avatar = e.Data.GetData(ViewDesignerViewController.AvatarDragFormat);
        object? component = e.Data.GetData(StudioViewComponentSelector.DragFormat);
        object? boardingItem = avatar ?? component;
        bool? canBoard = boardingItem == null
            ? null
            : await _airplaneHelper.UpdateAirplaneBoardingHoverAsync(
                boardingItem,
                e.GetPosition(DesignCanvas),
                e.OriginalSource as DependencyObject);
        if (canBoard.HasValue)
        {
            e.Effects = canBoard.Value ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
            return;
        }
        SceneGeometryViewModel? target = FindPartTarget(e.OriginalSource as DependencyObject)
            ?? FindPartTargetAt(e.GetPosition(DesignCanvas));
        if (e.Data.GetDataPresent(StudioViewComponentSelector.DragFormat))
            e.Effects = DragDropEffects.Copy;
        else if (e.Data.GetDataPresent(ViewDesignerViewController.AvatarDragFormat))
            e.Effects = DragDropEffects.Copy;
        else if (e.Data.GetDataPresent(PartSelector.DragFormat) && _controller.IsProductionPartTarget(target))
            e.Effects = DragDropEffects.Link;
        else e.Effects = DragDropEffects.None;
        e.Handled = true;
    }

    /// <summary>
    /// Cancels any airplane boarding-hover state when a drag operation leaves the canvas.
    /// </summary>
    private async void DesignCanvas_DragLeave(object sender, DragEventArgs e)
    {
        if (!DesignCanvas.IsMouseOver)
        {
            await _airplaneHelper.CancelAirplaneBoardingHoverAsync();
        }
    }

    /// <summary>
    /// Handles drops onto the design canvas. Avatars may board an airplane or be added
    /// as people; components may board, be assigned to a path, or be placed on the
    /// canvas; production parts are assigned to eligible production targets.
    /// NOTE: This method contains several distinct responsibilities and substantial
    /// airplane-specific behavior; candidate for later separation after behavior is understood.
    /// </summary>
    private async void DesignCanvas_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(ViewDesignerViewController.PlacedGarmentDragFormat) is long sceneId)
        {
            _controller.MoveStoreGarment(sceneId, e.GetPosition(DesignCanvas));
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
            return;
        }
        if (CatoriUCLibrary.Objects.PersonItems.PersonItemDrag.Read(e.Data) is { } personItem)
        {
            _controller.AddStorePersonItem(personItem, e.GetPosition(DesignCanvas));
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
            return;
        }
        AvatarOutfit? storeOutfit = e.Data.GetData(AvatarOutfitDragFormats.Outfit) as AvatarOutfit;
        if (storeOutfit == null && e.Data.GetData(AvatarOutfitDragFormats.Garment) is AvatarGarment storeGarment)
        {
            storeOutfit = new AvatarOutfit
            {
                Name = storeGarment.Name,
                ThumbnailImage = storeGarment.ThumbnailImage,
                Garments = [AvatarWardrobeStore.SnapshotGarment(storeGarment)],
            };
        }
        if (storeOutfit != null)
        {
            try
            {
                _controller.AddStoreGarment(storeOutfit, e.GetPosition(DesignCanvas));
                e.Effects = DragDropEffects.Copy;
            }
            catch (Exception exception)
            {
                StudioMessageBox.Show(exception.Message, "Place store garment", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
            return;
        }
        if (e.Data.GetData(ViewDesignerViewController.AvatarDragFormat) is AvatarModel avatar)
        {
            Point position = e.GetPosition(DesignCanvas);
            if (!await _airplaneHelper.TryBoardAirplaneAsync(avatar, position, e.OriginalSource as DependencyObject))
            {
                _controller.AddPersonControl(avatar, position);
            }
            await _airplaneHelper.CancelAirplaneBoardingHoverAsync();
            e.Handled = true; return;
        }
        if (e.Data.GetData(StudioViewComponentSelector.DragFormat) is StudioViewComponentModel component)
        {
            try
            {
                Point position = e.GetPosition(DesignCanvas);
                if (string.Equals(component.ComponentKind, "Avatar", StringComparison.OrdinalIgnoreCase))
                {
                    if (!await _airplaneHelper.TryBoardAirplaneAsync(component, position, e.OriginalSource as DependencyObject))
                    {
                        _controller.AddPublishedAvatar(component, position);
                    }
                    await _airplaneHelper.CancelAirplaneBoardingHoverAsync();
                    e.Handled = true; return;
                }
                if (await _airplaneHelper.TryBoardAirplaneAsync(component, position, e.OriginalSource as DependencyObject))
                {
                    e.Handled = true; return;
                }
                if (string.Equals(component.ComponentKind, "Robot", StringComparison.OrdinalIgnoreCase))
                {
                    _controller.AddLayoutComponent(component, position);
                    e.Handled = true;
                    return;
                }
                _controller.AddLayoutComponent(component, position);
            }
            catch (Exception ex) { StudioMessageBox.Show(ex.Message, "Add Layout Component", MessageBoxButton.OK, MessageBoxImage.Error); }
            e.Handled = true; return;
        }
        if (e.Data.GetData(PartSelector.DragFormat) is not int partId) 
            return;
        SceneGeometryViewModel? target = FindPartTarget(e.OriginalSource as DependencyObject)
            ?? FindPartTargetAt(e.GetPosition(DesignCanvas));
        if (!_controller.IsProductionPartTarget(target)) 
            return;
        SelectPartTarget(target!);
        try
        {
            PartSelectorControl.AssignPart(partId);
            RenderPartAssignmentIndicators();
        }
        catch (Exception ex) { StudioMessageBox.Show(ex.Message, "Assign Part", MessageBoxButton.OK, MessageBoxImage.Information); }
        e.Handled = true;
    }

    /// <summary>
    /// Walks up the WPF visual/logical tree from the hit element to locate an eligible
    /// production-part target stored in a FrameworkElement.Tag.
    /// </summary>
    private SceneGeometryViewModel? FindPartTarget(DependencyObject? source)
    {
        DependencyObject? current = source;
        while (current != null && current != DesignCanvas)
        {
            if (current is FrameworkElement element && element.Tag is SceneGeometryViewModel item && _controller.IsProductionPartTarget(item)) return item;
            current = current is System.Windows.Media.Visual || current is System.Windows.Media.Media3D.Visual3D
                ? System.Windows.Media.VisualTreeHelper.GetParent(current)
                : LogicalTreeHelper.GetParent(current);
        }
        return null;
    }

    /// <summary>
    /// Finds an eligible production-part target at a canvas coordinate using a generous
    /// transparent hit-test pen. Prefers the deliberately selected item when paths overlap.
    /// </summary>
    private SceneGeometryViewModel? FindPartTargetAt(Point canvasPoint)
    {
        var hitPen = new Pen(Brushes.Transparent, 30);
        var targets = LayoutItemsComboBox.Items.OfType<SceneGeometryViewModel>()
            .Where(_controller.IsProductionPartTarget)
            .ToList();

        // When paths overlap, honor the item the user deliberately selected.
        // DragOver must not silently switch the assignment target as the mouse
        // crosses other conveyor paths on its way to the drop point.
        if (_controller._selectedGeometry is { } selected
            && targets.Contains(selected)
            && IsPartTargetAt(selected, canvasPoint, hitPen))
            return selected;

        foreach (SceneGeometryViewModel item in targets.AsEnumerable().Reverse())
        {
            if (ReferenceEquals(item, _controller._selectedGeometry)) continue;
            if (IsPartTargetAt(item, canvasPoint, hitPen)) return item;
        }
        return null;
    }

    /// <summary>
    /// Raises RunwayViewRequested so the host can switch to the runway view.
    /// </summary>
    internal void RequestRunwayView() => RunwayViewRequested?.Invoke(this, EventArgs.Empty);
    /// <summary>
    /// Updates the status message and asks the host to transition to another location.
    /// </summary>
    internal void RequestViewTransition(string locationName, long targetViewId)
    {
        model.StatusMessage = $"Transition to {locationName}.";
        ViewTransitionRequested?.Invoke(this, new(locationName, targetViewId));
    }

    /// <summary>
    /// Finds the topmost eligible path target at a canvas coordinate for assigning a
    /// dragged layout component.
    /// </summary>
    private SceneGeometryViewModel? FindComponentTargetAt(Point canvasPoint)
    {
        var hitPen = new Pen(Brushes.Transparent, 30);
        return LayoutItemsComboBox.Items.OfType<SceneGeometryViewModel>()
            .Where(_controller.IsProductionPartTarget).Reverse()
            .FirstOrDefault(item => IsPartTargetAt(item, canvasPoint, hitPen));
    }

    /// <summary>
    /// Tests whether a canvas point lies on or near a layout item's serialized geometry
    /// or its current point-defined path. Invalid serialized geometry is ignored.
    /// </summary>
    private static bool IsPartTargetAt(SceneGeometryViewModel item, Point canvasPoint, Pen hitPen)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(item.ItemDataJson))
            {
                Geometry geometry = Geometry.Parse(LayoutItemPathSetSerializer.GetFirstPath(item.ItemDataJson));
                if (geometry.StrokeContains(hitPen, canvasPoint) || geometry.FillContains(canvasPoint)) return true;
            }
            if (item.CurrentPoints.Count > 1)
            {
                var geometry = new StreamGeometry();
                using StreamGeometryContext context = geometry.Open();
                var points = item.CurrentPoints.OrderBy(p => p.PointIndex).Select(p => new Point(p.X, p.Y)).ToList();
                context.BeginFigure(points[0], false, false);
                context.PolyLineTo(points.Skip(1).ToList(), true, true);
                geometry.Freeze();
                if (geometry.StrokeContains(hitPen, canvasPoint)) return true;
            }
        }
        catch (FormatException) { }
        return false;
    }

    /// <summary>
    /// Selects a production-part target and opens the part selector configured for it.
    /// </summary>
    internal void SelectPartTarget(SceneGeometryViewModel target)
    {
        if (!ReferenceEquals(LayoutItemsComboBox.SelectedItem, target)) 
            LayoutItemsComboBox.SelectedItem = target;
        PartSelectorControl.SetTarget(target);
        PartSelectorControl.Visibility = Visibility.Visible;
    }

    /// <summary>
    /// Rebuilds the visual markers showing which production part is assigned to each
    /// eligible layout item. Existing markers are removed before new ones are rendered.
    /// NOTE: This method constructs WPF visual elements in C# and violates the project's
    /// XAML-only visual-tree rule. Candidate for later conversion to XAML/data binding.
    /// </summary>
    private void RenderPartAssignmentIndicators()
    {
        foreach (FrameworkElement marker in _partAssignmentMarkers) DesignCanvas.Children.Remove(marker);
        _partAssignmentMarkers.Clear();
        if (!_showPartAssignmentLabels) return;

        foreach (SceneGeometryViewModel item in LayoutItemsComboBox.Items.OfType<SceneGeometryViewModel>())
        {
            if (!_controller.IsProductionPartTarget(item)) continue;
            var assignment = PartSelectorControl.GetAssignment(item.SceneGeometryId);
            if (assignment == null) continue;

            var image = new Image { Width = 46, Height = 46, Stretch = Stretch.UniformToFill };
            if (!string.IsNullOrWhiteSpace(assignment.ImagePath))
            {
                try { image.Source = new BitmapImage(new Uri(assignment.ImagePath, UriKind.RelativeOrAbsolute)); }
                catch { /* Keep the name visible when an image path is unavailable. */ }
            }

            var content = new StackPanel { Orientation = Orientation.Horizontal };
            content.Children.Add(image);
            content.Children.Add(new TextBlock
            {
                Text = assignment.PartName,
                Margin = new Thickness(7, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.Black
            });
            var marker = new Border
            {
                Child = content,
                Background = Brushes.Transparent,
                BorderBrush = Brushes.DodgerBlue,
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(4),
                IsHitTestVisible = false
            };
            Point start = GetPartMarkerPosition(item);
            Canvas.SetLeft(marker, Math.Max(4, start.X + 10));
            Canvas.SetTop(marker, Math.Max(4, start.Y - 62));
            Panel.SetZIndex(marker, 1300);
            DesignCanvas.Children.Add(marker);
            _partAssignmentMarkers.Add(marker);
        }
    }

    /// <summary>
    /// Public-to-the-assembly refresh entry point for rebuilding part-assignment indicators.
    /// </summary>
    internal void RefreshPartAssignmentIndicators()
        => RenderPartAssignmentIndicators();

    /// <summary>
    /// Determines where a part-assignment marker should be placed. Prefers the first
    /// current point, then the start of serialized path geometry, then the item's X/Y.
    /// </summary>
    private static Point GetPartMarkerPosition(SceneGeometryViewModel item)
    {
        var firstPoint = item.CurrentPoints.OrderBy(p => p.PointIndex).FirstOrDefault();
        if (firstPoint != null) return new Point(firstPoint.X, firstPoint.Y);
        if (!string.IsNullOrWhiteSpace(item.ItemDataJson))
        {
            try
            {
                PathGeometry path = Geometry.Parse(LayoutItemPathSetSerializer.GetFirstPath(item.ItemDataJson)).GetFlattenedPathGeometry();
                if (path.Figures.Count > 0) return path.Figures[0].StartPoint;
            }
            catch (FormatException) { }
        }
        return new Point(item.X, item.Y);
    }


    /// <summary>
    /// Opens layout-item maintenance through the controller.
    /// </summary>
    public void OpenLayoutItemMaintenance() => _controller.ShowLayoutItemListView();

    private static SceneGeometryViewModel? GetComponentMenuTarget(object sender)
    {
        return sender is MenuItem { Parent: ContextMenu menu }
            && menu.PlacementTarget is FrameworkElement { Tag: SceneGeometryViewModel item } ? item : null;
    }
    private void AssignComponentMovementPath_Click(object sender, RoutedEventArgs e)
    {
        if (GetComponentMenuTarget(sender) is { } item) _controller.AssignComponentMovementPath(item);
    }
    private void StartComponentMovement_Click(object sender, RoutedEventArgs e)
    {
        if (GetComponentMenuTarget(sender) is { } item) _controller.StartComponentMovement(item);
    }
    private void DisconnectComponentMovement_Click(object sender, RoutedEventArgs e)
    {
        if (GetComponentMenuTarget(sender) is { } item) _controller.SetComponentMovementPath(item, null);
    }
    private void DeleteMovingComponent_Click(object sender, RoutedEventArgs e)
    {
        if (GetComponentMenuTarget(sender) is { } item) _controller.DeleteComponent(item);
    }

    private void LayoutItemProperties_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: SceneGeometryViewModel item })
        {
            _controller.EditComponentProperties(item);
        }
    }

    private void ComponentImageProperties_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Parent: ContextMenu menu }
            && menu.PlacementTarget is FrameworkElement { Tag: SceneGeometryViewModel item })
        {
            _controller.EditComponentProperties(item);
        }
    }

    private void RemovePartMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (_controller._selectedGeometry == null)
            return;

        _controller.RemovePartAssignment();
    }

    private void DesignCanvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (IsNativeViewportInput(e.OriginalSource))
        {
            return;
        }
        Point point = e.GetPosition(DesignCanvas);

        SceneGeometryViewModel? path = FindPartTargetAt(point);

        if (path == null)
            return;

        _controller.SetSceneGeometry(path);

        // open context menu
    }

    private void GeometryScenesButton_Click(object sender, RoutedEventArgs e)
    {
        _controller.ShowGeometryScenesList();
       
    }
    private void ContainerFrame_DragDelta(object sender, System.Windows.Controls.Primitives.DragDeltaEventArgs e)
    {
        _controller.AdjustContainerFrame((string)((FrameworkElement)sender).Tag, e.HorizontalChange, e.VerticalChange);
        e.Handled = true;
    }

    private void ContainerFrame_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
    {
        _controller.SaveContainerFrame(e.Canceled);
        e.Handled = true;
    }
}

public sealed record ViewTransitionRequestedEventArgs(
    string ViewName, long TargetViewId);
