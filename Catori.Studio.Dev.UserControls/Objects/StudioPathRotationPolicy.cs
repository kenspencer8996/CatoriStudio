using System.Windows;
using CatoriUCLibrary.Views.Airliner3D;
using CatoriUCLibrary.Views;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class StudioPathRotationPolicy
{
    public static bool ShouldRotate(FrameworkElement part, FrameworkElement? chainActor, bool hasFrames, bool savedRotateWithPath)
    {
        // Physical airliners own their 3D attitude; their path host only moves them.
        if (part is Airplane3DUC || chainActor is Airplane3DUC)
        {
            return false;
        }
        return !hasFrames && part is not PersonUC && chainActor is not PersonUC
            && chainActor is not ViewDesignerUserControls.Views.SimpleCar && savedRotateWithPath;
    }
}
