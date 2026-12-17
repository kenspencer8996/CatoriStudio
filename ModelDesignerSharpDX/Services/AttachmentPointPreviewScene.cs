using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.SharpDX;
using HelixToolkit.SharpDX.Model.Scene;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;
using Vector3 = System.Numerics.Vector3;

namespace ModelDesignerSharpDX.Services;

public sealed class AttachmentPointPreviewScene : IDisposable
{
    private readonly ModelDesignerSharpDXUC viewer;
    private readonly AttachmentPointCollection points;
    private readonly GroupModel3D markers;
    private readonly PointGeometryModel3D dots;
    private readonly PointGeometryModel3D selectedDot;
    private readonly LineGeometryModel3D directions;
    private Guid selectedId;
    public ModelInstanceControl Model { get; }
    public bool IsDisposed { get; private set; }

    public AttachmentPointPreviewScene(ModelDesignerSharpDXUC viewer, WorldModelInstance source, Matrix3D? worldTransform,
        AttachmentPointCollection points, GroupModel3D markers, PointGeometryModel3D dots,
        PointGeometryModel3D selectedDot, LineGeometryModel3D directions)
    {
        this.viewer = viewer;
        this.points = points;
        this.markers = markers;
        this.dots = dots;
        this.selectedDot = selectedDot;
        this.directions = directions;
        var copy = new WorldModelInstance
        {
            Name = source.Name,
            ModelPath = source.ModelPath,
            SourceYUp = source.SourceYUp,
            IsAvatar = source.IsAvatar,
            X = source.X,
            Y = source.Y,
            Z = source.Z,
            RotationX = source.RotationX,
            RotationY = source.RotationY,
            RotationZ = source.RotationZ,
            ScaleX = source.ScaleX,
            ScaleY = source.ScaleY,
            ScaleZ = source.ScaleZ,
            AttachmentTransform = source.AttachmentTransform.ToArray()
        };
        Model = new ModelInstanceControl(copy);
        if (worldTransform is Matrix3D matrix)
        {
            Model.Transform = new MatrixTransform3D(WorldAttachment.Read(WorldAttachment.Write(matrix)));
        }
        viewer.AddObject(Model);
        viewer.AddObject(markers);
        points.Changed += Refresh;
        Refresh();
    }

    public Point3D ToLocal(Point3D hit)
    {
        return AttachmentPointTransforms.ToModelPosition(hit, Model.Transform.Value);
    }

    public bool TryPick(Point pointer, out Point3D local)
    {
        var hit = viewer.Viewport.FindHits(pointer).OrderBy(hit => hit.Distance).FirstOrDefault(hit => Owns(hit.ModelHit));
        if (hit is null)
        {
            local = default;
            return false;
        }
        local = ToLocal(new Point3D(hit.PointHit.X, hit.PointHit.Y, hit.PointHit.Z));
        return true;
    }

    private bool Owns(object? hit)
    {
        var node = hit is Element3D element ? element.SceneNode : hit as SceneNode;
        while (node is not null)
        {
            if (ReferenceEquals(node, Model.SceneNode))
            {
                return true;
            }
            node = node.Parent;
        }
        return false;
    }

    public void Select(AttachmentPointDefinition? point)
    {
        selectedId = point?.Id ?? Guid.Empty;
        Refresh();
    }

    public void ShowMarkers(bool show)
    {
        markers.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
    }

    private static Vector3 Vector(Point3D point)
    {
        return new Vector3((float)point.X, (float)point.Y, (float)point.Z);
    }

    private void Refresh()
    {
        if (IsDisposed)
        {
            return;
        }
        var positions = new List<Vector3>();
        var selected = new List<Vector3>();
        var axes = new List<Vector3>();
        var bounds = Model.LocalBounds;
        double length = Math.Clamp(Math.Max(bounds.SizeX, Math.Max(bounds.SizeY, bounds.SizeZ)) * .06, .1, 10);
        foreach (var point in points)
        {
            var frame = AttachmentPointTransforms.ToWorld(point, Model.Transform.Value);
            var position = frame.Position;
            positions.Add(Vector(position));
            if (point.Id == selectedId)
            {
                selected.Add(Vector(position));
            }
            foreach (var direction in new[] { frame.AxisX, frame.AxisY, frame.AxisZ })
            {
                axes.Add(Vector(position));
                axes.Add(Vector(position + direction * length));
            }
        }
        dots.Geometry = new PointGeometry3D { Positions = new(positions) };
        selectedDot.Geometry = new PointGeometry3D { Positions = new(selected) };
        directions.Geometry = new LineGeometry3D { Positions = new(axes), Indices = new(Enumerable.Range(0, axes.Count)) };
    }

    public void Fit()
    {
        AttachmentPreviewCamera.Fit(viewer, Model.WorldBounds);
    }

    public void Dispose()
    {
        if (IsDisposed)
        {
            return;
        }
        IsDisposed = true;
        points.Changed -= Refresh;
        viewer.RemoveObject(markers);
        viewer.RemoveObject(Model);
        Model.Actions.Dispose();
        Model.Dispose();
        markers.Dispose();
        viewer.Dispose();
    }
}
