using System.Windows;

namespace ModelDesignerSharpDX.Views;

public partial class ModelWorldSharpDXUC
{
    private bool updatingViewportHandles;

    private void HandlesCamera_Changed(object? sender, RoutedEventArgs e)
    {
        RefreshViewportHandles();
    }

    private void HandlesViewport_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshViewportHandles();
    }

    private void RefreshViewportHandles()
    {
        if (worldDisposed || updatingViewportHandles || Models?.Selected is null || handles is null)
        {
            return;
        }
        updatingViewportHandles = true;
        try
        {
            UpdateHandles();
        }
        finally
        {
            updatingViewportHandles = false;
        }
    }
}
