using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
namespace ModelDesignerSharpDX.Controls;
internal static class DroneParts
{
    public static MeshGeometryModel3D Box(GroupModel3D parent, double w, double h, double d, double x, double y, double z, Color color, double yaw = 0)
    {
        return Add(parent, DronePrimitiveMeshes.Model(DronePrimitiveMeshes.Box(w,h,d),color),x,y,z,yaw);
    }
    public static MeshGeometryModel3D Cylinder(GroupModel3D parent,double r,double h,double x,double y,double z,Color color)
    {
        return Add(parent,DronePrimitiveMeshes.Model(DronePrimitiveMeshes.Cylinder(r,h),color),x,y,z,0);
    }
    private static MeshGeometryModel3D Add(GroupModel3D parent,MeshGeometryModel3D model,double x,double y,double z,double yaw)
    {
        var t = new Transform3DGroup();
        t.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,1,0),yaw)));
        t.Children.Add(new TranslateTransform3D(x,y,z));
        model.Transform=t;
        parent.Children.Add(model);
        return model;
    }
}
