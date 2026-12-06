using System.Windows;
namespace ModelDesignerSharpDX.Views;
public partial class ModelWorldSharpDXUC
{
    private void RestoreControlInternalDefault_Click(object sender, RoutedEventArgs e)
    {
        new ModelDesignerSharpDX.InternalPaths.WorldInternalPathDefaultsController(this).Restore();
    }
    private void ControlInternalPaths_Click(object sender, RoutedEventArgs e)
    {
        InternalPaths.Open();
    }
}
