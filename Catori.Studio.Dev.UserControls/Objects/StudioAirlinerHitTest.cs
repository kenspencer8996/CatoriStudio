using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using CatoriUCLibrary.Views.Airliner3D;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class StudioAirlinerHitTest
{
    public static Airplane3DUC? FindAt(Canvas scene, Point point)
    {
        Airplane3DUC? airplane = null;
        // Query rendered meshes, not the airliner's large transparent layout rectangle.
        // The viewport disables ordinary input so that Studio owns aircraft gestures.
        VisualTreeHelper.HitTest(scene,
            visual => visual is UIElement element && !element.IsVisible
                ? HitTestFilterBehavior.ContinueSkipSelfAndChildren : HitTestFilterBehavior.Continue,
            result =>
            {
                if (result is RayMeshGeometry3DHitTestResult)
                {
                    for (DependencyObject? current = result.VisualHit; current is not null; current = VisualTreeHelper.GetParent(current))
                    {
                        if (current is Airplane3DUC candidate)
                        {
                            airplane = candidate;
                            return HitTestResultBehavior.Stop;
                        }
                    }
                }
                return HitTestResultBehavior.Continue;
            }, new PointHitTestParameters(point));
        return airplane;
    }
}
