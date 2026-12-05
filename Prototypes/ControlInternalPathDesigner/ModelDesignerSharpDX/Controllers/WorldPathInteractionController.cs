using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class WorldPathInteractionController : IDisposable
{
    private readonly ModelWorldSharpDXUC view;
    private ModelWorld? world;
    private bool refreshing;
    private bool queued;
    private bool disposed;
    public WorldPathInteractionController(ModelWorldSharpDXUC view)
    {
        this.view = view;
        Bind();
    }
    public void Bind()
    {
        Dispose();
        disposed = false;
        world = view.Models;
        world.Changed += QueueRefresh;
        world.TransformChanged += QueueRefresh;
        view.Paths.Changed += QueueRefresh;
        Refresh();
    }
    private void QueueRefresh()
    {
        if (queued || disposed || refreshing)
        {
            return;
        }
        queued = true;
        view.Dispatcher.BeginInvoke(() =>
        {
            queued = false;
            if (!disposed)
            {
                Refresh();
            }
        }, System.Windows.Threading.DispatcherPriority.DataBind);
    }
    public void Refresh()
    {
        if (refreshing)
        {
            return;
        }
        refreshing = true;
        try
        {
            var links = new List<(WorldPathDefinition Path, WorldPathKeyframe Frame)>();
            foreach (var model in view.Models.Items)
            {
                var control = view.Models.GetControl(model.InstanceId);
                foreach (var provider in control.Children.OfType<IWorldPathInteractionProvider>())
                {
                    foreach (var interaction in provider.PathInteractions)
                    {
                        var point = control.Transform.Transform(interaction.Position);
                        WorldPathDefinition? nearest = null;
                        double distance = interaction.Radius;
                        double percent = 0;
                        foreach (var path in view.Paths.Items.Where(path => path.OwnerInstanceId is not null && path.OwnerInstanceId != model.InstanceId && path.Points.Count >= 2))
                        {
                            var projection = Project(path, point);
                            if (projection.Distance <= distance)
                            {
                                nearest = path;
                                distance = projection.Distance;
                                percent = projection.Percent;
                            }
                        }
                        if (nearest is not null)
                        {
                            links.Add((nearest, new WorldPathKeyframe
                            {
                                Action = interaction.Action,
                                ParametersJson = interaction.ParametersJson,
                                PositionPercent = percent,
                                TargetInstanceId = model.InstanceId,
                                AutomaticOwnerInstanceId = model.InstanceId
                            }));
                        }
                    }
                }
            }
            foreach (var path in view.Paths.Items)
            {
                var expected = links.Where(link => ReferenceEquals(link.Path, path)).Select(link => link.Frame).ToList();
                var actual = path.Keyframes.Where(frame => frame.AutomaticOwnerInstanceId is not null).ToList();
                if (actual.Count == expected.Count && actual.Zip(expected).All(pair => Same(pair.First, pair.Second)))
                {
                    continue;
                }
                foreach (var frame in actual)
                {
                    path.Keyframes.Remove(frame);
                }
                foreach (var frame in expected)
                {
                    path.Keyframes.Add(frame);
                }
            }
        }
        finally
        {
            refreshing = false;
        }
    }
    private static bool Same(WorldPathKeyframe first, WorldPathKeyframe second)
    {
        return first.AutomaticOwnerInstanceId == second.AutomaticOwnerInstanceId && first.TargetInstanceId == second.TargetInstanceId
            && first.Action == second.Action && first.ParametersJson == second.ParametersJson && Math.Abs(first.PositionPercent - second.PositionPercent) < .000001;
    }
    private static (double Distance, double Percent) Project(WorldPathDefinition path, Point3D point)
    {
        double total = path.Points.Zip(path.Points.Skip(1)).Sum(pair => (pair.Second.Position - pair.First.Position).Length);
        double nearest = double.PositiveInfinity;
        double nearestDistance = 0;
        double traversed = 0;
        for (int index = 1; index < path.Points.Count; index++)
        {
            var start = path.Points[index - 1].Position;
            var segment = path.Points[index].Position - start;
            double length = segment.Length;
            if (length == 0)
            {
                continue;
            }
            double fraction = Math.Clamp(Vector3D.DotProduct(point - start, segment) / segment.LengthSquared, 0, 1);
            double distance = (point - (start + segment * fraction)).Length;
            if (distance < nearest)
            {
                nearest = distance;
                nearestDistance = traversed + length * fraction;
            }
            traversed += length;
        }
        return (nearest, total > 0 ? nearestDistance * 100 / total : 0);
    }
    public void Dispose()
    {
        disposed = true;
        if (world is not null)
        {
            world.Changed -= QueueRefresh;
            world.TransformChanged -= QueueRefresh;
            view.Paths.Changed -= QueueRefresh;
        }
    }
}
