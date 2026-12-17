using Room3DSceneUC = RoomDesignerSharpDX.Views.StudioRoomSharpDXUC;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using CatoriUCLibrary.Views;
using CatoriUCLibrary.Views.Room3D;
using Catori.Studio.Dev.Data.Entities;
using System.Windows.Input;

namespace ViewDesignerUserControls.Views;

public partial class Scene3DToolbarUC : UserControl
{
    private Room3DSceneUC? scene;
    private readonly Scene3DChildDragInteraction childDrag;
    public Scene3DToolbarUC()
    {
        InitializeComponent();
        childDrag = new Scene3DChildDragInteraction(Child3DModelComboBox);
        ComponentKindComboBox.ItemsSource = Enum.GetValues<ModelDesignerSharpDX.Models.SceneComponentKind>();
        ComponentKindComboBox.SelectedIndex = 0;
        Library3DObjectsList.ItemsSource = RoomVisualCatalog.Types;
    }

    public void SetScene(Room3DSceneUC? value, IEnumerable<ViewSceneEntity> targets)
    {
        if (ReferenceEquals(scene, value))
        {
            Hotspot3DTargetSceneComboBox.ItemsSource = targets.ToList();
            Visibility = value is null ? Visibility.Collapsed : Visibility.Visible;
            return;
        }
        if (scene is not null)
        {
            scene.Editor.SelectionChanged -= SelectionChanged;
            scene.Models.SelectionChanged -= RefreshModelSelection;
            scene.Models.StatusChanged -= ModelStatusChanged;
            scene.Components.SelectionChanged -= RefreshComponentSelection;
            scene.ComponentInteraction.Cancel();
            scene.Models.PauseAll();
            scene.ExitRoom();
            scene.Editor.Stop();
            scene.Interaction.Cancel();
        }
        scene = value;
        childDrag.Scene = value;
        Visibility = value is null ? Visibility.Collapsed : Visibility.Visible;
        SceneComponentsGrid.ItemsSource = value?.Components.Items;
        AnimatedModelsGrid.ItemsSource = value?.Models.Items;
        Child3DModelComboBox.ItemsSource = value?.Editor.Models;
        Named3DLineComboBox.ItemsSource = value?.Editor.Lines;
        Hotspot3DTargetSceneComboBox.ItemsSource = targets.ToList();
        if (scene is not null)
        {
            scene.Editor.SelectionChanged += SelectionChanged;
            scene.Models.SelectionChanged += RefreshModelSelection;
            scene.Models.StatusChanged += ModelStatusChanged;
            scene.Components.SelectionChanged += RefreshComponentSelection;
        }
        RefreshModelSelection();
        RefreshComponentSelection();
    }

    private Point libraryDragStart;

    private void LibraryObject_MouseDown(object sender, MouseButtonEventArgs e)
    {
        libraryDragStart = e.GetPosition(Library3DObjectsList);
    }

    private void LibraryObject_MouseMove(object sender, MouseEventArgs e)
    {
        if (scene is null || scene.Navigation.IsInside || e.LeftButton != MouseButtonState.Pressed || Library3DObjectsList.SelectedItem is not RoomVisualDescriptor type)
        {
            return;
        }
        var point = e.GetPosition(Library3DObjectsList);
        if (Math.Abs(point.X - libraryDragStart.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(point.Y - libraryDragStart.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }
        var data = new DataObject("Catori.RoomVisualType", type.FullName);
        DragDrop.DoDragDrop(Library3DObjectsList, data, DragDropEffects.Copy);
        e.Handled = true;
    }

    private void SelectionChanged()
    {
        Child3DModelComboBox.SelectedItem = scene?.Editor.SelectedModel;
        var child = scene?.Editor.SelectedModel;
        if (child?.VisualType == RoomVisualCatalog.RoomType)
        {
            var room = child.Room ?? new RoomConstructionSettings();
            Room3DWidthTextBox.Text = room.Width.ToString(CultureInfo.CurrentCulture);
            Room3DLengthTextBox.Text = room.Length.ToString(CultureInfo.CurrentCulture);
            Room3DHeightTextBox.Text = room.Height.ToString(CultureInfo.CurrentCulture);
            Room3DNorthWallCheckBox.IsChecked = room.ShowNorthWall;
            Room3DSouthWallCheckBox.IsChecked = room.ShowSouthWall;
            Room3DEastWallCheckBox.IsChecked = room.ShowEastWall;
            Room3DWestWallCheckBox.IsChecked = room.ShowWestWall;
            Room3DDoorEnabledCheckBox.IsChecked = room.Door is not null;
            Room3DDoorWallComboBox.SelectedValue = room.Door?.Wall ?? "North";
            Room3DDoorWidthTextBox.Text = (room.Door?.Width ?? 1).ToString(CultureInfo.CurrentCulture);
            Room3DDoorHeightTextBox.Text = (room.Door?.Height ?? 2.2).ToString(CultureInfo.CurrentCulture);
            Room3DDoorOpenCheckBox.IsChecked = room.Door?.IsOpen == true;
        }
        if (child?.LineId is Guid lineId)
        {
            Named3DLineComboBox.SelectedItem = scene!.Editor.Lines.FirstOrDefault(line => line.Id == lineId);
        }
    }

    private void Child_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var selected = Child3DModelComboBox.SelectedItem as RoomChildModel;
        if (scene is not null && !ReferenceEquals(selected, scene.Editor.SelectedModel))
        {
            scene.Editor.Select(selected);
        }
    }

    private void ChildSelector_MouseDown(object sender, MouseButtonEventArgs e)
    {
        childDrag.SelectorDown(e);
    }

    private void ChildSelector_MouseMove(object sender, MouseEventArgs e)
    {
        childDrag.Move(e);
    }

    private void ChildItem_MouseDown(object sender, MouseButtonEventArgs e)
    {
        childDrag.ItemDown(sender, e);
    }

    private void ChildItem_MouseUp(object sender, MouseButtonEventArgs e)
    {
        childDrag.ItemUp(e);
    }

    private void Line_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Named3DLineComboBox.SelectedItem is RoomNamedLine line)
        {
            Line3DDurationTextBox.Text = line.Duration.ToString(CultureInfo.CurrentCulture);
        }
    }

    private RoomConstructionSettings ReadRoomSettings()
    {
        if (!double.TryParse(Room3DWidthTextBox.Text, out double width) || !double.TryParse(Room3DLengthTextBox.Text, out double length) || !double.TryParse(Room3DHeightTextBox.Text, out double height)
            || !double.IsFinite(width) || !double.IsFinite(length) || !double.IsFinite(height) || width < 0.5 || length < 0.5 || height < 0.5 || width > 1000 || length > 1000 || height > 1000)
        {
            throw new ArgumentException("Room dimensions must be between 0.5 and 1000.");
        }
        RoomDoorSettings? door = null;
        if (Room3DDoorEnabledCheckBox.IsChecked == true)
        {
            if (!double.TryParse(Room3DDoorWidthTextBox.Text, out double doorWidth) || !double.TryParse(Room3DDoorHeightTextBox.Text, out double doorHeight))
            {
                throw new ArgumentException("Enter a valid door width and height.");
            }
            door = new RoomDoorSettings { Wall = Room3DDoorWallComboBox.SelectedValue as string ?? "North", Width = doorWidth, Height = doorHeight, IsOpen = Room3DDoorOpenCheckBox.IsChecked == true };
            door.Validate(width, length, height);
        }
        return new RoomConstructionSettings
        {
            Width = width,
            Length = length,
            Height = height,
            ShowNorthWall = Room3DNorthWallCheckBox.IsChecked == true,
            ShowSouthWall = Room3DSouthWallCheckBox.IsChecked == true,
            ShowEastWall = Room3DEastWallCheckBox.IsChecked == true,
            ShowWestWall = Room3DWestWallCheckBox.IsChecked == true,
            Door = door
        };
    }

    private double DurationSeconds()
    {
        if (!double.TryParse(Line3DDurationTextBox.Text, out double seconds) || !double.IsFinite(seconds) || seconds < 0.05 || seconds > 3600)
        {
            throw new ArgumentException("Enter a duration of 0.05â€“3600 seconds.");
        }
        return seconds;
    }

    private void Command_Click(object sender, RoutedEventArgs e)
    {
        if (scene is null)
        {
            return;
        }
        try
        {
            string? command = ((Button)sender).Tag as string;
            if (scene.Navigation.IsInside && command != "ExitRoom")
            {
                throw new InvalidOperationException("Exit Room before editing the scene.");
            }
            //switch (command)
            //{
                //case "AddRoom":
                //    var roomSettings = ReadRoomSettings();
                //    scene.Editor.AddVisual(RoomVisualCatalog.RoomType);
                //    scene.Editor.ConfigureSelectedRoom(roomSettings);
                //    break;
                //case "ApplyRoom":
                //    scene.Editor.ConfigureSelectedRoom(ReadRoomSettings());
                //    break;
                //case "EnterRoom":
                //    scene.EnterRoom();
                //    Tools3DStatusText.Text = "Inside room: WASD to move, right-drag to look. Exit Room or Escape restores the Design Mode camera.";
                //    return;
                //case "ExitRoom":
                //    scene.ExitRoom();
                //    Tools3DStatusText.Text = "Design Mode camera restored.";
                //    return;
                //case "LoadShelf":
                //    var shelfPicker = new OpenFileDialog { Title = "Load merchandise onto selected shelf", Filter = "Wavefront OBJ (*.obj)|*.obj", CheckFileExists = true };
                //    if (shelfPicker.ShowDialog(Window.GetWindow(this)) == true)
                //    {
                //        scene.Editor.LoadShelfItem(shelfPicker.FileName, Child3DYUpCheckBox.IsChecked == true, Shelf3DLevelComboBox.SelectedIndex);
                //    }
                //    break;
                //case "Add":
                    //var picker = new OpenFileDialog { Title = "Add a child OBJ model", Filter = "Wavefront OBJ (*.obj)|*.obj", CheckFileExists = true };
                    //if (picker.ShowDialog(Window.GetWindow(this)) == true)
                    //{
                    //    scene.Editor.AddModel(picker.FileName, Child3DYUpCheckBox.IsChecked == true);
                    //}
                   // break;
                //case "Line":
                //    scene.Interaction.Begin(Drawing3DNameTextBox.Text, false, DurationSeconds(), 0);
                //    break;
                //case "Hotspot":
                //    long target = (Hotspot3DTargetSceneComboBox.SelectedItem as ViewSceneEntity)?.LayoutSceneId ?? throw new InvalidOperationException("Choose the scene the hotspot should open.");
                //    scene.Interaction.Begin(Drawing3DNameTextBox.Text, true, 5, target);
                //    break;
                //case "Assign":
                //    scene.Editor.Assign(scene.Editor.SelectedModel ?? throw new InvalidOperationException("Select a child model."), Named3DLineComboBox.SelectedItem as RoomNamedLine ?? throw new InvalidOperationException("Choose a line."));
                //    break;
                //case "Run":
                //    var child = scene.Editor.SelectedModel ?? throw new InvalidOperationException("Select an assigned child model.");
                //    var assigned = scene.Editor.Lines.SingleOrDefault(line => line.Id == child.LineId) ?? throw new InvalidOperationException("Assign the child to a line first.");
                //    scene.Editor.SetDuration(assigned, DurationSeconds());
                //    scene.Editor.Run(child);
                //    break;
                //case "Stop":
                //    scene.Editor.Stop();
                //    break;
                //case "Remove":
                //    scene.Editor.RemoveSelected();
                //    break;
            }
        //    Tools3DStatusText.Text = "3D scene updated. Save stores child models, lines, assignments and hotspots.";
        //}
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or System.IO.IOException)
        {
            Tools3DStatusText.Text = exception.Message;
        }
    }

    private void Apply3DRoomDoorButton_Click(object sender, RoutedEventArgs e)
    {
        //scene.Editor.ConfigureSelectedRoom(ReadRoomSettings());
        //scene.Editor.ConfigureSelectedRoom(ReadRoomSettings());
        var settings = ReadRoomSettings();
        scene.Editor.ConfigureSelectedRoom(settings);

    }

    private void Add3DRoomButton_Click(object sender, RoutedEventArgs e)
    {
        var roomSettings = ReadRoomSettings();
        scene.Editor.AddVisual(RoomVisualCatalog.RoomType);
        scene.Editor.ConfigureSelectedRoom(roomSettings);

    }

    private void Load3DShelfItemButton_Click(object sender, RoutedEventArgs e)
    {
        var shelfPicker = new OpenFileDialog { Title = "Load merchandise onto selected shelf", Filter = "Wavefront OBJ (*.obj)|*.obj", CheckFileExists = true };
        if (shelfPicker.ShowDialog(Window.GetWindow(this)) == true)
        {
            scene.Editor.LoadShelfItem(shelfPicker.FileName, Child3DYUpCheckBox.IsChecked == true, Shelf3DLevelComboBox.SelectedIndex);
        }
    }

    private void Add3DChildButton_Click(object sender, RoutedEventArgs e)
    {
        var picker = new OpenFileDialog { Title = "Add a child OBJ model", Filter = "Wavefront OBJ (*.obj)|*.obj", CheckFileExists = true };
        if (picker.ShowDialog(Window.GetWindow(this)) == true)
        {
            scene.Editor.AddModel(picker.FileName, Child3DYUpCheckBox.IsChecked == true);
        }

    }

    private void Draw3DLineButton_Click(object sender, RoutedEventArgs e)
    {
        scene.Interaction.Begin(Drawing3DNameTextBox.Text, false, DurationSeconds(), 0);

    }

    private void Draw3DHotspotButton_Click(object sender, RoutedEventArgs e)
    {
        long target = (Hotspot3DTargetSceneComboBox.SelectedItem as ViewSceneEntity)?.LayoutSceneId ?? throw new InvalidOperationException("Choose the scene the hotspot should open.");
        scene.Interaction.Begin(Drawing3DNameTextBox.Text, true, 5, target);

    }

    private void Assign3DLineButton_Click(object sender, RoutedEventArgs e)
    {
        scene.Editor.Assign(scene.Editor.SelectedModel ?? throw new InvalidOperationException("Select a child model."), Named3DLineComboBox.SelectedItem as RoomNamedLine ?? throw new InvalidOperationException("Choose a line."));
    }

    private void Run3DAnimationButton_Click(object sender, RoutedEventArgs e)
    {
        var child = scene.Editor.SelectedModel ?? throw new InvalidOperationException("Select an assigned child model.");
        var assigned = scene.Editor.Lines.SingleOrDefault(line => line.Id == child.LineId) ?? throw new InvalidOperationException("Assign the child to a line first.");
        scene.Editor.SetDuration(assigned, DurationSeconds());
        scene.Editor.Run(child);

    }

    private void Stop3DAnimationButton_Click(object sender, RoutedEventArgs e)
    {
        scene.Editor.Stop();

    }

    private void Remove3DChildButton_Click(object sender, RoutedEventArgs e)
    {
        scene.Editor.RemoveSelected();
    }

    private void Enter3DRoomButton_Click(object sender, RoutedEventArgs e)
    {
        scene.EnterRoom();
        Tools3DStatusText.Text = "Inside room: WASD to move, right-drag to look. Exit Room or Escape restores the Design Mode camera.";

    }

    private void Apply3DRoomButton_Click(object sender, RoutedEventArgs e)
    {
        scene.Editor.ConfigureSelectedRoom(ReadRoomSettings());

    }

    private void Exit3DRoomButton_Click(object sender, RoutedEventArgs e)
    {
        scene.ExitRoom();
        Tools3DStatusText.Text = "Design Mode camera restored.";

    }
}


