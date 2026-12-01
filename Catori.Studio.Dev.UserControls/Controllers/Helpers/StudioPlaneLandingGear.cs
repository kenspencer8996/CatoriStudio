using System.Windows;
using CatoriUCLibrary.Views;
using CatoriUCLibrary.Views.Airliner3D;

namespace Catori.Studio.Dev.UserControls.Controllers.Helpers;

public static class StudioPlaneLandingGear
{
    public static Task SetAsync(FrameworkElement control, bool lowered)
    {
        TimeSpan duration = TimeSpan.FromMilliseconds(650);
        return control switch
        {
            Airplane3DUC airliner => airliner.SetLandingGearAsync(lowered, duration),
            AirplaneUC airplane => airplane.SetLandingGearAsync(lowered, duration),
            _ => Task.CompletedTask
        };
    }
}
