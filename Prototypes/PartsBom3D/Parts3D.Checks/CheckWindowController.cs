using System.IO;
using System.Windows;
using BuildingDesigner.Checks;
namespace Parts3D.Checks;
public sealed class CheckWindowController
{
    private readonly CheckWindow view;
    public CheckWindowController(CheckWindow view)
    {
        this.view = view;
    }
    public void Run()
    {
        var results = new List<string>();
        void Check(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("FAIL: " + message);
            }
            results.Add("PASS: " + message);
        }
        try
        {
            Part3DEmptySceneChecks.Run(Check);
            Parts3DChecks.Run(Check);
            Parts3DAutoChecks.Run(Check);
            Parts3DSyncChecks.Run(Check);
            Parts3DUiChecks.Run(Check);
            InternalPathEditorFixChecks.Run(view, Check);
            Parts3DRuntimeFixtureGenerator.Generate(Check);
            ProductionCatalogCompatibilityChecks.Run(Check);
            Part3DAssetPackagingChecks.Run(Check);
            File.WriteAllLines("parts3d-checks.log", results);
            Application.Current.Shutdown(0);
        }
        catch (Exception error)
        {
            results.Add(error.ToString());
            File.WriteAllLines("parts3d-checks.log", results);
            Application.Current.Shutdown(1);
        }
    }
}
