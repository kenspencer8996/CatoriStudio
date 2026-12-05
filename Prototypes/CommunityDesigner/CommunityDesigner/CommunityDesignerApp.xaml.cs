using System.Windows;
using CommunityDesigner.Views;
using CommunityDesigner.Services;
namespace CommunityDesigner;
public partial class CommunityDesignerApp : Application
{
    private void CommunityDesignerApp_Startup(object sender, StartupEventArgs e)
    {
        CatoriInterfaces.CatoriDataPaths.Root = CatoriInterfaces.CatoriDataPaths.StudioRoot;
        if (e.Args.Contains("--check-community-features"))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Shutdown(CommunityFeatureCheckRunner.Run());
            return;
        }
        if (e.Args.Contains("--check"))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Shutdown(CommunityDesignerChecks.Run());
            return;
        }
        new CommunityDesignerWindow().Show();
    }
}
