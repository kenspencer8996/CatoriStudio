using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
namespace Catori.Studio.Dev.Views.VisualDesigners;
public sealed class OutfitBuilderPart : INotifyPropertyChanged
{
    private bool _included = true;
    private Geometry _boundary = Geometry.Empty;
    public required AvatarPartDefinition Definition { get; init; }
    public required AvatarPartDefinition OriginalDefinition { get; init; }
    public required Geometry Boundary
    {
        get => _boundary;
        init => _boundary = value;
    }
    public ObservableCollection<OutfitRegionVertex> Vertices { get; } = [];
    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? RegionChanged;
    public bool Included
    {
        get => _included;
        set
        {
            _included = value && IsClothingPart;
            Notify(nameof(Included));
            RegionChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    public bool IsClothingPart => OutfitBuilderExportService.RuntimePartName(Name) != null;
    public string Name => Definition.Name;
    public string Details => $"Rig {OriginalDefinition.Width} × {OriginalDefinition.Height}; angle {Definition.InitialAngle:g4}°; layer {Definition.ZOrder}";
    public double RegionWidth
    {
        get => Definition.Polygon.Max(p => p.X) - Definition.Polygon.Min(p => p.X);
        set => Resize(value, RegionHeight);
    }
    public double RegionHeight
    {
        get => Definition.Polygon.Max(p => p.Y) - Definition.Polygon.Min(p => p.Y);
        set => Resize(RegionWidth, value);
    }
    public void Resize(double width, double height)
    {
        if (!double.IsFinite(width) || !double.IsFinite(height) || width < 1 || height < 1 || width > 8192 || height > 8192)
        {
            throw new ArgumentException("Region dimensions must be between 1 and 8192 pixels.");
        }
        double oldWidth = RegionWidth;
        double oldHeight = RegionHeight;
        if (oldWidth <= 0 || oldHeight <= 0)
        {
            throw new ArgumentException("The region has no area. Reset the region before resizing.");
        }
        double centerX = Definition.Polygon.Min(p => p.X) + oldWidth / 2;
        double centerY = Definition.Polygon.Min(p => p.Y) + oldHeight / 2;
        foreach (AvatarPoint point in Definition.Polygon)
        {
            point.X = centerX + (point.X - centerX) * width / oldWidth;
            point.Y = centerY + (point.Y - centerY) * height / oldHeight;
        }
        RefreshRegion();
    }
    public void MoveVertex(int index, Point displayPosition)
    {
        if (index < 0 || index >= Definition.Polygon.Count)
        {
            return;
        }
        Point position = Boundary.Transform?.Inverse?.Transform(displayPosition) ?? displayPosition;
        AvatarPoint vertex = Definition.Polygon[index];
        double oldX = vertex.X;
        double oldY = vertex.Y;
        vertex.X = position.X;
        vertex.Y = position.Y;
        if (RegionWidth < 1 || RegionHeight < 1)
        {
            vertex.X = oldX;
            vertex.Y = oldY;
            return;
        }
        RefreshRegion();
    }
    public void ResetRegion()
    {
        Definition.Polygon = OriginalDefinition.Polygon.Select(p => new AvatarPoint(p.X, p.Y)).ToList();
        Definition.SelectionShape = OriginalDefinition.SelectionShape;
        Definition.SelectionRotationDegrees = OriginalDefinition.SelectionRotationDegrees;
        RefreshRegion();
    }
    public void RefreshRegion(bool changed = true)
    {
        _boundary = OutfitBuilderTemplateLoader.CreateBoundary(Definition);
        while (Vertices.Count < Definition.Polygon.Count)
        {
            Vertices.Add(new OutfitRegionVertex { Index = Vertices.Count });
        }
        while (Vertices.Count > Definition.Polygon.Count)
        {
            Vertices.RemoveAt(Vertices.Count - 1);
        }
        for (int index = 0; index < Definition.Polygon.Count; index++)
        {
            AvatarPoint point = Definition.Polygon[index];
            Point position = _boundary.Transform?.Transform(new Point(point.X, point.Y)) ?? new Point(point.X, point.Y);
            Vertices[index].Move(position.X, position.Y);
        }
        Notify(nameof(Boundary));
        Notify(nameof(RegionWidth));
        Notify(nameof(RegionHeight));
        if (changed)
        {
            RegionChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    public static AvatarPartDefinition CopyDefinition(AvatarPartDefinition definition)
    {
        return JsonSerializer.Deserialize<AvatarPartDefinition>(JsonSerializer.Serialize(definition, AvatarProject.JsonOptions), AvatarProject.JsonOptions)!;
    }
    private void Notify(string property)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
    }
}
