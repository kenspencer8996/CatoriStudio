using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class BuildingOpeningEditingController
{
    private readonly BuildingBuilderWindow view;
    private readonly Func<Building3D?> preview;
    private Guid selected;
    private bool window;
    private Point3D? start;
    private double position;
    private double altitude;
    private BuildingWallSide wall;
    public BuildingOpeningEditingController(BuildingBuilderWindow view, Func<Building3D?> preview)
    {
        this.view = view;
        this.preview = preview;
    }
    public bool Begin(Point pointer)
    {
        End();
        var building = preview();
        if (building is null)
        {
            return false;
        }
        var hit = view.BuildingPreview.Viewport.FindHits(pointer).OrderBy(item => item.Distance).FirstOrDefault();
        var node = (hit?.ModelHit as Element3D)?.SceneNode;
        if (node is null)
        {
            return false;
        }
        foreach (var group in building.Children.OfType<GroupModel3D>().Where(group => group.Name.StartsWith("Door_") || group.Name.StartsWith("Window_")))
        {
            for (var parent = node; parent is not null; parent = parent.Parent)
            {
                if (!ReferenceEquals(group.SceneNode, parent))
                {
                    continue;
                }
                window = group.Name.StartsWith("Window_");
                selected = Guid.Parse(group.Name[(window ? 7 : 5)..]);
                var definition = view.Controller.Definition;
                position = window ? definition.Windows.Single(item => item.Id == selected).Position : definition.Doors.Single(item => item.Id == selected).Position;
                wall = window ? BuildingWallSide.Front : definition.Doors.Single(item=>item.Id==selected).Wall;
                altitude = window ? definition.Windows.Single(item => item.Id == selected).HeightAboveGround : definition.FoundationHeight;
                if (window)
                {
                    view.BuildingDoorsGrid.SelectedItem = null;
                    view.BuildingWindowsGrid.SelectedItem = definition.Windows.Single(item => item.Id == selected);
                    view.BuildingWindowsGrid.ScrollIntoView(view.BuildingWindowsGrid.SelectedItem);
                }
                else
                {
                    view.BuildingWindowsGrid.SelectedItem = null;
                    view.BuildingDoorsGrid.SelectedItem = definition.Doors.Single(item => item.Id == selected);
                    view.BuildingDoorsGrid.ScrollIntoView(view.BuildingDoorsGrid.SelectedItem);
                }
                var anchor = Project(pointer);
                if (anchor is null)
                {
                    return false;
                }
                view.BuildingPreview.Viewport.Focus();
                view.BuildingPreview.CaptureMouse();
                start = anchor;
                view.BuildingStatus.Text = window ? "Drag window left/right and up/down on the front wall." : "Drag the door along its selected wall.";
                return true;
            }
        }
        return false;
    }
    private Point3D? Project(Point pointer)
    {
        return WorldPathDrawing.ProjectToPlane(view.BuildingPreview.Viewport, pointer, BuildingWallCoordinates.Center(view.Controller.Definition,wall), BuildingWallCoordinates.Outward(wall));
    }
    public bool Move(Point pointer)
    {
        if (start is not Point3D anchor)
        {
            return false;
        }
        if (Project(pointer) is not Point3D point)
        {
            return true;
        }
        var definition = view.Controller.Definition;
        try
        {
            var candidate = BuildingDocument.Clone(definition);
            double width = window ? candidate.Windows.Single(item => item.Id == selected).Width : candidate.Doors.Single(item => item.Id == selected).Width;
            double span=BuildingWallCoordinates.Span(candidate,wall);
            double along=Vector3D.DotProduct(point-anchor,BuildingWallCoordinates.Tangent(wall));
            double x = Math.Clamp(position + along, -span / 2 + candidate.WallThickness + width / 2, span / 2 - candidate.WallThickness - width / 2);
            double z = altitude;
            if (window)
            {
                var opening = candidate.Windows.Single(item => item.Id == selected);
                opening.Position = x;
                z = Math.Clamp(altitude + point.Z - anchor.Z, candidate.FoundationHeight, candidate.FoundationHeight + candidate.Height - opening.Height);
                opening.HeightAboveGround = z;
            }
            else
            {
                candidate.Doors.Single(item => item.Id == selected).Position = x;
            }
            BuildingValidation.Validate(candidate);
            if (window)
            {
                var opening = definition.Windows.Single(item => item.Id == selected);
                opening.Position = x;
                opening.HeightAboveGround = z;
            }
            else
            {
                definition.Doors.Single(item => item.Id == selected).Position = x;
            }
        }
        catch (ArgumentException exception)
        {
            view.BuildingStatus.Text = exception.Message;
        }
        return true;
    }
    public void End()
    {
        start = null;
    }
}
