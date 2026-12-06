using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using Microsoft.Win32;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class StreetDesignerController : IDisposable
{
    private readonly StreetDesignerWindow view;
    private readonly List<StreetSettings> watched = new();
    private bool queued;
    private bool changing;
    private bool disposed;
    private Guid previewId;
    public StreetBlockDefinition Definition
    {
        get;
        private set;
    } = null!;
    public StreetBlockDefinition? Result
    {
        get;
        private set;
    }
    public string FilePath
    {
        get;
        private set;
    } = "";
    public StreetDefinition? Selected => view.StreetList.SelectedItem as StreetDefinition;
    public StreetDesignerController(StreetDesignerWindow view)
    {
        this.view = view;
        view.StreetTypeSelector.ItemsSource = StreetPresets.Types;
        view.StreetPreview.Paths.Changed += QueueRebuild;
        view.Loaded += (_, _) => view.StreetPreview.FitWorld();
        Load(StreetPresets.Create("Straight street"));
    }
    public void Load(StreetBlockDefinition definition, string path = "")
    {
        Unwatch();
        Definition = StreetDocument.Clone(definition);
        FilePath = path;
        view.StreetBlockName.DataContext = Definition;
        view.StreetList.ItemsSource = Definition.Streets;
        view.StreetConnectionsGrid.ItemsSource = Definition.Connections;
        view.ConnectionFromSelector.ItemsSource = Definition.Streets;
        view.ConnectionToSelector.ItemsSource = Definition.Streets;
        Definition.Streets.CollectionChanged += CollectionChanged;
        Definition.Connections.CollectionChanged += CollectionChanged;
        Rewire();
        view.StreetList.SelectedItem = Definition.Streets.FirstOrDefault();
        Select();
        Rebuild();
    }
    private void Rewire()
    {
        foreach (var item in watched)
        {
            item.PropertyChanged -= PropertyChanged;
        }
        watched.Clear();
        foreach (var item in new StreetSettings[] { Definition }.Concat(Definition.Streets).Concat(Definition.Connections))
        {
            watched.Add(item);
            item.PropertyChanged += PropertyChanged;
        }
        changing = true;
        foreach (var street in Definition.Streets)
        {
            street.Centerline.Name = street.Name + " centerline";
        }
        view.StreetPreview.Paths.Load(Definition.Streets.Select(s => s.Centerline).Concat(Definition.Connections.Where(c => c.Kind is not "Intersection" and not "T-intersection").Select(c => c.Link)));
        changing = false;
    }
    public void Select()
    {
        if (Definition is null)
        {
            return;
        }
        view.StreetProperties.DataContext = Selected;
        view.StreetPointsGrid.ItemsSource = Selected?.Centerline.Points;
        if (Selected is { } s)
        {
            view.StreetPreview.WorldPathSelector.SelectedItem = s.Centerline;
            view.StreetLength.Text = WorldPathMetrics.Length(StreetLayout.Sample(s)).ToString("0.##");
        }
    }
    private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Rewire();
        QueueRebuild();
    }
    private void PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is StreetDefinition street && e.PropertyName == nameof(StreetDefinition.Name))
        {
            street.Centerline.Name = street.Name + " centerline";
        }
        QueueRebuild();
    }
    private void QueueRebuild()
    {
        if (changing || queued || disposed)
        {
            return;
        }
        queued = true;
        view.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            queued = false;
            if (!disposed)
            {
                Rebuild();
            }
        }));
    }
    public bool Rebuild()
    {
        try
        {
            string encoded = StreetDocument.Encode(Definition);
            if (previewId == Guid.Empty)
            {
                previewId = Guid.NewGuid();
            }
            ApplyPreview(new[] { new WorldModelInstance { InstanceId = previewId, Name = Definition.Name, ModelPath = encoded, SourceYUp = false } });
            var info = StreetLayout.Information(Definition);
            view.StreetFrontageGrid.ItemsSource = info.Frontage;
            view.StreetAccessoryGrid.ItemsSource = info.Accessories;
            view.StreetStatus.Text = "Valid — " + Definition.Streets.Count + " streets. Dimensions in feet. Select a centerline point in the grid or use the existing Paths panel to drag points (Auto / XY / Z). Preview updates immediately.";
            if (Selected is { } s && !view.StreetLength.IsKeyboardFocused)
            {
                view.StreetLength.Text = WorldPathMetrics.Length(StreetLayout.Sample(s)).ToString("0.##");
            }
            return true;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or FormatException or System.Text.Json.JsonException)
        {
            PreviewDisconnectedStreets();
            view.StreetStatus.Text = e.Message + " Current valid streets are shown at their actual points; invalid junctions are omitted. Reconnect the ends before saving.";
            return false;
        }
    }
    private void ApplyPreview(IEnumerable<WorldModelInstance> entries)
    {
        var models = entries.ToArray();
        foreach (var model in models)
        {
            var existing = view.StreetPreview.Models.Items.FirstOrDefault(m => m.InstanceId == model.InstanceId);
            if (existing is null)
            {
                view.StreetPreview.Models.Add(model);
            }
            else
            {
                view.StreetPreview.Models.ReplaceAsset(existing.InstanceId, model.ModelPath);
            }
        }
        foreach (var old in view.StreetPreview.Models.Items.Where(m => models.All(n => n.InstanceId != m.InstanceId)).ToArray())
        {
            view.StreetPreview.Models.Remove(old.InstanceId);
        }
    }
    private void PreviewDisconnectedStreets()
    {
        var entries = new List<WorldModelInstance>();
        foreach (var street in Definition.Streets)
        {
            try
            {
                var single = new StreetBlockDefinition { Name = street.Name };
                single.Streets.Add(street);
                entries.Add(new WorldModelInstance { InstanceId = street.Id, Name = street.Name, ModelPath = StreetDocument.Encode(single), SourceYUp = false });
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or FormatException or System.Text.Json.JsonException)
            {
                // An invalid individual street cannot render; other current streets remain editable and visible.
            }
        }
        ApplyPreview(entries);
    }
    public void New()
    {
        Load(StreetPresets.Create(view.StreetShapeSelector.Text));
        view.StreetPreview.FitWorld();
    }
    public void AddStreet()
    {
        var previous = Selected;
        var street = new StreetDefinition { Name = "Street " + (Definition.Streets.Count + 1), Elevation = previous?.Elevation ?? 0 };
        if (previous is not null)
        {
            street.StreetType = previous.StreetType;
            street.Width = previous.Width;
            street.Lanes = previous.Lanes;
            street.LaneWidth = previous.LaneWidth;
            street.TrafficDirection = previous.TrafficDirection;
            street.SidewalkSides = previous.SidewalkSides;
            street.SidewalkWidth = previous.SidewalkWidth;
            street.Curved = previous.Curved;
            var points = previous.Centerline.Points;
            var last = points.Last().Position;
            var tangent = points.Count > 1 ? last - points[^2].Position : new Vector3D(1, 0, 0);
            double horizontal = Math.Sqrt(tangent.X * tangent.X + tangent.Y * tangent.Y);
            if (horizontal < .001)
            {
                tangent = new Vector3D(1, 0, 0);
                horizontal = 1;
            }
            var end = last + tangent * (300 / horizontal);
            street.Centerline.Points.Clear();
            street.Centerline.Points.Add(StreetLayout.Point(last));
            street.Centerline.Points.Add(StreetLayout.Point(end));
        }
        Definition.Streets.Add(street);
        if (previous is not null)
        {
            Definition.Connections.Add(new() { FromStreetId = previous.Id, ToStreetId = street.Id });
        }
        view.StreetList.SelectedItem = street;
    }
    public void CopyStreet()
    {
        if (Selected is not { } s)
        {
            return;
        }
        var block = new StreetBlockDefinition();
        block.Streets.Add(s);
        var copy = StreetDocument.Clone(block, true).Streets.Single();
        copy.Name = s.Name + " copy";
        foreach (var point in copy.Centerline.Points)
        {
            point.Y += s.Width + s.ShoulderWidth * 2 + s.SidewalkWidth * 2 + s.GreenSpaceWidth * 2 + 20;
        }
        Definition.Streets.Add(copy);
        view.StreetList.SelectedItem = copy;
    }
    public void DeleteStreet()
    {
        if (Selected is not { } s || Definition.Streets.Count == 1)
        {
            view.StreetStatus.Text = "Keep at least one street in a block.";
            return;
        }
        foreach (var c in Definition.Connections.Where(c => c.FromStreetId == s.Id || c.ToStreetId == s.Id).ToArray())
        {
            Definition.Connections.Remove(c);
        }
        Definition.Streets.Remove(s);
        view.StreetList.SelectedItem = Definition.Streets.First();
    }
    public void ApplyDefaults()
    {
        if (Selected is { } s)
        {
            StreetPresets.Apply(s, view.StreetTypeSelector.Text);
        }
    }
    public void SetLength()
    {
        if (Selected is not { } s || !double.TryParse(view.StreetLength.Text, out double length) || length <= 0)
        {
            view.StreetStatus.Text = "Enter a positive length in feet.";
            return;
        }
        double original = WorldPathMetrics.Length(StreetLayout.Sample(s));
        var start = s.Centerline.Points[0].Position;
        foreach (var point in s.Centerline.Points.Skip(1))
        {
            var p = start + (point.Position - start) * (length / original);
            point.X = p.X;
            point.Y = p.Y;
            point.Z = p.Z;
        }
    }
    public void RotateStreet()
    {
        if (Selected is not { } s || !double.TryParse(view.StreetRotation.Text, out double angle) || !double.IsFinite(angle))
        {
            view.StreetStatus.Text = "Enter a finite rotation angle.";
            return;
        }
        var rotation = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), angle), s.Centerline.Points[0].Position);
        foreach (var point in s.Centerline.Points)
        {
            var p = rotation.Transform(point.Position);
            point.X = p.X;
            point.Y = p.Y;
        }
    }
    public void SelectPoint()
    {
        if (Selected is { } street && view.StreetPointsGrid.SelectedItem is WorldPathPoint point)
        {
            view.StreetPreview.WorldPathSelector.SelectedItem = street.Centerline;
            view.StreetPreview.WorldPathPointsGrid.SelectedItem = point;
        }
    }
    public void AddPoint()
    {
        if (Selected is { } s)
        {
            var p = s.Centerline.Points.Last().Position + new Vector3D(50, 0, 0);
            s.Centerline.Points.Add(StreetLayout.Point(p));
        }
    }
    public void RemovePoint()
    {
        if (Selected is { } s && view.StreetPointsGrid.SelectedItem is WorldPathPoint point && s.Centerline.Points.Count > 2)
        {
            s.Centerline.Points.Remove(point);
        }
    }
    public void Connect()
    {
        var a = view.ConnectionFromSelector.SelectedItem as StreetDefinition;
        var b = view.ConnectionToSelector.SelectedItem as StreetDefinition;
        string kind = view.StreetConnectionKind.Text;
        bool intersection = kind is "Intersection" or "T-intersection";
        if (a is null || a == b || intersection && b is null)
        {
            view.StreetStatus.Text = "Choose a source street, and a different target street for intersections. Other links may use an external entrance / parking coordinate.";
            return;
        }
        var connection = new StreetConnection { FromStreetId = a.Id, ToStreetId = b?.Id ?? Guid.Empty, FromEnd = view.ConnectionFromEnd.IsChecked == true, ToEnd = view.ConnectionToEnd.IsChecked == true, Kind = kind };
        if (!intersection)
        {
            var ap = StreetLayout.Sample(a);
            Point3D target;
            if (b is not null)
            {
                var bp = StreetLayout.Sample(b);
                target = bp.Points[connection.ToEnd ? bp.Points.Count - 1 : 0].Position;
            }
            else if (double.TryParse(view.StreetConnectionTargetX.Text, out double x) && double.TryParse(view.StreetConnectionTargetY.Text, out double y) && double.TryParse(view.StreetConnectionTargetZ.Text, out double z) && double.IsFinite(x + y + z))
            {
                target = new Point3D(x, y, z);
            }
            else
            {
                view.StreetStatus.Text = "Enter finite external connection X, Y and Z coordinates in feet.";
                return;
            }
            connection.Link.Points.Add(StreetLayout.Point(ap.Points[connection.FromEnd ? ap.Points.Count - 1 : 0].Position));
            connection.Link.Points.Add(StreetLayout.Point(target));
            connection.Link.Name = kind + " " + a.Name + " / " + (b?.Name ?? "external entrance");
        }
        Definition.Connections.Add(connection);
    }
    public void DeleteConnection()
    {
        if (view.StreetConnectionsGrid.SelectedItem is StreetConnection c)
        {
            Definition.Connections.Remove(c);
        }
    }
    public void Open()
    {
        var picker = new OpenFileDialog { Filter = "Street / block definitions|*.street.json;*.streetblock.json" };
        if (picker.ShowDialog(view) == true)
        {
            Try(() => Load(StreetDocument.Read(picker.FileName), picker.FileName));
        }
    }
    public void Duplicate()
    {
        Load(StreetDocument.Clone(Definition, true));
    }
    public void Save(bool saveAs, bool accept)
    {
        Try(() =>
        {
            if (!Rebuild())
            {
                return;
            }
            var block = saveAs ? StreetDocument.Clone(Definition, true) : Definition;
            string path = saveAs ? "" : FilePath;
            if (string.IsNullOrEmpty(path))
            {
                var picker = new SaveFileDialog { InitialDirectory = CatoriInterfaces.CatoriDataPaths.StudioRoot, Filter = "Street block|*.streetblock.json|Single street|*.street.json", DefaultExt = ".streetblock.json", FileName = block.Name };
                if (picker.ShowDialog(view) != true)
                {
                    return;
                }
                path = picker.FileName;
                if (saveAs && string.Equals(Path.GetFullPath(path), Path.GetFullPath(FilePath.Length == 0 ? path + ".original" : FilePath), StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Save As must use a different file to keep the original independent.");
                }
                if (picker.FilterIndex == 2 && block.Streets.Count != 1)
                {
                    throw new InvalidOperationException("Use Street block format when saving multiple streets.");
                }
            }
            StreetDocument.Save(path, block);
            FilePath = path;
            if (saveAs)
            {
                Load(block, path);
            }
            Result = StreetDocument.Clone(block);
            view.StreetStatus.Text = "Saved " + path;
            if (accept)
            {
                view.DialogResult = true;
            }
        });
    }
    public void DeleteFile()
    {
        if (FilePath.Length > 0 && MessageBox.Show(view, "Delete the saved definition file? Existing scene instances keep their embedded definition.", "Delete street definition", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
        {
            Try(() =>
            {
                File.Delete(FilePath);
                FilePath = "";
                Definition.SourcePath = "";
                view.StreetStatus.Text = "Definition file deleted. The open design remains available to save.";
            });
        }
    }
    private void Try(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e) when (e is ArgumentException or IOException or InvalidOperationException or System.Text.Json.JsonException or FormatException)
        {
            view.StreetStatus.Text = e.Message;
        }
    }
    private void Unwatch()
    {
        if (Definition is not null)
        {
            Definition.Streets.CollectionChanged -= CollectionChanged;
            Definition.Connections.CollectionChanged -= CollectionChanged;
        }
        foreach (var item in watched)
        {
            item.PropertyChanged -= PropertyChanged;
        }
        watched.Clear();
    }
    public void Dispose()
    {
        disposed = true;
        Unwatch();
        view.StreetPreview.Paths.Changed -= QueueRebuild;
        view.StreetPreview.Dispose();
    }
}
