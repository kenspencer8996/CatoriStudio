using System.Windows;
using ModelDesignerSharpDX.Controllers;
namespace ModelDesignerSharpDX.Views;
public partial class ModelWorldSharpDXUC
{
    private void SetControlName_Click(object sender, RoutedEventArgs e)
    {
        new WorldControlNameController(this).Open();
    }
}
