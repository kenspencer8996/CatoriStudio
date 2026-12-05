using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Services;
public static class BuildingRoofVisibility
{
    public static int Apply(ModelDesignerSharpDXUC viewer, bool visible)
    {
        return Visit((GroupModel3D)viewer.FindName("SceneRoot"), visible);
    }
    private static int Visit(GroupModel3D group, bool visible)
    {
        if (group is Building3D building)
        {
            building.SetRoofVisible(visible);
            return 1;
        }
        return group.Children.OfType<GroupModel3D>().Sum(child => Visit(child, visible));
    }
}
