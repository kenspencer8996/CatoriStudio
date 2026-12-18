using System.Windows.Input;
using ModelDesignerSharpDX.Controllers;

namespace ModelDesignerSharpDX.Views;

public partial class ModelWorldSharpDXUC
{
    private WorldDesignerDiagnosticsController? diagnostics;
    public WorldDesignerDiagnosticsController Diagnostics => diagnostics ??= new WorldDesignerDiagnosticsController(this);

    private void WorldStatus_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.ClickCount == 2)
        {
            Diagnostics.Show();
            e.Handled = true;
        }
    }
}
