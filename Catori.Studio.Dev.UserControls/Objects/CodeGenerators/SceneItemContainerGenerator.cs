using System.Globalization;
using System.Security;
using System.Text;
using System.Windows;
using System.Windows.Media;
using Catori.Studio.Dev.Data.Entities;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class SceneItemContainerGenerator
{
    public static string Render(IEnumerable<SceneGeometryViewModel> geometry, IEnumerable<SceneContainerEntity> containers)
    {
        var result = new StringBuilder();
        foreach (var container in containers.Where(container => container.Width > 0 && container.Height > 0))
        {
            var bounds = new Rect(container.X, container.Y, container.Width, container.Height);
            var shape = new RectangleGeometry(bounds)
            {
                Transform = new RotateTransform(container.RotationDegrees, bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2)
            };
            result.AppendLine(RenderTarget("ItemContainer" + container.SceneContainerId, shape));
        }
        foreach (var shelf in geometry.Where(item => item.MajorItemType is "Shelf" or "Table" or "Rack"))
        {
            if (shelf.IsVisible != false)
            {
                result.AppendLine(RenderTarget("ItemShelf" + shelf.SceneGeometryId, ScenePlacementTargetGeometry.Create(shelf)));
            }
        }
        return result.ToString();
    }

    private static string RenderTarget(string name, Geometry shape)
    {
        Rect bounds = shape.Bounds;
        if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return "";
        }
        var clip = Geometry.Combine(shape, new RectangleGeometry(bounds), GeometryCombineMode.Intersect,
            new TranslateTransform(-bounds.X, -bounds.Y));
        string path = SecurityElement.Escape(clip.ToString(CultureInfo.InvariantCulture)) ?? "";
        return $"<ctrls:ItemContainerUC x:Name=\"{name}\" Canvas.Left=\"{Number(bounds.X)}\" Canvas.Top=\"{Number(bounds.Y)}\" Width=\"{Number(bounds.Width)}\" Height=\"{Number(bounds.Height)}\" ItemWidth=\"{Number(Math.Min(64, bounds.Width))}\" ItemHeight=\"{Number(Math.Min(80, bounds.Height))}\" Clip=\"{path}\" Panel.ZIndex=\"1\" />";
    }

    private static string Number(double value)
    {
        return value.ToString("R", CultureInfo.InvariantCulture);
    }
}

