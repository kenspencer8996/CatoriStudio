using Catori.Studio.Dev.UserControls.ViewModels;
using Catori.Studio.Dev.Data.Entities;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Catori.Studio.Dev.UserControls.Views.RouteScene;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class RouteSceneViewDesignerView : Window, INotifyPropertyChanged
{
    private readonly List<ViewSceneViewModel> _scenes;
    private readonly List<long> _originalOrder;
    private readonly List<long> _order;
    private readonly Dictionary<long, Point> _positions = new();
    private readonly Dictionary<long, Point> _originalPositions;
    private Point _dragStart;
    private RouteSceneThumbnail? _draggedNode;

    public RouteSceneViewDesignerView(List<ViewSceneViewModel> scenes,
        IEnumerable<RouteSceneViewModel>? routeScenes = null,
        IEnumerable<RouteScenePositionEntity>? positions = null)
    {
        ArgumentNullException.ThrowIfNull(scenes);
        var rawscenes = from s in scenes where s.AutoTransition == true
                  orderby s.SceneName, s.LayoutSceneId
                  select s;
        if (rawscenes.Any())
        {
            _scenes = rawscenes.DistinctBy(scene => scene.LayoutSceneId).ToList();
        }
        _scenes = scenes.DistinctBy(scene => scene.LayoutSceneId ).ToList();
        _order = (routeScenes ?? Enumerable.Empty<RouteSceneViewModel>())
            .OrderBy(link => link.Sequence)
            .ThenBy(link => link.RouteSceneId)
            .Select(link => link.LayoutSceneId)
            .Where(id => _scenes.Any(scene => scene.LayoutSceneId == id))
            .Distinct().ToList();
        _originalOrder = _order.ToList();
        foreach (var position in positions ?? Enumerable.Empty<RouteScenePositionEntity>())
        {
            if (_scenes.Any(scene => scene.LayoutSceneId == position.LayoutSceneId))
            {
                _positions[position.LayoutSceneId] = new Point(position.X, position.Y);
            }
        }
        _originalPositions = new Dictionary<long, Point>(_positions);
        InitializeComponent();
        DataContext = this;
        RefreshLayout();
    }

    public ObservableCollection<RouteSceneThumbnail> Nodes { get; } = new();
    public ObservableCollection<RouteSceneConnection> Connections { get; } = new();
    public bool IsDirty => !_order.SequenceEqual(_originalOrder)
        || _positions.Count != _originalPositions.Count
        || _positions.Any(pair => !_originalPositions.TryGetValue(pair.Key, out var original)
            || original != pair.Value);
    public IReadOnlyList<RouteScenePositionEntity> ScenePositions => _positions.Select(pair =>
        new RouteScenePositionEntity
        {
            LayoutSceneId = pair.Key,
            X = pair.Value.X,
            Y = pair.Value.Y
        }).ToList();
    public bool SaveRequested { get; private set; }
    public double CanvasWidth { get; private set; } = 800;
    public double CanvasHeight { get; private set; }
    public double UnconnectedColumnX => Math.Max(280, SceneScrollViewer.ViewportWidth - 230);
    public string StatusText => IsDirty ? "Unsaved route changes" : "No route changes";
    public IReadOnlyList<long> OrderedSceneIds => _order.AsReadOnly();
    public event PropertyChangedEventHandler? PropertyChanged;

    private void RefreshLayout(long? selectedId = null)
    {
        Nodes.Clear();
        Connections.Clear();
        var connected = _order.Select(id => _scenes.Single(scene => scene.LayoutSceneId == id)).ToList();
        var unconnected = _scenes.Where(scene => !_order.Contains(scene.LayoutSceneId)).ToList();
        foreach (var scene in connected)
        {
            int index = connected.IndexOf(scene);
            AddNode(scene, 30, 50 + index * 250, $"Route position {index + 1}");
        }
        foreach (var scene in unconnected)
        {
            AddNode(scene, UnconnectedColumnX, 50 + unconnected.IndexOf(scene) * 250, "Unconnected");
        }
        UpdateCanvasSize();
        RefreshConnections();
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanvasHeight)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDirty)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusText)));
        SceneThumbnailsListBox.SelectedItem = Nodes.FirstOrDefault(node => node.Scene.LayoutSceneId == selectedId);
        UpdateButtons();
    }

    private void AddNode(ViewSceneViewModel scene, double x, double y, string caption)
    {
        if (_positions.TryGetValue(scene.LayoutSceneId, out var position))
        {
            x = position.X;
            y = position.Y;
        }
        Nodes.Add(new RouteSceneThumbnail(scene, x, y, caption));
    }

    private void RefreshConnections()
    {
        Connections.Clear();
        var connected = _order.Select(id => Nodes.Single(node => node.Scene.LayoutSceneId == id)).ToList();
        foreach (var pair in connected.Zip(connected.Skip(1)))
        {
            double dx = pair.Second.X - pair.First.X;
            double dy = pair.Second.Y - pair.First.Y;
            double distance = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (distance < 1)
            {
                continue;
            }
            double edge = Math.Min(0.5, 100 / distance);
            Connections.Add(new RouteSceneConnection(
                pair.First.X + 100 + dx * edge, pair.First.Y + 100 + dy * edge,
                pair.Second.X + 100 - dx * edge, pair.Second.Y + 100 - dy * edge));
        }
    }

    private void SceneScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.ViewportWidthChange == 0 && e.ViewportHeightChange == 0)
        {
            return;
        }
        foreach (var node in Nodes.Where(node => !_order.Contains(node.Scene.LayoutSceneId)
            && !_positions.ContainsKey(node.Scene.LayoutSceneId) && node != _draggedNode))
        {
            node.MoveTo(UnconnectedColumnX, node.Y);
        }
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UnconnectedColumnX)));
        UpdateCanvasSize();
    }

    private void UpdateCanvasSize()
    {
        CanvasWidth = Math.Max(Math.Max(510, SceneScrollViewer.ViewportWidth),
            Nodes.Count == 0 ? 0 : Nodes.Max(node => node.X + 230));
        CanvasHeight = Math.Max(Math.Max(300, SceneScrollViewer.ViewportHeight),
            Nodes.Count == 0 ? 0 : Nodes.Max(node => node.Y + 230));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanvasWidth)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanvasHeight)));
    }

    private void SceneScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
        {
            SceneScrollViewer.ScrollToHorizontalOffset(SceneScrollViewer.HorizontalOffset - e.Delta);
        }
        else
        {
            SceneScrollViewer.ScrollToVerticalOffset(SceneScrollViewer.VerticalOffset - e.Delta);
        }
        e.Handled = true;
    }
    private void ThumbnailDragThumb_DragStarted(object sender, DragStartedEventArgs e)
    {
        if (sender is Thumb { DataContext: RouteSceneThumbnail node })
        {
            SceneThumbnailsListBox.SelectedItem = node;
            _dragStart = new Point(node.X, node.Y);
            _draggedNode = node;
        }
    }

    private void ThumbnailDragThumb_DragDelta(object sender, DragDeltaEventArgs e)
    {
        if (sender is Thumb { DataContext: RouteSceneThumbnail node })
        {
            node.MoveTo(Math.Max(0, node.X + e.HorizontalChange),
                Math.Max(40, node.Y + e.VerticalChange));
            UpdateCanvasSize();
            RefreshConnections();
        }
    }

    private void ThumbnailDragThumb_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        if (sender is not Thumb { DataContext: RouteSceneThumbnail node })
        {
            return;
        }
        _draggedNode = null;
        if (e.Canceled)
        {
            node.MoveTo(_dragStart.X, _dragStart.Y);
            UpdateCanvasSize();
            RefreshConnections();
            return;
        }
        if (new Point(node.X, node.Y) != _dragStart)
        {
            _positions[node.Scene.LayoutSceneId] = new Point(node.X, node.Y);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDirty)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusText)));
        }
    }
    private void SceneThumbnailsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var selected = SceneThumbnailsListBox.SelectedItem as RouteSceneThumbnail;
        int index = selected == null ? -1 : _order.IndexOf(selected.Scene.LayoutSceneId);
        ConnectSceneButton.IsEnabled = selected != null && selected.Scene.LayoutSceneId > 0 && index < 0;
        DisconnectSceneButton.IsEnabled = index >= 0;
        MoveSceneEarlierButton.IsEnabled = index > 0;
        MoveSceneLaterButton.IsEnabled = index >= 0 && index < _order.Count - 1;
    }

    private void ConnectSceneButton_Click(object sender, RoutedEventArgs e)
    {
        if (SceneThumbnailsListBox.SelectedItem is RouteSceneThumbnail selected && !_order.Contains(selected.Scene.LayoutSceneId))
        {
            _order.Add(selected.Scene.LayoutSceneId);
            RefreshLayout(selected.Scene.LayoutSceneId);
        }
    }

    private void DisconnectSceneButton_Click(object sender, RoutedEventArgs e)
    {
        if (SceneThumbnailsListBox.SelectedItem is RouteSceneThumbnail selected)
        {
            _order.Remove(selected.Scene.LayoutSceneId);
            RefreshLayout(selected.Scene.LayoutSceneId);
        }
    }

    private void MoveSceneEarlierButton_Click(object sender, RoutedEventArgs e)
    {
        MoveSelectedScene(-1);
    }

    private void MoveSceneLaterButton_Click(object sender, RoutedEventArgs e)
    {
        MoveSelectedScene(1);
    }

    private void MoveSelectedScene(int offset)
    {
        if (SceneThumbnailsListBox.SelectedItem is not RouteSceneThumbnail selected)
        {
            return;
        }
        int index = _order.IndexOf(selected.Scene.LayoutSceneId);
        int destination = index + offset;
        if (index < 0 || destination < 0 || destination >= _order.Count)
        {
            return;
        }
        _order.RemoveAt(index);
        _order.Insert(destination, selected.Scene.LayoutSceneId);
        RefreshLayout(selected.Scene.LayoutSceneId);
    }

    private void DesignerOkButton_Click(object sender, RoutedEventArgs e)
    {
        SaveRequested = IsDirty;
        Hide();
    }

    private void DesignerCancelButton_Click(object sender, RoutedEventArgs e)
    {
        SaveRequested = false;
        Hide();
    }
}


