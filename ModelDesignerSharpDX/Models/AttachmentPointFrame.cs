using System.Windows.Media.Media3D;

namespace ModelDesignerSharpDX.Models;

// Full affine frame: retain scale/shear instead of losing information in Euler decomposition.
// Axis vectors include scale and can be nonorthogonal under nonuniform scaling.
public sealed class AttachmentPointFrame
{
    public Matrix3D Matrix { get; }
    public Point3D Position => Matrix.Transform(new Point3D());
    public Vector3D AxisX => Matrix.Transform(new Vector3D(1, 0, 0));
    public Vector3D AxisY => Matrix.Transform(new Vector3D(0, 1, 0));
    public Vector3D AxisZ => Matrix.Transform(new Vector3D(0, 0, 1));

    public AttachmentPointFrame(Matrix3D matrix)
    {
        Matrix = ModelDesignerSharpDX.Services.WorldAttachment.Read(ModelDesignerSharpDX.Services.WorldAttachment.Write(matrix));
    }
}
