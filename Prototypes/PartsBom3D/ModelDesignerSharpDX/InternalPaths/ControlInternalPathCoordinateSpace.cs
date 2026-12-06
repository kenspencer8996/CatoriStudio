using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathCoordinateSpace : IWorldPathCoordinateSpace, IDisposable
{
    private readonly ModelWorld world;
    private readonly Guid ownerId;
    private readonly ControlInternalPathDefinition definition;
    public Matrix3D Transform => ControlInternalPathCoordinates.Frame(world.GetControl(ownerId), definition);
    public event Action? Changed;
    public ControlInternalPathCoordinateSpace(ModelWorld world, Guid ownerId, ControlInternalPathDefinition definition)
    {
        this.world = world;
        this.ownerId = ownerId;
        this.definition = definition;
        world.TransformChanged += Notify;
    }
    private void Notify()
    {
        Changed?.Invoke();
    }
    public void Dispose()
    {
        world.TransformChanged -= Notify;
    }
}
