using System.Windows.Media.Media3D;
using CatoriUCLibrary.Views.Room3D;

namespace RoomDesignerSharpDX.Services;

/// <summary>Adapts the room editor's XY movement to the SharpDX scene's XYZ coordinates.</summary>
public static class SharpDXRoomChildPosition
{
    public static void Move(Room3DEditor editor, Point3D position)
    {
        if (!double.IsFinite(position.X) || !double.IsFinite(position.Y) || !double.IsFinite(position.Z))
        {
            throw new ArgumentOutOfRangeException(nameof(position));
        }
        var selected = editor.SelectedModel ?? throw new InvalidOperationException("Select an object first.");
        var visual = editor.Root.Children.FirstOrDefault(child => ReferenceEquals(editor.FindModel(child), selected));
        if (visual?.Transform is not Transform3DGroup transforms
            || transforms.Children.OfType<TranslateTransform3D>().LastOrDefault() is not TranslateTransform3D translation)
        {
            throw new InvalidOperationException("The selected object could not be loaded.");
        }
        editor.Stop();
        selected.Z = position.Z;
        translation.OffsetZ = position.Z;
        editor.MoveSelected(position);
    }
}
