using System.Linq;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class AirplaneParkingActionGenerator
{
    public static string Apply(string registration, string canvasName, IEnumerable<string> planes)
    {
        const string marker = "AutoStart = false,";
        if (!registration.Contains(marker, StringComparison.Ordinal) || registration.Contains("Completed =", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The path registration template cannot accept a parking completion action.");
        }
        string controls = string.Join(", ", planes.Select(name => "_view." + name));
        string completion = $$"""
                Completed = async completedControl =>
                {
                    if (_disposed || completedControl is not CatoriUCLibrary.Views.AirplaneUC parkedPlane)
                    {
                        return;
                    }
                    try
                    {
                        var planes = new CatoriUCLibrary.Views.AirplaneUC[] { {{controls}} };
                        var crewPlane = planes.FirstOrDefault(plane => plane.BoardedPilot != null || plane.BoardedPassenger != null);
                        foreach (var plane in planes)
                        {
                            plane.StopEngines();
                        }
                        await parkedPlane.ParkAndDisembarkAsync(_view.{{canvasName}}, crewPlane);
                    }
                    catch (Exception exception)
                    {
                        Catori.Generated.GeneratedDeploymentRuntime.LogError("Parking and disembarking failed", exception);
                    }
                },
                AutoStart = false,
""";
        return registration.Replace(marker, completion, StringComparison.Ordinal);
    }
}
