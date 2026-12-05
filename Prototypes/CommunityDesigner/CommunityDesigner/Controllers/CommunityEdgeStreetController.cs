using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using CommunityDesigner.Services;
using CommunityDesigner.Views;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Controllers;
public sealed class CommunityEdgeStreetController : IDisposable
{
    private readonly CommunityDesignerWindow view;
    private bool refreshing;
    public bool IsPlacing { get; private set; }
    public CommunityEdgeStreetController(CommunityDesignerWindow view)
    {
        this.view = view;
        view.CommunitySurface.Models.Changed += Refresh;
        view.CommunitySurface.Models.SelectionChanged += Refresh;
        Refresh();
    }
    private void Refresh()
    {
        refreshing = true;
        try
        {
            var selected = view.CommunitySurface.Models.Selected;
            view.EdgeStreetSelector.ItemsSource = view.CommunitySurface.Models.Items.Where(CommunityStreetRoles.IsEdge).ToArray();
            view.EdgeStreetSelector.SelectedItem = selected is not null && CommunityStreetRoles.IsEdge(selected) ? selected : null;
        }
        finally
        {
            refreshing = false;
        }
    }
    public void Select()
    {
        if (!refreshing && view.EdgeStreetSelector.SelectedItem is WorldModelInstance model)
        {
            Cancel();
            view.CommunitySurface.Models.Select(model);
            view.CommunityStatus.Text = "Selected edge street: " + model.Name;
        }
    }
    public void Begin()
    {
        view.Controller.Buildings.Cancel();
        view.Controller.Input.Cancel();
        view.CommunitySurface.CloseToolPanels();
        IsPlacing = true;
        view.CommunitySurface.Cursor = Cursors.Cross;
        view.CommunityStatus.Text = "Click the design surface to add an edge street. Escape cancels. Use its normal properties or Widgets to move and rotate it.";
    }
    public bool PlaceFromClick(MouseButtonEventArgs e)
    {
        if (!IsPlacing || e.ChangedButton != MouseButton.Left || !view.CommunitySurface.Designer.Viewport.IsMouseOver)
        {
            return false;
        }
        var point = WorldPathDrawing.ProjectToHeight(view.CommunitySurface.Designer.Viewport, e.GetPosition(view.CommunitySurface.Designer.Viewport), 0);
        if (point is Point3D position)
        {
            Place(position);
            Cancel();
        }
        e.Handled = true;
        return true;
    }
    public WorldModelInstance Place(Point3D position)
    {
        var block = StreetPresets.Create("Straight street");
        block.LayoutRole = "Edge";
        block.Name = "Edge street " + (view.CommunitySurface.Models.Items.Count(CommunityStreetRoles.IsEdge) + 1);
        var street = block.Streets.Single();
        street.Name = block.Name;
        double half = WorldPathMetrics.Length(street.Centerline) / 2;
        street.Centerline.Points[0].X = 0;
        street.Centerline.Points[0].Y = -half;
        street.Centerline.Points[1].X = 0;
        street.Centerline.Points[1].Y = half;
        var instance = view.CommunitySurface.Streets.Add(block);
        instance.X = position.X;
        instance.Y = position.Y;
        instance.Z = position.Z;
        view.CommunitySurface.Models.Select(instance);
        view.Controller.Connections.ConnectAligned();
        view.Controller.Hints.Refresh();
        view.CommunityStatus.Text = "Added " + instance.Name + ". Select it from Edge streets or click it on the surface to edit.";
        return instance;
    }
    public void Cancel()
    {
        IsPlacing = false;
        view.CommunitySurface.Cursor = null;
    }
    public void Dispose()
    {
        Cancel();
        view.CommunitySurface.Models.Changed -= Refresh;
        view.CommunitySurface.Models.SelectionChanged -= Refresh;
    }
}
