using CatoriUCLibrary.Views;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.UserControls.Objects;
using Catori.Studio.Dev.UserControls.Objects.Args;
using CatoriUCLibrary;
using CatoriUCLibrary.Views.RobotArm;
using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.Controllers;
using ViewDesignerUserControls.Views;
using System.Collections.ObjectModel;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;

namespace Catori.Studio.Dev.UserControls.Controllers.Helpers
{
    public class RobotHelper
    {
        ViewDesignerView _view;
        ViewDesignerViewController _controller ;
        Window? _hostWindow;
        public ObservableCollection<SceneGeometryViewModel> sceneGeometrys = new();

        public RobotHelper(ViewDesignerView view, ViewDesignerViewController controller)
        {
            this._view = view;
            this._controller = controller;  
            this._hostWindow = Window.GetWindow(view);
        }
        /// <summary>
        /// Loads robot connections.
        /// </summary>
        public void LoadRobotConnections(SceneGeometryViewModel robotItem)
        {
            if (robotItem.SceneGeometryId <= 0)
            {
                robotItem.RobotConnections = [];
                return;
            }

            var service = new ViewRelationshipService();
            var assignment = service.GetRobotPathAssignment(robotItem.ViewId, robotItem.SceneGeometryId);
            var paths = service.GetPathTargets(robotItem.ViewId, robotItem.SceneGeometryId);
            robotItem.RobotConnections = [];
            AddAssignment(assignment.PickupPathItemId, "Pickup", 0);
            AddAssignment(assignment.DropPathItemId, "Drop", 1);

            void AddAssignment(long? pathId, string relationshipType, int sequence)
            {
                if (!pathId.HasValue) return;
                var path = paths.FirstOrDefault(candidate => candidate.TargetLayoutItemId == pathId.Value);
                if (path == null) return;
                path.IsConnected = true; path.RelationshipType = relationshipType; path.Role = relationshipType;
                path.Sequence = sequence; robotItem.RobotConnections.Add(path);
            }
        }

        /// <summary>
        /// Displays the robot rename dialog and returns the entered name when confirmed. NOTE: The entire dialog visual tree is constructed in C#.
        /// </summary>
        private string? ShowRobotNameDialog(string currentName)
        {
            var nameBox = new TextBox { Text = currentName, MinWidth = 280, Margin = new Thickness(0, 8, 0, 14) };
            var okButton = new Button { Content = "Rename", Width = 86, IsDefault = true, Margin = new Thickness(6, 0, 0, 0) };
            var cancelButton = new Button { Content = "Cancel", Width = 86, IsCancel = true, Margin = new Thickness(6, 0, 0, 0) };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            buttons.Children.Add(cancelButton); buttons.Children.Add(okButton);
            var content = new StackPanel { Margin = new Thickness(18) };
            content.Children.Add(new TextBlock { Text = "Robot name:", FontWeight = FontWeights.SemiBold });
            content.Children.Add(nameBox); content.Children.Add(buttons);
            var dialog = new Window
            {
                Title = "Rename Robot",
                Content = content,
                SizeToContent = SizeToContent.WidthAndHeight,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = _hostWindow ?? Window.GetWindow(_view),
                ShowInTaskbar = false
            };
            okButton.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(nameBox.Text))
                {
                    StudioMessageBox.Show(dialog, "Robot name cannot be blank.", "Rename Robot",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    nameBox.Focus(); return;
                }
                dialog.DialogResult = true;
            };
            dialog.Loaded += (_, _) => { nameBox.SelectAll(); nameBox.Focus(); };
            return dialog.ShowDialog() == true ? nameBox.Text : null;
        }

        /// <summary>
        /// Updates robot position.
        /// </summary>
        private void UpdateRobotPosition(RoboticArmUC robot)
        {
            var layoutItem = FindRobotLayoutItem(robot);
            if (layoutItem == null)
                return;

            layoutItem.X = VisualHelper.NormalizeCanvasCoordinate(Canvas.GetLeft(robot));
            layoutItem.Y = VisualHelper.NormalizeCanvasCoordinate(Canvas.GetTop(robot));
            _controller.MarkDirty();
        }

        /// <summary>
        /// Saves current robot pose.
        /// </summary>
        private void SaveCurrentRobotPose(RoboticArmUC robot)
        {
            var layoutItem = FindRobotLayoutItem(robot);
            if (layoutItem == null)
            {
                StudioMessageBox.Show("No matching layout item was found for this robot.", "Save Robot Pose");
                return;
            }

            var currentPose = CaptureDisplayedRobotPose(robot);
            var confirmation = StudioMessageBox.Show(
                $"Save the robot's displayed position as Pose {layoutItem.RobotPoses.Count + 1}?\n\n{RobotPoseHelper.Describe(currentPose)}\n\nYou can preview and rename it in Show Poses.",
                "Confirm Robot Pose", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirmation != MessageBoxResult.Yes) return;
            layoutItem.RobotPoses.Add(new RobotPoseEntity
            {
                SceneGeometryId = layoutItem.SceneGeometryId,
                PoseName = $"Pose {layoutItem.RobotPoses.Count + 1}",
                Pose = JsonSerializer.Serialize(RobotPoseHelper.Normalize(currentPose))
            });
            UpdateRobotPoseJson(layoutItem);
            _controller.MarkDirty();
        }

        /// <summary>
        /// Updates robot bounds.
        /// </summary>
        private void UpdateRobotBounds(RoboticArmUC robot)
        {
            var layoutItem = FindRobotLayoutItem(robot);
            if (layoutItem == null)
                return;

            layoutItem.X = VisualHelper.NormalizeCanvasCoordinate(Canvas.GetLeft(robot));
            layoutItem.Y = VisualHelper.NormalizeCanvasCoordinate(Canvas.GetTop(robot));
            layoutItem.Width = robot.ActualWidth > 0 ? robot.ActualWidth : robot.Width;
            layoutItem.Height = robot.ActualHeight > 0 ? robot.ActualHeight : robot.Height;
            _controller.MarkDirty();
        }
        /// <summary>
        /// Finds robot layout item.
        /// </summary>
        public SceneGeometryViewModel? FindRobotLayoutItem(RoboticArmUC robot)
        {
            if (robot.Tag is SceneGeometryViewModel taggedItem) return taggedItem;
            const string suffix = "RobotArmUC";
            string itemName = robot.Name.EndsWith(suffix, StringComparison.Ordinal)
                ? robot.Name[..^suffix.Length]
                : robot.Name;

            return sceneGeometrys?.FirstOrDefault(item =>
                string.Equals(item.ItemName, itemName, StringComparison.OrdinalIgnoreCase));
        }
        /// <summary>
        /// Selects robot for resize.
        /// </summary>
        public void SelectRobotForResize(SceneGeometryViewModel? selectedItem)
        {
            if (_controller._robotResizeAdorner != null && _controller._selectedRobot != null)
                AdornerLayer.GetAdornerLayer(_controller._selectedRobot)?.Remove(_controller._robotResizeAdorner);
            _controller._robotResizeAdorner = null;
            _controller._selectedRobot = null;

            if (selectedItem == null
                || (!string.Equals(selectedItem.MajorItemType, "Robot", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(selectedItem.ItemType, "Robot", StringComparison.OrdinalIgnoreCase)))
                return;

            var robot = _view.DesignCanvas.Children.OfType<RoboticArmUC>()
                .FirstOrDefault(candidate => ReferenceEquals(candidate.Tag, selectedItem)
                    || FindRobotLayoutItem(candidate)?.SceneGeometryId == selectedItem.SceneGeometryId);
            if (robot == null)
                return;

            void Attach()
            {
                var layer = AdornerLayer.GetAdornerLayer(robot);
                if (layer == null || !ReferenceEquals(_controller._selectedGeometry, selectedItem))
                    return;
                _controller._selectedRobot = robot;
                _controller._robotResizeAdorner = new RobotResizeAdorner(robot, () => UpdateRobotBounds(robot));
                layer.Add(_controller._robotResizeAdorner);
            }

            if (robot.IsLoaded)
                Attach();
            else
                robot.Loaded += RobotLoaded;

            void RobotLoaded(object sender, RoutedEventArgs args)
            {
                robot.Loaded -= RobotLoaded;
                Attach();
            }
        }
        /// <summary>
        /// Adds robot.
        /// </summary>
        internal void AddRobot(RobotAddedMessage receiverobotmessage)
        {
            if (!string.Equals(receiverobotmessage.ViewModel.MajorItemType, "Robot", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(receiverobotmessage.ViewModel.ItemType, "Robot", StringComparison.OrdinalIgnoreCase))
                return;

            string robotName = receiverobotmessage.ViewModel.ItemName + "RobotArmUC";
            SetupConfigurerobot(robotName, receiverobotmessage.ViewModel);
        }

        /// <summary>
        /// Performs the controller operation 'Capture Displayed Robot Pose'.
        /// </summary>
        private static RobotPose CaptureDisplayedRobotPose(RoboticArmUC robot)
        {
            var segments = VisualHelper.FindVisualChildren<RobotArmSegmentontrol>(robot).ToList();
            if (segments.Count < 4) return robot.GetCurrentPose();

            var relativeAngles = new double[4];
            double parentWorldAngle = 0;
            for (int index = 0; index < relativeAngles.Length; index++)
            {
                double worldAngle = segments[index].SegmentAngle;
                relativeAngles[index] = RobotPoseHelper.NormalizeAngle(worldAngle - parentWorldAngle);
                parentWorldAngle = worldAngle;
            }
            return new RobotPose(relativeAngles[0], relativeAngles[1], relativeAngles[2], relativeAngles[3]);
        }



        /// <summary>
        /// Plays robot poses async.
        /// </summary>
        private async Task PlayRobotPosesAsync(RoboticArmUC robot)
        {
            var layoutItem = FindRobotLayoutItem(robot);
            if (layoutItem == null)
                return;

            if (layoutItem.RobotPoses.Count == 0)
            {
                StudioMessageBox.Show("This robot has no saved poses.", "Play Robot Poses",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (layoutItem.RobotPoses.Count == 1)
                StudioMessageBox.Show("This robot has only one saved pose. Playback will move to that pose and stop.",
                    "Play Robot Poses", MessageBoxButton.OK, MessageBoxImage.Information);

            for (int index = 0; index < layoutItem.RobotPoses.Count; index++)
            {
                await robot.MoveToPoseAsync(RobotPoseHelper.Deserialize(layoutItem.RobotPoses[index].Pose),
                    RobotPoseHelper.MoveDurationMilliseconds);
                if (index < layoutItem.RobotPoses.Count - 1)
                    await Task.Delay(RobotPoseHelper.PauseDurationMilliseconds);
            }
        }

        /// <summary>
        /// Shows robot poses.
        /// </summary>
        private void ShowRobotPoses(RoboticArmUC robot)
        {
            var layoutItem = FindRobotLayoutItem(robot); if (layoutItem == null) return;
            var view = new RobotPosesView(robot, layoutItem) 
            { 
                Owner = _hostWindow ?? Window.GetWindow(_view)
            };
            if (view.ShowDialog() != true) return;
            layoutItem.RobotPoses = view.Poses.ToList();
            UpdateRobotPoseJson(layoutItem); 
            _controller.MarkDirty();
        }

        /// <summary>
        /// Updates robot pose json.
        /// </summary>
        private static void UpdateRobotPoseJson(SceneGeometryViewModel layoutItem)
        {
            layoutItem.ItemDataJson = JsonSerializer.Serialize(layoutItem.RobotPoses.Select(p => new
            {
                p.PoseName,
                Angles = JsonSerializer.Deserialize<JsonElement>(string.IsNullOrWhiteSpace(p.Pose) ? "[]" : p.Pose)
            }));
        }
        /// <summary>
        /// Creates and configures a RoboticArmUC for a layout item, restores its saved sizing/path-assignment state, places it on the canvas, and wires designer interaction.
        /// </summary>
        public void SetupConfigurerobot(string robotName, SceneGeometryViewModel? layoutItem = null)
        {
            RoboticArmUC robot = new RoboticArmUC
            {
                IsDragEnabled = true
            };
            robot.Name = layoutItem == null ? "StudioRobot_" + Guid.NewGuid().ToString("N") : "StudioRobot_" + layoutItem.SceneGeometryId;
            if (layoutItem != null)
            {
                robot.Tag = layoutItem;
                robot.ToolTip = layoutItem.ItemName;
                robot.AnimationTargetName = layoutItem.ItemName;
                if (layoutItem.Width > 0)
                    robot.Width = layoutItem.Width;
                if (layoutItem.Height > 0)
                    robot.Height = layoutItem.Height;
                if (layoutItem.SceneGeometryId > 0)
                {
                    var pathAssignment = new ViewRelationshipService()
                        .GetRobotPathAssignment(layoutItem.ViewId, layoutItem.SceneGeometryId);
                    robot.ReleasePartAtDrop = pathAssignment.ReleasePartAtDrop;
                    robot.OutputPartImagePath = pathAssignment.OutputPartId is int outputPartId
                        ? new ProductBomDesignerService().GetParts()
                            .FirstOrDefault(part => part.PartId == outputPartId)?.ImagePath
                        : null;
                }
                robot.SetBinding(RoboticArmUC.ItemDataJsonProperty, new Binding(nameof(SceneGeometryViewModel.ItemDataJson))
                {
                    Source = layoutItem,
                    Mode = BindingMode.TwoWay,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
            }
            robot.SetupRobot(RobotColorEnum.Blue);
            Canvas.SetLeft(robot, layoutItem?.X ?? 100);
            Canvas.SetTop(robot, layoutItem?.Y ?? 100);
            Canvas.SetZIndex(robot, CanvasHelper.ToCanvasZ(layoutItem?.ZIndex ?? 0));
            _view.DesignCanvas.Children.Add(robot);
            robot.DragCompleted += (_, _) => UpdateRobotPosition(robot);
            robot.PreviewMouseLeftButtonDown += (_, _) =>
            {
                var item = FindRobotLayoutItem(robot);
                if (item != null)
                    _view.LayoutItemsComboBox.SelectedItem = item;
            };
            ConfigureRobotDesignerMenu(robot);
        }

        /// <summary>
        /// Builds the robot designer context menu and wires move/design, rename, connection, pose, Z-order, and maintenance commands. NOTE: This constructs WPF UI in C# and is a candidate for later XAML-based cleanup.
        /// </summary>
        private void ConfigureRobotDesignerMenu(RoboticArmUC robot)
        {
            var moveRobotItem = new MenuItem { Header = "Move Robot", IsCheckable = true };
            var designArmItem = new MenuItem { Header = "Design Arm", IsCheckable = true };
            var renameRobotItem = new MenuItem { Header = "Rename Robot..." };
            var manageConnectionsItem = new MenuItem { Header = "Manage Connections..." };
            var savePoseItem = new MenuItem { Header = "Save Current Pose" };
            var showPosesItem = new MenuItem { Header = "Show Poses..." };
            var playPosesItem = new MenuItem { Header = "Play Poses" };
            var menu = new ContextMenu();
            menu.Items.Add(moveRobotItem);
            menu.Items.Add(designArmItem);
            menu.Items.Add(renameRobotItem);
            menu.Items.Add(manageConnectionsItem);
            menu.Items.Add(new Separator());
            menu.Items.Add(savePoseItem);
            menu.Items.Add(showPosesItem);
            menu.Items.Add(playPosesItem);
            if (FindRobotLayoutItem(robot) is SceneGeometryViewModel robotItem)
            {
                menu.Items.Add(new Separator());
                _controller.AddZOrderMenuItems(menu, robotItem);
                menu.Items.Add(new Separator());
               _controller.AddLayoutItemMaintenanceMenuItems(menu, robotItem, allowReplace: false);
            }

            void SelectMode(bool moveMode)
            {
                robot.IsDragEnabled = moveMode;
                moveRobotItem.IsChecked = moveMode;
                designArmItem.IsChecked = !moveMode;
            }

            moveRobotItem.Click += (_, _) => SelectMode(true);
            designArmItem.Click += (_, _) => SelectMode(false);
            renameRobotItem.Click += (_, _) => RenameRobot(robot);
            manageConnectionsItem.Click += (_, _) => ManageRobotConnections(robot);
            savePoseItem.Click += (_, _) => SaveCurrentRobotPose(robot);
            showPosesItem.Click += (_, _) => ShowRobotPoses(robot);
            playPosesItem.Click += async (_, _) => await PlayRobotPosesAsync(robot);
            menu.Opened += (_, _) =>
            {
                moveRobotItem.IsChecked = robot.IsDragEnabled;
                designArmItem.IsChecked = !robot.IsDragEnabled;
            };

            robot.ContextMenu = menu;
            robot.PreviewMouseRightButtonDown += (_, e) =>
            {
                e.Handled = true;
                menu.PlacementTarget = robot;
                menu.IsOpen = true;
            };
        }



        /// <summary>
        /// Performs the controller operation 'Rename Robot'.
        /// </summary>
        private void RenameRobot(RoboticArmUC robot)
        {
            var layoutItem = FindRobotLayoutItem(robot);
            if (layoutItem == null)
            {
                StudioMessageBox.Show("No matching layout item was found for this robot.", "Rename Robot",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string? newName = ShowRobotNameDialog(layoutItem.ItemName);
            if (newName == null) return;
            if (string.IsNullOrWhiteSpace(newName))
            {
                StudioMessageBox.Show("Robot name cannot be blank.", "Rename Robot",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (sceneGeometrys.Any(item => !ReferenceEquals(item, layoutItem)
                && string.Equals(item.ItemName, newName, StringComparison.OrdinalIgnoreCase)))
            {
                StudioMessageBox.Show($"A layout item named '{newName}' already exists.", "Rename Robot",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            layoutItem.ItemName = newName;
            layoutItem.GenericLabel.LabelName = newName;
            robot.ToolTip = newName;
            _view.LayoutItemsComboBox.Items.Refresh();
            _controller.MarkDirty();
        }

        /// <summary>
        /// Performs the controller operation 'Manage Robot Connections'.
        /// </summary>
        private void ManageRobotConnections(RoboticArmUC robot)
        {
            var layoutItem = FindRobotLayoutItem(robot);
            if (layoutItem == null) return;
            if (layoutItem.SceneGeometryId <= 0)
            {
                StudioMessageBox.Show("Save the new robot before defining its connections.", "Robot Connections",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var view = new RobotConnectionsView(
                layoutItem.ViewId, layoutItem.SceneGeometryId, layoutItem.ItemName)
            {
                Owner = _hostWindow ?? Window.GetWindow(_view)
            };
            if (view.ShowDialog() == true)
            {
                LoadRobotConnections(layoutItem);
                var assignment = new ViewRelationshipService()
                    .GetRobotPathAssignment(layoutItem.ViewId, layoutItem.SceneGeometryId);
                robot.ReleasePartAtDrop = assignment.ReleasePartAtDrop;
                robot.OutputPartImagePath = assignment.OutputPartId is int outputPartId
                    ? new ProductBomDesignerService().GetParts()
                        .FirstOrDefault(part => part.PartId == outputPartId)?.ImagePath
                    : null;
            }
        }

    }
}
