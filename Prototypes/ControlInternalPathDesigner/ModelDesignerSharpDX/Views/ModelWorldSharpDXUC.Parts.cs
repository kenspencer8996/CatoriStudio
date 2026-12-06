using System.Windows;
using ModelDesignerSharpDX.Parts;
namespace ModelDesignerSharpDX.Views;
public partial class ModelWorldSharpDXUC
{
    private void WorldPartTools_Click(object sender, RoutedEventArgs e)
    {
        if (IsEditing && Models.Selected is { } target)
        {
            var editor = new WorldPartsWindow(this, target) { Owner = Window.GetWindow(this) };
            editor.ShowDialog();
        }
    }
}
