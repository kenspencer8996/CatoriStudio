using System.Windows;
using StreetDesignerVisual.Views;
using StreetDesignerVisual.Services;
namespace StreetDesignerVisual;
public partial class App : Application
{
    private void App_Startup(object sender, StartupEventArgs e)
    {
        if (e.Args.Contains("--check"))
        {
            Shutdown(PrototypeChecks.Run());
            return;
        }
        new StreetNetworkWindow().Show();
    }
}
