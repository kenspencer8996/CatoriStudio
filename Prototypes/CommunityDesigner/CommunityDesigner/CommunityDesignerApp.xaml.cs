using System.Windows;
using CommunityDesigner.Views;
using CommunityDesigner.Services;
namespace CommunityDesigner;
public partial class CommunityDesignerApp : Application
{
    private void CommunityDesignerApp_Startup(object sender, StartupEventArgs e)
    {
        CatoriInterfaces.CatoriDataPaths.Root = CatoriInterfaces.CatoriDataPaths.StudioRoot;
        if (e.Args.Contains("--check"))
        {
            Shutdown(CommunityDesignerChecks.Run());
            return;
        }
        new CommunityDesignerWindow().Show();
    }
}
