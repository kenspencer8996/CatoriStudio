using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Controls;
namespace ModelDesignerSharpDX.InternalPaths;
public static class ControlInternalPathCoordinates
{
    public static Matrix3D Frame(ModelInstanceControl owner, ControlInternalPathDefinition definition)
    {
        if (!Valid(definition.ReferenceScaleX) || !Valid(definition.ReferenceScaleY) || !Valid(definition.ReferenceScaleZ))
        {
            throw new ArgumentException("The internal-path reference scales must be finite and positive.");
        }
        var frame = Matrix3D.Identity;
        frame.Scale(new Vector3D(1 / definition.ReferenceScaleX, 1 / definition.ReferenceScaleY, 1 / definition.ReferenceScaleZ));
        frame.Append(owner.Transform.Value);
        return frame;
    }
    private static bool Valid(double value)
    {
        return double.IsFinite(value) && value > 0;
    }
}
